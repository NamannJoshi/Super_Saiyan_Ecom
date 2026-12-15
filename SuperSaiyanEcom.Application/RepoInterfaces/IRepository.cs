namespace SuperSaiyanEcom.Application.RepoInterfaces;

public interface IRepository<TEntity> where TEntity: class
{
  IQueryable<TEntity> GetAll();
  Task<TEntity?> GetById(object[] ids, CancellationToken cancellationToken = default);
  Task Create(TEntity payload, CancellationToken cancellationToken = default);
  Task Update(TEntity payload, object[] ids, CancellationToken cancellationToken = default);
  Task Delete(object[] ids, CancellationToken cancellationToken = default);
  Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
