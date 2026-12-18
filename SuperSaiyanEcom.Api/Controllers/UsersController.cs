using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Api.Controllers;

// Admin manages every user; a user can read and update only themselves.
// Self-registration lives at POST api/auth/register.
public class UsersController : CrudController<UserWriteDto, UserReadDto>
{
  private const string AdminRole = nameof(UserRole.Admin);

  public UsersController(IUserService service) : base(service) { }

  [Authorize(Roles = AdminRole)]
  public override Task<ActionResult<List<UserReadDto>>> GetAll(CancellationToken cancellationToken) =>
    base.GetAll(cancellationToken);

  [Authorize]
  public override async Task<ActionResult<UserReadDto>> GetById(Guid id, CancellationToken cancellationToken)
  {
    // 404 rather than 403 so user ids can't be probed.
    if (!this.IsSelfOrAdmin(id)) return NotFound();
    return await base.GetById(id, cancellationToken);
  }

  [Authorize(Roles = AdminRole)]
  public override Task<IActionResult> Create([FromBody] UserWriteDto payload, CancellationToken cancellationToken) =>
    base.Create(payload, cancellationToken);

  [Authorize]
  public override async Task<IActionResult> Update(Guid id, [FromBody] UserWriteDto payload, CancellationToken cancellationToken)
  {
    if (!this.IsSelfOrAdmin(id)) return NotFound();
    return await base.Update(id, payload, cancellationToken);
  }

  [Authorize(Roles = AdminRole)]
  public override Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
    base.Delete(id, cancellationToken);

  private bool IsSelfOrAdmin(Guid id) => this.User.IsAdmin() || this.User.GetUserId() == id;
}
