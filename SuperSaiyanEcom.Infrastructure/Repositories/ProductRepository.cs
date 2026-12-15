using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class ProductRepository : Repository<Product>
{
  public ProductRepository(AppDbContext context) : base(context) { }
}
