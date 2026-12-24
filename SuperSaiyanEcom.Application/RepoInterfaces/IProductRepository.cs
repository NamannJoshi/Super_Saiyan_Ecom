using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public record CatalogPage(IReadOnlyList<Product> Items, ProductCursor? Next);

// What the embedding is computed from.
public record ProductEmbeddingSource(Guid Id, string Title, string? Description);

public interface IProductRepository : IRepository<Product>
{
  // Hybrid search building blocks. Both return active product ids, best match first.
  Task<List<Guid>> SearchIdsByText(string search, int take, CancellationToken cancellationToken = default);
  // Nearest by cosine distance, only those within maxCosineDistance. Products without an embedding are skipped.
  Task<List<Guid>> SearchIdsBySimilarity(float[] queryEmbedding, double maxCosineDistance, int take, CancellationToken cancellationToken = default);
  // Active products with Category loaded, returned in the order of `ids`. Missing ids are skipped.
  Task<List<Product>> GetActiveByIdsOrdered(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);

  // Embedding maintenance.
  Task<List<ProductEmbeddingSource>> GetWithoutEmbedding(int take, CancellationToken cancellationToken = default);
  // Stores the vector only if the product's text is still what it was embedded from. Returns rows stored.
  Task<int> SetEmbedding(ProductEmbeddingSource source, float[] embedding, CancellationToken cancellationToken = default);
  Task ClearEmbedding(Guid id, CancellationToken cancellationToken = default);

  // Active products only, with Category loaded. With `search`: full-text, best match first.
  // Without: newest first. Keyset paging, so it is stable while rows are inserted.
  // Throws ArgumentException if the cursor was issued for a different search.
  Task<CatalogPage> GetCatalogPage(string? search, ProductCursor? cursor, int limit, CancellationToken cancellationToken = default);
}
