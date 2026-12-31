using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
  public ProductRepository(AppDbContext context) : base(context) { }

  // How many nearest products the same-category boost gets to re-rank.
  private const int SimilarCandidates = 50;

  private sealed record Key(Guid Id, DateTime CreatedAt);

  public Task<CatalogPage> GetCatalogPage(ProductCursor? cursor, int limit, CancellationToken cancellationToken = default) =>
    this.GetBrowsePage(cursor, limit, activeOnly: true, cancellationToken);

  public Task<CatalogPage> GetManagePage(ProductCursor? cursor, int limit, CancellationToken cancellationToken = default) =>
    this.GetBrowsePage(cursor, limit, activeOnly: false, cancellationToken);

  private async Task<CatalogPage> GetBrowsePage(ProductCursor? cursor, int limit, bool activeOnly, CancellationToken cancellationToken)
  {
    // Step 1: just the ordered keys (cheap, index-friendly). One extra row tells us if there is a next page.
    var keys = await this.BrowseKeys(cursor, limit + 1, activeOnly, cancellationToken);

    var hasNext = keys.Count > limit;
    var pageKeys = keys.Take(limit).ToList();

    // Step 2: load the products for that page and restore key order.
    var items = await this.GetByIdsOrdered(pageKeys.Select(k => k.Id).ToList(), activeOnly, cancellationToken);

    ProductCursor? next = null;
    if (hasNext)
    {
      var last = pageKeys[^1];
      next = new ProductCursor(null, null, last.CreatedAt.Ticks, last.Id);
    }

    return new CatalogPage(items, next);
  }

  public async Task<List<Guid>> SearchIdsByText(string search, int take, CancellationToken cancellationToken = default)
  {
    // WebSearchToTsQuery only exists as SQL: it must stay inside the lambdas, not in a local variable.
    return await this.dbSet
      .Where(p => p.IsActive && EF.Property<NpgsqlTsVector>(p, "SearchVector").Matches(EF.Functions.WebSearchToTsQuery("english", search)))
      .OrderByDescending(p => EF.Property<NpgsqlTsVector>(p, "SearchVector").Rank(EF.Functions.WebSearchToTsQuery("english", search))).ThenBy(p => p.Id)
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

  public async Task<List<Guid>> GetSimilarIds(Product product, double maxCosineDistance, double sameCategoryBoost, int take, CancellationToken cancellationToken = default)
  {
    var ids = await this.NearestIds(product, maxCosineDistance, sameCategoryBoost, take, cancellationToken);

    if (ids.Count < take)
      ids.AddRange(await this.NewestInCategoryIds(product, ids, take - ids.Count, cancellationToken));

    return ids;
  }

  private async Task<List<Guid>> NearestIds(Product product, double maxCosineDistance, double sameCategoryBoost, int take, CancellationToken cancellationToken)
  {
    // Loaded first and passed back as a parameter: the HNSW index needs a constant to search from.
    var embedding = await this.dbSet
      .Where(p => p.Id == product.Id)
      .Select(p => EF.Property<Vector?>(p, "Embedding"))
      .FirstOrDefaultAsync(cancellationToken);
    if (embedding is null) return new List<Guid>();

    // The boost is applied in memory, over more candidates than needed: ordering by it in SQL could
    // not use the index.
    var candidates = await this.dbSet
      .Where(p => p.Id != product.Id && p.IsActive && p.QuantityInStock > 0
        && EF.Property<Vector?>(p, "Embedding") != null
        && EF.Property<Vector>(p, "Embedding").CosineDistance(embedding) <= maxCosineDistance)
      .OrderBy(p => EF.Property<Vector>(p, "Embedding").CosineDistance(embedding)).ThenBy(p => p.Id)
      .Select(p => new { p.Id, p.CategoryId, Distance = EF.Property<Vector>(p, "Embedding").CosineDistance(embedding) })
      .Take(Math.Max(take, SimilarCandidates))
      .ToListAsync(cancellationToken);

    return candidates
      .OrderBy(c => c.CategoryId == product.CategoryId ? c.Distance - sameCategoryBoost : c.Distance).ThenBy(c => c.Id)
      .Select(c => c.Id)
      .Take(take)
      .ToList();
  }

  private Task<List<Guid>> NewestInCategoryIds(Product product, List<Guid> exclude, int take, CancellationToken cancellationToken)
  {
    return this.dbSet
      .Where(p => p.CategoryId == product.CategoryId && p.IsActive && p.QuantityInStock > 0
        && p.Id != product.Id && !exclude.Contains(p.Id))
      .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
      .Select(p => p.Id)
      .Take(take)
      .ToListAsync(cancellationToken);
  }

  public async Task<List<Guid>> GetFrequentlyBoughtTogetherIds(Guid productId, int take, CancellationToken cancellationToken = default)
  {
    var orderItems = this.context.Set<OrderItem>();

    // Pending orders are unpaid and may still expire; cancelled ones were never bought.
    // A product appears at most once per order (unique index), so the row count is the order count.
    return await orderItems
      .Where(item => item.ProductId == productId
        && item.Order.Status != OrderStatus.Pending && item.Order.Status != OrderStatus.Cancelled)
      .Join(orderItems, item => item.OrderId, other => other.OrderId, (item, other) => other)
      .Where(other => other.ProductId != productId && other.Product.IsActive && other.Product.QuantityInStock > 0)
      .GroupBy(other => other.ProductId)
      .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
      .Select(g => g.Key)
      .Take(take)
      .ToListAsync(cancellationToken);
  }

  public Task<List<Product>> GetActiveByIdsOrdered(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default) =>
    this.GetByIdsOrdered(ids, activeOnly: true, cancellationToken);

  public async Task<Product?> GetWithCategory(Guid id, CancellationToken cancellationToken = default) =>
    (await this.GetByIdsOrdered([id], activeOnly: false, cancellationToken)).SingleOrDefault();

  private async Task<List<Product>> GetByIdsOrdered(IReadOnlyList<Guid> ids, bool activeOnly, CancellationToken cancellationToken)
  {
    if (ids.Count == 0) return new List<Product>();

    var byId = (await this.dbSet.AsNoTracking()
        .Include(p => p.Category)
        .Where(p => (!activeOnly || p.IsActive) && ids.Contains(p.Id))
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

  private async Task<List<Key>> BrowseKeys(ProductCursor? cursor, int take, bool activeOnly, CancellationToken cancellationToken)
  {
    var query = activeOnly ? this.dbSet.Where(p => p.IsActive) : this.dbSet.AsQueryable();

    if (cursor is not null)
    {
      if (cursor.Search is not null || cursor.CreatedAtTicks is not long ticks || cursor.Id is not Guid id)
        throw new ArgumentException("Invalid cursor.");

      var at = new DateTime(ticks, DateTimeKind.Utc);
      query = query.Where(p => p.CreatedAt < at || (p.CreatedAt == at && p.Id.CompareTo(id) < 0));
    }

    return await query
      .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
      .Select(p => new Key(p.Id, p.CreatedAt))
      .Take(take)
      .ToListAsync(cancellationToken);
  }
}
