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

  // Replaced by GetDetail below, which adds recommendations.
  [NonAction]
  public override Task<ActionResult<ProductReadDto>> GetById(Guid id, CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  // Single product with similarProducts and frequentlyBoughtTogether: GET api/products/{id}?limit=
  // `limit` applies to each list separately.
  [HttpGet("{id:guid}")]
  [EnableRateLimiting(RateLimitPolicies.PublicRead)]
  public async Task<ActionResult<ProductDetailDto>> GetDetail(
    Guid id,
    [FromQuery] int limit = 10,
    CancellationToken cancellationToken = default)
  {
    var result = await this.productService.GetDetail(id, limit, cancellationToken);
    return result is null ? NotFound() : Ok(result);
  }

  // Infinite-scroll catalogue: GET api/products?search=&cursor=&limit=
  // No `search`: newest first. With `search`: hybrid full-text + semantic search (Reciprocal Rank
  // Fusion), best match first, reachable up to roughly the top 100-200 matches.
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

  // Admin listing, inactive products included: GET api/products/manage?cursor=&limit=
  [HttpGet("manage")]
  [Authorize(Roles = nameof(UserRole.Admin))]
  public async Task<ActionResult<CursorResult<ProductReadDto>>> GetManageList(
    [FromQuery] string? cursor,
    [FromQuery] int limit = 20,
    CancellationToken cancellationToken = default)
  {
    return Ok(await this.productService.GetManageList(cursor, limit, cancellationToken));
  }

  // Admin edit form, inactive products included. Never cached: the form saves back what it loaded.
  [HttpGet("manage/{id:guid}")]
  [Authorize(Roles = nameof(UserRole.Admin))]
  public async Task<ActionResult<ProductReadDto>> GetForManage(Guid id, CancellationToken cancellationToken)
  {
    var product = await this.productService.GetForManage(id, cancellationToken);
    return product is null ? NotFound() : Ok(product);
  }
}
