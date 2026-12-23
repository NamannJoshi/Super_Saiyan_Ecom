namespace SuperSaiyanEcom.Domain.Entities;

/// <summary>
/// A single-use password-reset link token. Only the SHA-256 hash is stored; the raw value is emailed.
/// </summary>
public class PasswordResetToken : BaseEntity
{
  public PasswordResetToken() { }

  public PasswordResetToken(Guid userId, string tokenHash, DateTime expiresAt)
  {
    this.Id = Guid.NewGuid();
    this.UserId = userId;
    this.TokenHash = tokenHash;
    this.ExpiresAt = expiresAt;
    this.CreatedAt = DateTime.UtcNow;
  }

  public Guid UserId { get; set; }
  public string TokenHash { get; set; } = string.Empty;
  public DateTime CreatedAt { get; set; }
  public DateTime ExpiresAt { get; set; }
  public DateTime? UsedAt { get; set; }

  public bool IsActive(DateTime now) => this.UsedAt is null && this.ExpiresAt > now;
}
