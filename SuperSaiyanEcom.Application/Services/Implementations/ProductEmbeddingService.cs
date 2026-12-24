using SuperSaiyanEcom.Application.RepoInterfaces;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ProductEmbeddingService : IProductEmbeddingService
{
  private readonly IProductRepository repository;
  private readonly IEmbeddingGenerator generator;

  public ProductEmbeddingService(IProductRepository repository, IEmbeddingGenerator generator)
  {
    this.repository = repository;
    this.generator = generator;
  }

  public async Task<int> EmbedMissing(int batchSize, CancellationToken cancellationToken = default)
  {
    var batch = await this.repository.GetWithoutEmbedding(batchSize, cancellationToken);
    if (batch.Count == 0) return 0;

    var vectors = await this.generator.Embed(batch.Select(Describe).ToList(), EmbeddingPurpose.Document, cancellationToken);

    var stored = 0;
    for (var i = 0; i < batch.Count; i++)
      stored += await this.repository.SetEmbedding(batch[i], vectors[i], cancellationToken);

    return stored;
  }

  private static string Describe(ProductEmbeddingSource p) =>
    string.IsNullOrWhiteSpace(p.Description) ? p.Title : $"{p.Title}. {p.Description}";
}
