using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class UserRepository : Repository<User>, IUserRepository
{
  public UserRepository(AppDbContext context) : base(context) { }

  public Task<User?> GetByEmail(string email, CancellationToken cancellationToken = default)
  {
    return this.dbSet.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
  }

  public Task<bool> EmailExists(string email, CancellationToken cancellationToken = default)
  {
    return this.dbSet.AnyAsync(u => u.Email == email, cancellationToken);
  }
}
