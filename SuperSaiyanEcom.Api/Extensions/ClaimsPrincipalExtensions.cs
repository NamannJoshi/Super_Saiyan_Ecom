using System.Security.Claims;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
  private const string SubjectClaim = "sub";

  public static Guid GetUserId(this ClaimsPrincipal principal)
  {
    return principal.TryGetUserId(out var id)
      ? id
      : throw new UnauthorizedAccessException("The token does not contain a valid user id.");
  }

  public static bool IsAdmin(this ClaimsPrincipal principal)
  {
    return principal.IsInRole(nameof(UserRole.Admin));
  }

  public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId)
  {
    return Guid.TryParse(principal.FindFirst(SubjectClaim)?.Value, out userId);
  }
}
