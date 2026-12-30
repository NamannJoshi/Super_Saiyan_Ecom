using AutoMapper;
using Microsoft.Extensions.Logging;
using SuperSaiyanEcom.Application.Caching;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ProductService : Service<ProductWriteDto, ProductReadDto, Product>, IProductService
{
  private const int MaxSearchLength = 100;
  // Each ranking contributes its top N candidates to the fusion. Fixed (not tied to the page) so every
  // page sees the same fused list; it also caps how deep a search can be paged (at most 2N results).
  private const int CandidatesPerSearch = 100;

  // Product and landing-page entries are evicted on every change (CacheEvictionInterceptor); these TTLs
  // only bound how long an old value survives if an eviction is missed.
  private static readonly TimeSpan ProductTtl = TimeSpan.FromMinutes(5);
  private static readonly TimeSpan LandingPageTtl = TimeSpan.FromMinutes(2);

  // Recommendations change slowly and are never evicted, so this is how old they can get.
  private static readonly TimeSpan RelatedTtl = TimeSpan.FromMinutes(10);
  // Only the default page's list size is cached, so callers can't create a key per limit.
  private const int CachedRelatedLimit = 10;

  private sealed record RelatedIds(List<Guid> Similar, List<Guid> BoughtTogether);

  private readonly IProductRepository productRepository;
  private readonly ReadCache cache;
  private readonly IEmbeddingGenerator embeddings;
  private readonly EmbeddingSettings embeddingSettings;
  private readonly CloudinarySettings cloudinary;
  private readonly ILogger<ProductService> logger;

  public ProductService(
    IProductRepository repository,
    IMapper mapper,
    ReadCache cache,
    IEmbeddingGenerator embeddings,
    EmbeddingSettings embeddingSettings,
    CloudinarySettings cloudinary,
    ILogger<ProductService> logger) : base(repository, mapper)
  {
    this.productRepository = repository;
    this.cache = cache;
    this.embeddings = embeddings;
    this.embeddingSettings = embeddingSettings;
    this.cloudinary = cloudinary;
    this.logger = logger;
  }

  public override Task Create(ProductWriteDto payload, CancellationToken cancellationToken = default)
  {
    CloudinaryUploads.ValidateImageUrls(payload.ImageUrls, Array.Empty<string>(), this.cloudinary);
    return base.Create(payload, cancellationToken);
  }

  // Public product data: active products only, cached.
  public override Task<ProductReadDto?> GetById(object[] ids, CancellationToken cancellationToken = default)
  {
    var id = (Guid)ids[0];

    return this.cache.Get<IProductRepository, ProductReadDto?>(
      CacheKeys.Product(id),
      ProductTtl,
      async (products, token) =>
        this.mapper.Map<ProductReadDto?>((await products.GetActiveByIdsOrdered([id], token)).SingleOrDefault()),
      cancellationToken);
  }

  public async Task<ProductReadDto?> GetForManage(Guid id, CancellationToken cancellationToken = default) =>
    this.mapper.Map<ProductReadDto?>(await this.productRepository.GetWithCategory(id, cancellationToken));

  public async Task<CursorResult<ProductReadDto>> GetCatalog(string? search, string? cursor, int limit, CancellationToken cancellationToken = default)
  {
    search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
    if (search is { Length: > MaxSearchLength })
      throw new ArgumentException($"search must be at most {MaxSearchLength} characters.");

    limit = Math.Clamp(limit, 1, PageRequest.MaxPageSize);
    var decoded = string.IsNullOrEmpty(cursor) ? null : ProductCursor.Decode(cursor);

    if (decoded is not null && decoded.Search != search)
      throw new ArgumentException("Cursor does not match the search.");

    if (search is not null)
      return await this.HybridSearch(search, decoded, limit, cancellationToken);

    if (decoded is null && limit == CacheKeys.LandingPageSize)
      return await this.cache.Get<IProductRepository, CursorResult<ProductReadDto>>(
        CacheKeys.LandingPage,
        LandingPageTtl,
        (products, token) => this.Browse(products, null, limit, token),
        cancellationToken);

    return await this.Browse(this.productRepository, decoded, limit, cancellationToken);
  }

  public async Task<ProductDetailDto?> GetDetail(Guid id, int limit, CancellationToken cancellationToken = default)
  {
    var product = await this.GetById(new object[] { id }, cancellationToken);
    if (product is null) return null;

    limit = Math.Clamp(limit, 1, PageRequest.MaxPageSize);

    // Finding the recommendations is the expensive part, so only their ids are cached.
    var (similarIds, boughtTogetherIds) = limit == CachedRelatedLimit
      ? await this.cache.Get<IProductRepository, RelatedIds>(
          CacheKeys.RelatedProducts(id), RelatedTtl, (products, token) => this.FindRelated(products, id, limit, token), cancellationToken)
      : await this.FindRelated(this.productRepository, id, limit, cancellationToken);

    // Their data is read live: caching it here would leave other products' old prices and stock on this
    // page. The lists can overlap, so load every product once and split afterwards. Products that sold
    // out since the ids were cached are dropped.
    var recommended = (await this.productRepository.GetActiveByIdsOrdered(
        similarIds.Union(boughtTogetherIds).ToList(), cancellationToken))
      .Where(p => p.QuantityInStock > 0)
      .ToDictionary(p => p.Id, p => this.mapper.Map<ProductReadDto>(p));

    var detail = this.mapper.Map<ProductDetailDto>(product);
    detail.SimilarProducts = Pick(similarIds);
    detail.FrequentlyBoughtTogether = Pick(boughtTogetherIds);
    return detail;

    List<ProductReadDto> Pick(List<Guid> ids) => ids.Where(recommended.ContainsKey).Select(i => recommended[i]).ToList();
  }

  private async Task<RelatedIds> FindRelated(IProductRepository products, Guid id, int limit, CancellationToken cancellationToken)
  {
    var product = await products.GetWithCategory(id, cancellationToken);
    if (product is null) return new RelatedIds([], []);

    // Uses the stored embedding, so viewing a product never calls the embedding API.
    var similar = await products.GetSimilarIds(
      product, this.embeddingSettings.MaxSimilarProductDistance, this.embeddingSettings.SameCategoryBoost, limit, cancellationToken);
    var boughtTogether = await products.GetFrequentlyBoughtTogetherIds(id, limit, cancellationToken);

    return new RelatedIds(similar, boughtTogether);
  }

  public async Task<CursorResult<ProductReadDto>> GetManageList(string? cursor, int limit, CancellationToken cancellationToken = default)
  {
    limit = Math.Clamp(limit, 1, PageRequest.MaxPageSize);
    var decoded = string.IsNullOrEmpty(cursor) ? null : ProductCursor.Decode(cursor);

    var page = await this.productRepository.GetManagePage(decoded, limit, cancellationToken);
    return new CursorResult<ProductReadDto>(this.mapper.Map<List<ProductReadDto>>(page.Items), page.Next?.Encode());
  }

  // No search: newest first, keyset paging.
  private async Task<CursorResult<ProductReadDto>> Browse(IProductRepository products, ProductCursor? cursor, int limit, CancellationToken cancellationToken)
  {
    var page = await products.GetCatalogPage(cursor, limit, cancellationToken);

    return new CursorResult<ProductReadDto>(
      this.mapper.Map<List<ProductReadDto>>(page.Items),
      page.Next?.Encode());
  }

  // Full-text + semantic, fused with RRF. Every page re-runs the same fixed-size search, so the fused
  // list is identical across pages and the cursor only needs the offset into it.
  private async Task<CursorResult<ProductReadDto>> HybridSearch(string query, ProductCursor? cursor, int limit, CancellationToken cancellationToken)
  {
    var offset = cursor is null ? 0 : cursor.Offset is int o and >= 0 ? o : throw new ArgumentException("Invalid cursor.");

    // The embedding call is network-bound, so start it first and run the text query while it is in flight.
    // (The two DB queries still run one after the other: they share one DbContext.)
    var embeddingTask = this.TryEmbedQuery(query, cancellationToken);

    var textIds = await this.productRepository.SearchIdsByText(query, CandidatesPerSearch, cancellationToken);

    var queryEmbedding = await embeddingTask;
    var semanticIds = queryEmbedding is null
      ? new List<Guid>()
      : await this.productRepository.SearchIdsBySimilarity(
          queryEmbedding, this.embeddingSettings.MaxCosineDistance, CandidatesPerSearch, cancellationToken);

    var fused = ReciprocalRankFusion.Fuse(textIds, semanticIds);
    var pageIds = fused.Skip(offset).Take(limit).ToList();

    // Comes back in the fused order; products deactivated since the queries ran are skipped.
    var products = await this.productRepository.GetActiveByIdsOrdered(pageIds, cancellationToken);

    var next = offset + limit < fused.Count ? new ProductCursor(query, offset + limit, null, null).Encode() : null;
    return new CursorResult<ProductReadDto>(this.mapper.Map<List<ProductReadDto>>(products), next);
  }

  // Changing the title/description makes the stored embedding stale: clear it and the background
  // worker re-embeds. Other edits (stock, price, images, ...) keep the embedding.
  public override async Task Update(ProductWriteDto payload, object[] ids, CancellationToken cancellationToken = default)
  {
    var existing = await this.repository.GetById(ids, cancellationToken);
    var (oldTitle, oldDescription) = (existing?.Title, existing?.Description);

    // Images already on the product are kept as they are; only new ones must come from our Cloudinary.
    CloudinaryUploads.ValidateImageUrls(payload.ImageUrls, existing?.ImageUrls.ToList() ?? new List<string>(), this.cloudinary);

    await base.Update(payload, ids, cancellationToken);

    if (existing is not null && (existing.Title != oldTitle || existing.Description != oldDescription))
      await this.productRepository.ClearEmbedding(existing.Id, cancellationToken);
  }

  // Semantic search is best-effort: if the provider is off or failing, text search still answers.
  private async Task<float[]?> TryEmbedQuery(string query, CancellationToken cancellationToken)
  {
    if (!this.embeddingSettings.Enabled) return null;

    try
    {
      return (await this.embeddings.Embed(new[] { query }, EmbeddingPurpose.Query, cancellationToken))[0];
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
      this.logger.LogWarning(ex, "Query embedding failed; falling back to text-only search.");
      return null;
    }
  }
}
