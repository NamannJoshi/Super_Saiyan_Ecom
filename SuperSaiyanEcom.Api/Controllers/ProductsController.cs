using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

public class ProductsController : CrudController<ProductWriteDto, ProductReadDto>
{
  public ProductsController(IProductService service) : base(service) { }
}
