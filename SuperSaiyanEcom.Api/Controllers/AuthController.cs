using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
  // The refresh cookie is only sent to these endpoints, not to the rest of the API.
  private const string RefreshCookiePath = "/api/auth";
  // The access cookie is sent to every API call (JwtBearer reads it), but never to the SPA's own pages.
  private const string AccessCookiePath = "/api";

  private readonly IAuthService authService;
  private readonly IUserService userService;
  private readonly JwtSettings jwt;

  public AuthController(IAuthService authService, IUserService userService, JwtSettings jwt)
  {
    this.authService = authService;
    this.userService = userService;
    this.jwt = jwt;
  }

  [HttpPost("register")]
  [AllowAnonymous]
  [EnableRateLimiting(RateLimitPolicies.Register)]
  public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
  {
    // A duplicate email throws ConflictException, which the global handler turns into a 409.
    var result = await this.authService.Register(request, cancellationToken);
    this.SetAuthCookies(result);
    return StatusCode(StatusCodes.Status201Created, result.Response);
  }

  [HttpPost("login")]
  [AllowAnonymous]
  [EnableRateLimiting(RateLimitPolicies.Login)]
  public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
  {
    var result = await this.authService.Login(request, cancellationToken);
    if (result is null)
      return Unauthorized(new ProblemDetails { Title = "Login failed", Detail = "Invalid email or password.", Status = StatusCodes.Status401Unauthorized });

    this.SetAuthCookies(result);
    return Ok(result.Response);
  }

  [HttpPost("refresh")]
  [AllowAnonymous]
  [EnableRateLimiting(RateLimitPolicies.Refresh)]
  public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
  {
    var raw = this.Request.Cookies[this.jwt.CookieName];
    var result = string.IsNullOrEmpty(raw) ? null : await this.authService.Refresh(raw, cancellationToken);

    if (result is null)
    {
      // One generic answer for every failure mode (missing, unknown, expired, revoked, reused).
      this.ClearAuthCookies();
      return Unauthorized(new ProblemDetails { Title = "Refresh failed", Detail = "Please sign in again.", Status = StatusCodes.Status401Unauthorized });
    }

    this.SetAuthCookies(result);
    return Ok(result.Response);
  }

  [HttpPost("logout")]
  [AllowAnonymous]
  [EnableRateLimiting(RateLimitPolicies.Refresh)]
  public async Task<IActionResult> Logout(CancellationToken cancellationToken)
  {
    var raw = this.Request.Cookies[this.jwt.CookieName];
    if (!string.IsNullOrEmpty(raw))
      await this.authService.Logout(raw, cancellationToken);

    this.ClearAuthCookies();
    return NoContent();
  }

  [HttpPost("forgot-password")]
  [AllowAnonymous]
  [EnableRateLimiting(RateLimitPolicies.ForgotPassword)]
  public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
  {
    // Always 204: the response must not reveal whether the email is registered.
    await this.authService.ForgotPassword(request, cancellationToken);
    return NoContent();
  }

  [HttpPost("reset-password")]
  [AllowAnonymous]
  [EnableRateLimiting(RateLimitPolicies.ResetPassword)]
  public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
  {
    var ok = await this.authService.ResetPassword(request, cancellationToken);
    if (!ok)
      return BadRequest(new ProblemDetails { Title = "Reset failed", Detail = "This reset link is invalid or has expired.", Status = StatusCodes.Status400BadRequest });

    // Any session on this browser was just revoked server-side.
    this.ClearAuthCookies();
    return NoContent();
  }

  [HttpGet("me")]
  [Authorize]
  public async Task<ActionResult<UserReadDto>> Me(CancellationToken cancellationToken)
  {
    if (!this.User.TryGetUserId(out var id)) return Unauthorized();

    var user = await this.userService.GetById(new object[] { id }, cancellationToken);
    return user is null ? Unauthorized() : Ok(user);
  }

  private void SetAuthCookies(AuthResult result)
  {
    var access = this.BuildCookieOptions(AccessCookiePath);
    access.Expires = new DateTimeOffset(DateTime.SpecifyKind(result.Response.ExpiresAt, DateTimeKind.Utc));
    this.Response.Cookies.Append(this.jwt.AccessCookieName, result.AccessToken, access);

    var refresh = this.BuildCookieOptions(RefreshCookiePath);
    refresh.Expires = new DateTimeOffset(DateTime.SpecifyKind(result.RefreshTokenExpiresAt, DateTimeKind.Utc));
    this.Response.Cookies.Append(this.jwt.CookieName, result.RefreshToken, refresh);
  }

  private void ClearAuthCookies()
  {
    // Path/Secure/SameSite must match how they were set, or the browser keeps the old cookies.
    this.Response.Cookies.Delete(this.jwt.AccessCookieName, this.BuildCookieOptions(AccessCookiePath));
    this.Response.Cookies.Delete(this.jwt.CookieName, this.BuildCookieOptions(RefreshCookiePath));
  }

  private CookieOptions BuildCookieOptions(string path) => new()
  {
    HttpOnly = true,
    Secure = this.jwt.CookieSecure,
    SameSite = Enum.TryParse<SameSiteMode>(this.jwt.CookieSameSite, true, out var mode) ? mode : SameSiteMode.Strict,
    Path = path,
    IsEssential = true,
  };
}
