using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class UserRepository : Repository<User>
{
  public UserRepository(AppDbContext context) : base(context) { }
}
