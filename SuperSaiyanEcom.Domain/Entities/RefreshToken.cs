namespace SuperSaiyanEcom.Domain.Entities;

/// <summary>
/// One link in a refresh-token chain. Only the SHA-256 hash of the token is stored.
/// All tokens issued from one login share a <see cref="FamilyId"/> so a reused (already revoked)
/// token can invalidate the whole chain.
/// </summary>
public class RefreshToken : BaseEntity
{
  public RefreshToken() { }

  public RefreshToken(Guid userId, Guid familyId, string tokenHash, DateTime expiresAt)
  {
    this.Id = Guid.NewGuid();
    this.UserId = userId;
    this.FamilyId = familyId;
    this.TokenHash = tokenHash;
    this.ExpiresAt = expiresAt;
    this.CreatedAt = DateTime.UtcNow;
  }

  public Guid UserId { get; set; }
  public Guid FamilyId { get; set; }
  public string TokenHash { get; set; } = string.Empty;
  public DateTime CreatedAt { get; set; }
  public DateTime ExpiresAt { get; set; }
  public DateTime? RevokedAt { get; set; }
  public Guid? ReplacedByTokenId { get; set; }

  public bool IsActive(DateTime now) => this.RevokedAt is null && this.ExpiresAt > now;
}
