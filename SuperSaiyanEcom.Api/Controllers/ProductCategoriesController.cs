using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

public class ProductCategoriesController : CrudController<ProductCategoryWriteDto, ProductCategoryReadDto>
{
  public ProductCategoriesController(IProductCategoryService service) : base(service) { }
}
