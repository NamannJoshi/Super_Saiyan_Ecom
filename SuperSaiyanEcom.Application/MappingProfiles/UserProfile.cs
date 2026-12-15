using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public class UserProfile : Profile
{
  public UserProfile()
  {
    // Password -> HashedPassword is handled in UserService; Role is never client-settable.
    CreateMap<UserWriteDto, User>()
      .IgnoreAuditFields()
      .ForMember(d => d.HashedPassword, o => o.Ignore())
      .ForMember(d => d.Role, o => o.Ignore());

    CreateMap<User, UserReadDto>();
  }
}
