using System.Security.Claims;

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

  public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId)
  {
    return Guid.TryParse(principal.FindFirst(SubjectClaim)?.Value, out userId);
  }
}
