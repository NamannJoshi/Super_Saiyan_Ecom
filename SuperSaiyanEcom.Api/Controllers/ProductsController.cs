using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Api.Controllers;

public class ProductsController : CrudController<ProductWriteDto, ProductReadDto>
{
  private readonly IProductService productService;

  public ProductsController(IProductService service) : base(service)
  {
    this.productService = service;
  }

  // Reads are public; writes are admin-only.
  [Authorize(Roles = nameof(UserRole.Admin))]
  public override Task<IActionResult> Create([FromBody] ProductWriteDto payload, CancellationToken cancellationToken) =>
    base.Create(payload, cancellationToken);

  [Authorize(Roles = nameof(UserRole.Admin))]
  public override Task<IActionResult> Update(Guid id, [FromBody] ProductWriteDto payload, CancellationToken cancellationToken) =>
    base.Update(id, payload, cancellationToken);

  [Authorize(Roles = nameof(UserRole.Admin))]
  public override Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
    base.Delete(id, cancellationToken);

  // The inherited unbounded list is replaced by the paged catalogue below.
  [NonAction]
  public override Task<ActionResult<List<ProductReadDto>>> GetAll(CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  // Infinite-scroll catalogue: GET api/products?search=&cursor=&limit=
  // Pass the previous response's nextCursor back as `cursor` (with the same `search`).
  [HttpGet]
  [EnableRateLimiting(RateLimitPolicies.Catalog)]
  public async Task<ActionResult<CursorResult<ProductReadDto>>> GetCatalog(
    [FromQuery] string? search,
    [FromQuery] string? cursor,
    [FromQuery] int limit = 20,
    CancellationToken cancellationToken = default)
  {
    return Ok(await this.productService.GetCatalog(search, cursor, limit, cancellationToken));
  }

  // Hybrid search: GET api/products/search?q=&limit=
  // Full-text and semantic rankings merged with Reciprocal Rank Fusion. Returns the top `limit`
  // products (max 50), best match first.
  // No cursor: a fused ranking has no stable position to resume from, so refine the query instead.
  [HttpGet("search")]
  [EnableRateLimiting(RateLimitPolicies.Search)]
  public async Task<ActionResult<List<ProductReadDto>>> Search(
    [FromQuery] string q,
    [FromQuery] int limit = 20,
    CancellationToken cancellationToken = default)
  {
    return Ok(await this.productService.Search(q, limit, cancellationToken));
  }
}
