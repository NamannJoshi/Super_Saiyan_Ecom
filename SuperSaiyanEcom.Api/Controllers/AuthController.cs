using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperSaiyanEcom.Application.Exceptions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
  private readonly IAuthService authService;
  private readonly IUserService userService;

  public AuthController(IAuthService authService, IUserService userService)
  {
    this.authService = authService;
    this.userService = userService;
  }

  [HttpPost("register")]
  [AllowAnonymous]
  public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
  {
    try
    {
      var response = await this.authService.Register(request, cancellationToken);
      return StatusCode(StatusCodes.Status201Created, response);
    }
    catch (ConflictException ex)
    {
      return Conflict(new ProblemDetails { Title = "Registration failed", Detail = ex.Message, Status = StatusCodes.Status409Conflict });
    }
  }

  [HttpPost("login")]
  [AllowAnonymous]
  public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
  {
    var response = await this.authService.Login(request, cancellationToken);
    if (response is null)
      return Unauthorized(new ProblemDetails { Title = "Login failed", Detail = "Invalid email or password.", Status = StatusCodes.Status401Unauthorized });

    return Ok(response);
  }

  [HttpGet("me")]
  [Authorize]
  public async Task<ActionResult<UserReadDto>> Me(CancellationToken cancellationToken)
  {
    if (!Guid.TryParse(this.User.FindFirst("sub")?.Value, out var id)) return Unauthorized();

    var user = await this.userService.GetById(new object[] { id }, cancellationToken);
    return user is null ? Unauthorized() : Ok(user);
  }
}
