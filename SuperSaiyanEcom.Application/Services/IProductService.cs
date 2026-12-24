using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface IProductService : IService<ProductWriteDto, ProductReadDto>
{
  Task<CursorResult<ProductReadDto>> GetCatalog(string? search, string? cursor, int limit, CancellationToken cancellationToken = default);

  // Hybrid search: full-text and semantic (embedding) rankings merged with Reciprocal Rank Fusion.
  // Returns at most `limit` active products, best first. Falls back to text-only if embeddings are unavailable.
  Task<List<ProductReadDto>> Search(string query, int limit, CancellationToken cancellationToken = default);
}
