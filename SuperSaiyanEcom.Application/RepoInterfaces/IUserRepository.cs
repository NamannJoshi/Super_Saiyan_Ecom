using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IUserRepository : IRepository<User>
{
  /// <summary>Expects an already-normalized (trimmed, lower-case) email.</summary>
  Task<User?> GetByEmail(string email, CancellationToken cancellationToken = default);
  Task<bool> EmailExists(string email, CancellationToken cancellationToken = default);
  Task<List<string>> GetAdminEmails(CancellationToken cancellationToken = default);
}
