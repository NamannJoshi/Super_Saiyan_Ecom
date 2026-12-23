using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IPasswordResetTokenRepository : IRepository<PasswordResetToken>
{
  Task<PasswordResetToken?> GetByHash(string tokenHash, CancellationToken cancellationToken = default);

  /// <summary>Atomically marks the token used only if it is still unused.</summary>
  /// <returns>false when another request already used it.</returns>
  Task<bool> TryMarkUsed(Guid id, CancellationToken cancellationToken = default);

  /// <summary>Marks every unused token of the user as used, so only the newest link works.</summary>
  Task InvalidateForUser(Guid userId, CancellationToken cancellationToken = default);

  /// <returns>How many were deleted.</returns>
  Task<int> DeleteExpired(DateTime cutoff, int take, CancellationToken cancellationToken = default);
}
