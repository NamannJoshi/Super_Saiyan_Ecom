using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
  Task<RefreshToken?> GetByHash(string tokenHash, CancellationToken cancellationToken = default);

  /// <summary>
  /// Atomically revokes the token only if it is still unrevoked.
  /// </summary>
  /// <returns>false when another request already revoked it.</returns>
  Task<bool> TryRevoke(Guid id, Guid? replacedByTokenId, CancellationToken cancellationToken = default);

  Task RevokeFamily(Guid familyId, CancellationToken cancellationToken = default);

  /// <summary>Revokes every active refresh token of the user (all devices).</summary>
  Task RevokeAllForUser(Guid userId, CancellationToken cancellationToken = default);

  /// <summary>Deletes up to <paramref name="take"/> tokens whose ExpiresAt is before <paramref name="cutoff"/>.</summary>
  /// <returns>How many were deleted.</returns>
  Task<int> DeleteExpired(DateTime cutoff, int take, CancellationToken cancellationToken = default);
}
