using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Api.Controllers;

// Reads are public; writes are admin-only.
public class ProductCategoriesController : CrudController<ProductCategoryWriteDto, ProductCategoryReadDto>
{
  private const string AdminRole = nameof(UserRole.Admin);

  public ProductCategoriesController(IProductCategoryService service) : base(service) { }

  [Authorize(Roles = AdminRole)]
  public override Task<IActionResult> Create([FromBody] ProductCategoryWriteDto payload, CancellationToken cancellationToken) =>
    base.Create(payload, cancellationToken);

  [Authorize(Roles = AdminRole)]
  public override Task<IActionResult> Update(Guid id, [FromBody] ProductCategoryWriteDto payload, CancellationToken cancellationToken) =>
    base.Update(id, payload, cancellationToken);

  [Authorize(Roles = AdminRole)]
  public override Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
    base.Delete(id, cancellationToken);
}
