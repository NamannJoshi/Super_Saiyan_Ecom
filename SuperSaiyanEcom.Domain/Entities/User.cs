using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Domain.Entities;

public class User: AuditableEntity
{
  public User() {}
  public User(string username, string email, string hashedPassword)
  {
    this.Email = email;
    this.Username = username;
    this.HashedPassword = hashedPassword;
    this.Role = UserRole.User;
  }

  public string Username { get; set; }
  public string Email { get; set; }
  public string HashedPassword { get ; set; }
  public string? ProfileImageUrl { get; set; }
  public UserRole Role { get; set; }
}
