using SuperSaiyanEcom.Application.Exceptions;
using AutoMapper;
using SuperSaiyanEcom.Application.RepoInterfaces;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public abstract class Service<WriteDto, ReadDto, TEntity> : IService<WriteDto, ReadDto> where TEntity: class
{
  protected readonly IRepository<TEntity> repository;
  protected readonly IMapper mapper;

  protected Service(IRepository<TEntity> repository, IMapper mapper)
  {
    this.repository = repository;
    this.mapper = mapper;
  }

  public virtual IQueryable<ReadDto> GetAll()
  {
    var query = this.repository.GetAll();
    return this.mapper.ProjectTo<ReadDto>(query);
  }

  public virtual async Task<ReadDto?> GetById(object[] ids, CancellationToken cancellationToken = default)
  {
    var entity = await this.repository.GetById(ids, cancellationToken);
    return entity is null ? default : this.mapper.Map<ReadDto>(entity);
  }

  public virtual async Task Create(WriteDto payload, CancellationToken cancellationToken = default)
  {
    var entity = this.mapper.Map<TEntity>(payload);
    await this.repository.Create(entity, cancellationToken);
    await this.repository.SaveChangesAsync(cancellationToken);
  }

  public virtual async Task Update(WriteDto payload, object[] ids, CancellationToken cancellationToken = default)
  {
    var existing = await this.repository.GetById(ids, cancellationToken)
      ?? throw new NotFoundException($"{typeof(TEntity).Name} not found.");
    this.mapper.Map(payload, existing);

    await this.repository.SaveChangesAsync(cancellationToken);
  }

  public virtual async Task Delete(object[] ids, CancellationToken cancellationToken = default)
  {
    await this.repository.Delete(ids, cancellationToken);
    await this.repository.SaveChangesAsync(cancellationToken);
  }
}
