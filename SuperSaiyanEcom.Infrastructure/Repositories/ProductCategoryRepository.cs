using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class ProductCategoryRepository : Repository<ProductCategory>
{
  public ProductCategoryRepository(AppDbContext context) : base(context) { }
}
