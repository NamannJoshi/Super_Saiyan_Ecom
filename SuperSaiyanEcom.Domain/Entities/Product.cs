namespace SuperSaiyanEcom.Domain.Entities;

public class Product: AuditableEntity
{
  public string Title { get; set; }
  public string Description { get; set; }
}
