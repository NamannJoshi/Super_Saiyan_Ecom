using AutoMapper;
using Microsoft.Extensions.Logging;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ProductService : Service<ProductWriteDto, ProductReadDto, Product>, IProductService
{
  private const int MaxSearchLength = 100;
  // Each ranking contributes its top N candidates to the fusion.
  private const int CandidatesPerSearch = 50;

  private readonly IProductRepository productRepository;
  private readonly IEmbeddingGenerator embeddings;
  private readonly EmbeddingSettings embeddingSettings;
  private readonly ILogger<ProductService> logger;

  public ProductService(
    IProductRepository repository,
    IMapper mapper,
    IEmbeddingGenerator embeddings,
    EmbeddingSettings embeddingSettings,
    ILogger<ProductService> logger) : base(repository, mapper)
  {
    this.productRepository = repository;
    this.embeddings = embeddings;
    this.embeddingSettings = embeddingSettings;
    this.logger = logger;
  }

  public async Task<CursorResult<ProductReadDto>> GetCatalog(string? search, string? cursor, int limit, CancellationToken cancellationToken = default)
  {
    if (search is { Length: > MaxSearchLength })
      throw new ArgumentException($"search must be at most {MaxSearchLength} characters.");

    limit = Math.Clamp(limit, 1, PageRequest.MaxPageSize);
    var decoded = string.IsNullOrEmpty(cursor) ? null : ProductCursor.Decode(cursor);

    var page = await this.productRepository.GetCatalogPage(search, decoded, limit, cancellationToken);

    return new CursorResult<ProductReadDto>(
      this.mapper.Map<List<ProductReadDto>>(page.Items),
      page.Next?.Encode());
  }

  public async Task<List<ProductReadDto>> Search(string query, int limit, CancellationToken cancellationToken = default)
  {
    query = query?.Trim() ?? string.Empty;
    if (query.Length == 0)
      throw new ArgumentException("query is required.");
    if (query.Length > MaxSearchLength)
      throw new ArgumentException($"query must be at most {MaxSearchLength} characters.");

    limit = Math.Clamp(limit, 1, PageRequest.MaxPageSize);

    // The embedding call is network-bound, so start it first and run the text query while it is in flight.
    // (The two DB queries still run one after the other: they share one DbContext.)
    var embeddingTask = this.TryEmbedQuery(query, cancellationToken);

    var textIds = await this.productRepository.SearchIdsByText(query, CandidatesPerSearch, cancellationToken);

    var queryEmbedding = await embeddingTask;
    var semanticIds = queryEmbedding is null
      ? new List<Guid>()
      : await this.productRepository.SearchIdsBySimilarity(
          queryEmbedding, this.embeddingSettings.MaxCosineDistance, CandidatesPerSearch, cancellationToken);

    var ids = ReciprocalRankFusion.Fuse(textIds, semanticIds).Take(limit).ToList();

    // Comes back in the fused order; products deactivated since the queries ran are skipped.
    var products = await this.productRepository.GetActiveByIdsOrdered(ids, cancellationToken);
    return this.mapper.Map<List<ProductReadDto>>(products);
  }

  // Changing the title/description makes the stored embedding stale: clear it and the background
  // worker re-embeds. Other edits (stock, price, images, ...) keep the embedding.
  public override async Task Update(ProductWriteDto payload, object[] ids, CancellationToken cancellationToken = default)
  {
    var existing = await this.repository.GetById(ids, cancellationToken);
    var (oldTitle, oldDescription) = (existing?.Title, existing?.Description);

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
