using AutoMapper;
using Microsoft.AspNetCore.Identity;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class UserService : Service<UserWriteDto, UserReadDto, User>, IUserService
{
  private readonly PasswordHasher<User> hasher = new();

  public UserService(IRepository<User> repository, IMapper mapper) : base(repository, mapper) { }

  public override async Task Create(UserWriteDto payload, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(payload.Password))
      throw new ArgumentException("Password is required.");

    var user = this.mapper.Map<User>(payload);
    user.HashedPassword = this.hasher.HashPassword(user, payload.Password);
    await this.repository.Create(user, cancellationToken);
  }

  public override async Task Update(UserWriteDto payload, object[] ids, CancellationToken cancellationToken = default)
  {
    var existing = await this.repository.GetById(ids, cancellationToken)
      ?? throw new ArgumentException("target entity doesn't exist.");
    this.mapper.Map(payload, existing);

    if (!string.IsNullOrWhiteSpace(payload.Password))
      existing.HashedPassword = this.hasher.HashPassword(existing, payload.Password);

    await this.repository.SaveChangesAsync(cancellationToken);
  }
}
