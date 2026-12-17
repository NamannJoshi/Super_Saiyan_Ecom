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
