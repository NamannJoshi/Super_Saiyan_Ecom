using SuperSaiyanEcom.Application.Exceptions;
using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class UserService : Service<UserWriteDto, UserReadDto, User>, IUserService
{
  private const int WorkFactor = 12;

  public UserService(IRepository<User> repository, IMapper mapper) : base(repository, mapper) { }

  public override async Task Create(UserWriteDto payload, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(payload.Password))
      throw new ArgumentException("Password is required.");

    var user = this.mapper.Map<User>(payload);
    user.Email = user.Email.Trim().ToLowerInvariant();
    user.HashedPassword = BCrypt.Net.BCrypt.HashPassword(payload.Password, WorkFactor);
    await this.repository.Create(user, cancellationToken);
    await this.repository.SaveChangesAsync(cancellationToken);
  }

  public override async Task Update(UserWriteDto payload, object[] ids, CancellationToken cancellationToken = default)
  {
    var existing = await this.repository.GetById(ids, cancellationToken)
      ?? throw new NotFoundException("User not found.");
    this.mapper.Map(payload, existing);
    existing.Email = existing.Email.Trim().ToLowerInvariant();

    if (!string.IsNullOrWhiteSpace(payload.Password))
      existing.HashedPassword = BCrypt.Net.BCrypt.HashPassword(payload.Password, WorkFactor);

    await this.repository.SaveChangesAsync(cancellationToken);
  }
}
