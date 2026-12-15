using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

public class UsersController : CrudController<UserWriteDto, UserReadDto>
{
  public UsersController(IUserService service) : base(service) { }
}
