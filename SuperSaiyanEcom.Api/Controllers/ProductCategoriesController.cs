using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.Caching;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Api.Controllers;

// Reads are public; writes are admin-only.
public class ProductCategoriesController : CrudController<ProductCategoryWriteDto, ProductCategoryReadDto>
{
  private const string AdminRole = nameof(UserRole.Admin);

  private static readonly TimeSpan ListTtl = TimeSpan.FromHours(1);

  private readonly ReadCache cache;

  public ProductCategoriesController(IProductCategoryService service, ReadCache cache) : base(service)
  {
    this.cache = cache;
  }

  // Cached; evicted by CacheEvictionInterceptor when a category changes.
  public override async Task<ActionResult<List<ProductCategoryReadDto>>> GetAll(CancellationToken cancellationToken)
  {
    return Ok(await this.cache.Get<IProductCategoryService, List<ProductCategoryReadDto>>(
      CacheKeys.Categories,
      ListTtl,
      (categories, token) => categories.GetAll().ToListAsync(token),
      cancellationToken));
  }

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
