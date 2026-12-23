using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public class RefreshTokenRepository : Repository<RefreshToken>, IRefreshTokenRepository
{
  public RefreshTokenRepository(AppDbContext context) : base(context) { }

  public Task<RefreshToken?> GetByHash(string tokenHash, CancellationToken cancellationToken = default)
  {
    return this.dbSet.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
  }

  public async Task<bool> TryRevoke(Guid id, Guid? replacedByTokenId, CancellationToken cancellationToken = default)
  {
    var now = DateTime.UtcNow;
    var affected = await this.dbSet
      .Where(t => t.Id == id && t.RevokedAt == null)
      .ExecuteUpdateAsync(s => s
        .SetProperty(t => t.RevokedAt, now)
        .SetProperty(t => t.ReplacedByTokenId, replacedByTokenId), cancellationToken);

    return affected == 1;
  }

  public async Task RevokeFamily(Guid familyId, CancellationToken cancellationToken = default)
  {
    var now = DateTime.UtcNow;
    await this.dbSet
      .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
      .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);
  }

  public async Task RevokeAllForUser(Guid userId, CancellationToken cancellationToken = default)
  {
    var now = DateTime.UtcNow;
    await this.dbSet
      .Where(t => t.UserId == userId && t.RevokedAt == null)
      .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), cancellationToken);
  }

  public async Task<int> DeleteExpired(DateTime cutoff, int take, CancellationToken cancellationToken = default)
  {
    var ids = await this.dbSet
      .Where(t => t.ExpiresAt < cutoff)
      .OrderBy(t => t.ExpiresAt)
      .Select(t => t.Id)
      .Take(take)
      .ToListAsync(cancellationToken);

    if (ids.Count == 0) return 0;

    return await this.dbSet.Where(t => ids.Contains(t.Id)).ExecuteDeleteAsync(cancellationToken);
  }
}
