using System.ComponentModel.DataAnnotations;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Application.Models;

public class UserWriteDto
{
  [Required, StringLength(512)]
  public string Username { get; set; } = string.Empty;

  [Required, EmailAddress, StringLength(512)]
  public string Email { get; set; } = string.Empty;

  /// <summary>Required on create. On update, leave empty to keep the current password.</summary>
  [StringLength(72, MinimumLength = 8)]
  public string? Password { get; set; }

  public string? ProfileImageUrl { get; set; }
}

public class UserReadDto
{
  public Guid Id { get; set; }
  public string Username { get; set; } = string.Empty;
  public string Email { get; set; } = string.Empty;
  public string? ProfileImageUrl { get; set; }
  public UserRole Role { get; set; }
  public DateTime CreatedAt { get; set; }
  public DateTime? UpdatedAt { get; set; }
}
