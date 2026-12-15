namespace SuperSaiyanEcom.Domain.Entities;

public class AuditableEntity: BaseEntity
{
  public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
  public void Touch()
  {
    this.UpdatedAt = DateTime.UtcNow;
  }
}
