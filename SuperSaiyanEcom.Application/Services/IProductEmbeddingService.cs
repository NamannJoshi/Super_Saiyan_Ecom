namespace SuperSaiyanEcom.Application.Services;

public interface IProductEmbeddingService
{
  // Embeds up to `batchSize` products that have no embedding yet (new, edited, or pre-existing).
  // Returns how many were stored; 0 means nothing left to do.
  Task<int> EmbedMissing(int batchSize, CancellationToken cancellationToken = default);
}
