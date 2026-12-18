using Microsoft.AspNetCore.Mvc;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

public class ProductsController : CrudController<ProductWriteDto, ProductReadDto>
{
  private readonly IProductService productService;

  public ProductsController(IProductService service) : base(service)
  {
    this.productService = service;
  }

  // The inherited unbounded list is replaced by the paged catalogue below.
  [NonAction]
  public override Task<ActionResult<List<ProductReadDto>>> GetAll(CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  // Infinite-scroll catalogue: GET api/products?search=&cursor=&limit=
  // Pass the previous response's nextCursor back as `cursor` (with the same `search`).
  [HttpGet]
  public async Task<ActionResult<CursorResult<ProductReadDto>>> GetCatalog(
    [FromQuery] string? search,
    [FromQuery] string? cursor,
    [FromQuery] int limit = 20,
    CancellationToken cancellationToken = default)
  {
    return Ok(await this.productService.GetCatalog(search, cursor, limit, cancellationToken));
  }
}
