using System.ComponentModel.DataAnnotations;

namespace SuperSaiyanEcom.Application.Models;

public class RegisterRequest
{
  [Required, StringLength(512)]
  public string Username { get; set; } = string.Empty;

  [Required, EmailAddress, StringLength(512)]
  public string Email { get; set; } = string.Empty;

  // BCrypt only uses the first 72 bytes of its input.
  [Required, StringLength(72, MinimumLength = 8)]
  public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
  [Required, EmailAddress]
  public string Email { get; set; } = string.Empty;

  [Required]
  public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
  [Required, EmailAddress, StringLength(512)]
  public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
  [Required]
  public Guid UserId { get; set; }

  /// <summary>The secret from the emailed link. The userId alone is not enough to reset a password.</summary>
  [Required, StringLength(256)]
  public string Token { get; set; } = string.Empty;

  // BCrypt only uses the first 72 bytes of its input.
  [Required, StringLength(72, MinimumLength = 8)]
  public string NewPassword { get; set; } = string.Empty;

  [Required, Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
  public string ConfirmNewPassword { get; set; } = string.Empty;
}

// Both tokens travel only in HttpOnly cookies. ExpiresAt is when the access token lapses, so the
// client can refresh shortly before it.
public class AuthResponse
{
  public DateTime ExpiresAt { get; set; }
  public UserReadDto User { get; set; } = new();
}

/// <summary>
/// What the auth service hands the controller: the JSON body plus the raw access and refresh tokens,
/// which the controller puts in HttpOnly cookies. Neither is ever serialized into the body.
/// </summary>
public record AuthResult(AuthResponse Response, string AccessToken, string RefreshToken, DateTime RefreshTokenExpiresAt);
