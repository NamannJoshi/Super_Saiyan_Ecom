namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IUnitOfWork
{
  // Runs `action` in one database transaction: commits if it completes, rolls back if it throws.
  Task ExecuteInTransaction(Func<Task> action, CancellationToken cancellationToken = default);
}
