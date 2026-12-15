using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class ReviewRepository : Repository<Review>
{
  public ReviewRepository(AppDbContext context) : base(context) { }
}
