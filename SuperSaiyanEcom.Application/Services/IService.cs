namespace SuperSaiyanEcom.Application.Services;

public interface IService<WriteDto, ReadDto>
{
  IQueryable<ReadDto> GetAll();
  Task<ReadDto?> GetById(object[] ids, CancellationToken cancellationToken = default);
  Task Create(WriteDto payload, CancellationToken cancellationToken = default);
  Task Update(WriteDto payload, object[] ids, CancellationToken cancellationToken = default);
  Task Delete(object[] ids, CancellationToken cancellationToken = default);
}
