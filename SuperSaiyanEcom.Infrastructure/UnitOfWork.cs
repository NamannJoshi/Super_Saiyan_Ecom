using SuperSaiyanEcom.Application.RepoInterfaces;

namespace SuperSaiyanEcom.Infrastructure;

public class UnitOfWork: IUnitOfWork
{
  private readonly AppDbContext context;

  public UnitOfWork(AppDbContext context)
  {
    this.context = context;
  }

  public async Task ExecuteInTransaction(Func<Task> action, CancellationToken cancellationToken = default)
  {
    // Already inside a transaction (a service calling another service): join it.
    // The outermost caller commits or rolls back.
    if (this.context.Database.CurrentTransaction != null)
    {
      await action();
      return;
    }

    await using var transaction = await this.context.Database.BeginTransactionAsync(cancellationToken);
    try
    {
      await action();
      await transaction.CommitAsync(cancellationToken);
    }
    catch
    {
      await transaction.RollbackAsync(CancellationToken.None);
      throw;
    }
  }
}
