using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
  public ProductRepository(AppDbContext context) : base(context) { }

  private sealed record Key(Guid Id, float Rank, DateTime CreatedAt);

  public async Task<CatalogPage> GetCatalogPage(string? search, ProductCursor? cursor, int limit, CancellationToken cancellationToken = default)
  {
    search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
    if (cursor is not null && cursor.Search != search)
      throw new ArgumentException("Cursor does not match the search.");

    // Step 1: just the ordered keys (cheap, index-friendly). One extra row tells us if there is a next page.
    var keys = search is null
      ? await this.BrowseKeys(cursor, limit + 1, cancellationToken)
      : await this.SearchKeys(search, cursor, limit + 1, cancellationToken);

    var hasNext = keys.Count > limit;
    var pageKeys = keys.Take(limit).ToList();

    // Step 2: load the products for that page and restore key order.
    var ids = pageKeys.Select(k => k.Id).ToList();
    var byId = (await this.dbSet.AsNoTracking()
        .Include(p => p.Category)
        .Where(p => ids.Contains(p.Id))
        .ToListAsync(cancellationToken))
      .ToDictionary(p => p.Id);
    var items = pageKeys.Where(k => byId.ContainsKey(k.Id)).Select(k => byId[k.Id]).ToList();

    ProductCursor? next = null;
    if (hasNext)
    {
      var last = pageKeys[^1];
      next = search is null
        ? new ProductCursor(null, null, last.CreatedAt.Ticks, last.Id)
        : new ProductCursor(search, last.Rank, null, last.Id);
    }

    return new CatalogPage(items, next);
  }

  public async Task<List<Guid>> SearchIdsByText(string search, int take, CancellationToken cancellationToken = default)
  {
    var query = EF.Functions.WebSearchToTsQuery("english", search);

    return await this.dbSet
      .Where(p => p.IsActive && EF.Property<NpgsqlTsVector>(p, "SearchVector").Matches(query))
      .OrderByDescending(p => EF.Property<NpgsqlTsVector>(p, "SearchVector").Rank(query)).ThenBy(p => p.Id)
      .Select(p => p.Id)
      .Take(take)
      .ToListAsync(cancellationToken);
  }

  public async Task<List<Guid>> SearchIdsBySimilarity(float[] queryEmbedding, double maxCosineDistance, int take, CancellationToken cancellationToken = default)
  {
    var vector = new Vector(queryEmbedding);

    return await this.dbSet
      .Where(p => p.IsActive
        && EF.Property<Vector?>(p, "Embedding") != null
        && EF.Property<Vector>(p, "Embedding").CosineDistance(vector) <= maxCosineDistance)
      .OrderBy(p => EF.Property<Vector>(p, "Embedding").CosineDistance(vector)).ThenBy(p => p.Id)
      .Select(p => p.Id)
      .Take(take)
      .ToListAsync(cancellationToken);
  }

  public async Task<List<Product>> GetActiveByIdsOrdered(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
  {
    if (ids.Count == 0) return new List<Product>();

    var byId = (await this.dbSet.AsNoTracking()
        .Include(p => p.Category)
        .Where(p => p.IsActive && ids.Contains(p.Id))
        .ToListAsync(cancellationToken))
      .ToDictionary(p => p.Id);

    return ids.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
  }

  public async Task<List<ProductEmbeddingSource>> GetWithoutEmbedding(int take, CancellationToken cancellationToken = default)
  {
    return await this.dbSet.AsNoTracking()
      .Where(p => EF.Property<Vector?>(p, "Embedding") == null)
      .OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
      .Select(p => new ProductEmbeddingSource(p.Id, p.Title, p.Description))
      .Take(take)
      .ToListAsync(cancellationToken);
  }

  public async Task<int> SetEmbedding(ProductEmbeddingSource source, float[] embedding, CancellationToken cancellationToken = default)
  {
    var vector = new Vector(embedding);

    // Title/Description in the filter: if an admin edited the product while we were embedding the old
    // text, this matches nothing and the product is simply picked up again with its new text.
    return await this.dbSet
      .Where(p => p.Id == source.Id && p.Title == source.Title && p.Description == source.Description)
      .ExecuteUpdateAsync(s => s.SetProperty(p => EF.Property<Vector?>(p, "Embedding"), vector), cancellationToken);
  }

  public async Task ClearEmbedding(Guid id, CancellationToken cancellationToken = default)
  {
    await this.dbSet
      .Where(p => p.Id == id)
      .ExecuteUpdateAsync(s => s.SetProperty(p => EF.Property<Vector?>(p, "Embedding"), (Vector?)null), cancellationToken);
  }

  private async Task<List<Key>> BrowseKeys(ProductCursor? cursor, int take, CancellationToken cancellationToken)
  {
    var query = this.dbSet.Where(p => p.IsActive);

    if (cursor is not null)
    {
      if (cursor.CreatedAtTicks is not long ticks)
        throw new ArgumentException("Invalid cursor.");

      var at = new DateTime(ticks, DateTimeKind.Utc);
      var id = cursor.Id;
      query = query.Where(p => p.CreatedAt < at || (p.CreatedAt == at && p.Id.CompareTo(id) < 0));
    }

    return await query
      .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
      .Select(p => new Key(p.Id, 0f, p.CreatedAt))
      .Take(take)
      .ToListAsync(cancellationToken);
  }

  private async Task<List<Key>> SearchKeys(string search, ProductCursor? cursor, int take, CancellationToken cancellationToken)
  {
    var ranked = this.dbSet
      .Where(p => p.IsActive
        && EF.Property<NpgsqlTsVector>(p, "SearchVector").Matches(EF.Functions.WebSearchToTsQuery("english", search)))
      .Select(p => new Key(
        p.Id,
        EF.Property<NpgsqlTsVector>(p, "SearchVector").Rank(EF.Functions.WebSearchToTsQuery("english", search)),
        p.CreatedAt));

    if (cursor is not null)
    {
      if (cursor.Rank is not float rank)
        throw new ArgumentException("Invalid cursor.");

      var id = cursor.Id;
      ranked = ranked.Where(k => k.Rank < rank || (k.Rank == rank && k.Id.CompareTo(id) > 0));
    }

    return await ranked
      .OrderByDescending(k => k.Rank).ThenBy(k => k.Id)
      .Take(take)
      .ToListAsync(cancellationToken);
  }
}
