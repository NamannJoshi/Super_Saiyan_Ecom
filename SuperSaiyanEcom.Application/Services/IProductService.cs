using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface IProductService : IService<ProductWriteDto, ProductReadDto>
{
  // No search: newest first. With search: hybrid full-text + semantic (Reciprocal Rank Fusion), best
  // first, falling back to text-only if embeddings are unavailable. Both page with an opaque cursor;
  // a cursor is only valid for the same search it was issued for (ArgumentException otherwise).
  Task<CursorResult<ProductReadDto>> GetCatalog(string? search, string? cursor, int limit, CancellationToken cancellationToken = default);

  // Admin listing: every product, active or not, newest first, cursor-paged.
  Task<CursorResult<ProductReadDto>> GetManageList(string? cursor, int limit, CancellationToken cancellationToken = default);
}
