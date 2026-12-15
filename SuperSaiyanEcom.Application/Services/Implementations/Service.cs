using AutoMapper;
using SuperSaiyanEcom.Application.RepoInterfaces;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public abstract class Service<WriteDto, ReadDto, TEntity> where TEntity: class, IService<WriteDto, ReadDto>
{
  private readonly IRepository<TEntity> repository;
  private readonly IMapper mapper;

  public Service(IRepository<TEntity> repository, IMapper mapper)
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
    return this.mapper.Map<ReadDto>(
      await this.repository.GetById(ids, cancellationToken)
    );
  }

  public virtual async Task Create(WriteDto payload, CancellationToken cancellationToken = default)
  {
    var entity = this.mapper.Map<TEntity>(payload);
    await this.repository.Create(entity, cancellationToken);
  }

  public virtual async Task Update(WriteDto payload, object[] ids, CancellationToken cancellationToken = default)
  {
    var entity = this.mapper.Map<TEntity>(payload);
    var existing = await this.repository.GetById(ids, cancellationToken)
      ?? throw new ArgumentException("target entity doesn't exist.");
    this.mapper.Map(entity, existing);

    await this.repository.SaveChangesAsync(cancellationToken);
  }

  public virtual async Task Delete(object[] ids, CancellationToken cancellationToken = default)
  {
    await this.repository.Delete(ids, cancellationToken);
  }
}
