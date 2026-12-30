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

  // Recommendations for a product. Both return other active, in-stock product ids, best match first.
  // Nearest to the product's own stored embedding within maxCosineDistance, where products of the same
  // category rank as if sameCategoryBoost closer. If that gives fewer than `take` (e.g. the product has
  // no embedding yet), the rest are the newest products of its category.
  Task<List<Guid>> GetSimilarIds(Product product, double maxCosineDistance, double sameCategoryBoost, int take, CancellationToken cancellationToken = default);
  // Ranked by how many paid orders contain both products.
  Task<List<Guid>> GetFrequentlyBoughtTogetherIds(Guid productId, int take, CancellationToken cancellationToken = default);

  // Active products with Category loaded, returned in the order of `ids`. Missing ids are skipped.
  Task<List<Product>> GetActiveByIdsOrdered(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);

  // Active or not, Category loaded, untracked. Null if it does not exist.
  Task<Product?> GetWithCategory(Guid id, CancellationToken cancellationToken = default);

  // Embedding maintenance.
  Task<List<ProductEmbeddingSource>> GetWithoutEmbedding(int take, CancellationToken cancellationToken = default);
  // Stores the vector only if the product's text is still what it was embedded from. Returns rows stored.
  Task<int> SetEmbedding(ProductEmbeddingSource source, float[] embedding, CancellationToken cancellationToken = default);
  Task ClearEmbedding(Guid id, CancellationToken cancellationToken = default);

  // Browse: active products, newest first, Category loaded. Keyset paging, so it is stable while
  // rows are inserted. Throws ArgumentException if the cursor is not a browse cursor.
  Task<CatalogPage> GetCatalogPage(ProductCursor? cursor, int limit, CancellationToken cancellationToken = default);

  // Same ordering and cursor as GetCatalogPage, but inactive products are included (admin listing).
  Task<CatalogPage> GetManagePage(ProductCursor? cursor, int limit, CancellationToken cancellationToken = default);
}
