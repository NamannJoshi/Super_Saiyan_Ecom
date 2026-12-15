namespace SuperSaiyanEcom.Domain.Entities;

public class ShippingAddress: AuditableEntity
{
  public ShippingAddress() {}
  public ShippingAddress(string houseNo, string street, string city, Guid userId)
  {
    this.HouseNo = houseNo;
    this.Street = street;
    this.City = city;
    this.UserId = userId;
  }
  public string HouseNo { get; set; }
  public string Street { get; set; }
  public string City { get; set; }
  public string State { get; set; }
  public bool IsActive { get; set; }
  public Guid UserId { get; set; }
  public User User { get; set; }

  public void setActive()
  {
    this.IsActive = true;
  }
}
