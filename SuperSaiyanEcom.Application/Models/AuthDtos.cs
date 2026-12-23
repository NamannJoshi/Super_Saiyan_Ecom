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

public class AuthResponse
{
  public string Token { get; set; } = string.Empty;
  public DateTime ExpiresAt { get; set; }
  public UserReadDto User { get; set; } = new();
}

/// <summary>
/// What the auth service hands the controller: the JSON body plus the raw refresh token,
/// which the controller puts in an HttpOnly cookie. It is never serialized into the body.
/// </summary>
public record AuthResult(AuthResponse Response, string RefreshToken, DateTime RefreshTokenExpiresAt);
