using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public record CatalogPage(IReadOnlyList<Product> Items, ProductCursor? Next);

public interface IProductRepository : IRepository<Product>
{
  // Active products only, with Category loaded. With `search`: full-text, best match first.
  // Without: newest first. Keyset paging, so it is stable while rows are inserted.
  // Throws ArgumentException if the cursor was issued for a different search.
  Task<CatalogPage> GetCatalogPage(string? search, ProductCursor? cursor, int limit, CancellationToken cancellationToken = default);
}
