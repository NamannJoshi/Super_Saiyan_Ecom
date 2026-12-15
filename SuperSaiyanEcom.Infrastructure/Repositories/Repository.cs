using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.RepoInterfaces;

namespace SuperSaiyanEcom.Infrastructure.Repositories;

public abstract class Repository<TEntity> where TEntity: class, IRepository<TEntity>
{
  private readonly AppDbContext context;
  private readonly DbSet<TEntity> dbSet;

  public Repository(AppDbContext context)
  {
    this.context = context;
    this.dbSet = this.context.Set<TEntity>();
  }

  public virtual IQueryable<TEntity> GetAll()
  {
    return this.dbSet;
  }

  public virtual async Task<TEntity?> GetById(object[] ids, CancellationToken cancellationToken = default)
  {
    return await this.dbSet.FindAsync(ids, cancellationToken);
  }

  public virtual async Task Create(TEntity entity, CancellationToken cancellationToken = default)
  {
    await this.dbSet.AddAsync(entity, cancellationToken);
    await this.context.SaveChangesAsync(cancellationToken);
  }

  public virtual async Task Update(TEntity entity, object[] ids, CancellationToken cancellationToken = default)
  {
    this.dbSet.Update(entity);
    await this.context.SaveChangesAsync(cancellationToken);
  }

  public virtual async Task Delete(object[] ids, CancellationToken cancellationToken = default)
  {
    var entity = await this.GetById(ids, cancellationToken)
      ?? throw new ArgumentException("target entity not found");

    this.context.Remove(entity);
    await this.context.SaveChangesAsync(cancellationToken);
  }

  public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
  {
    await this.context.SaveChangesAsync(cancellationToken);
  }
}
