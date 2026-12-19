namespace SuperSaiyanEcom.Domain.Entities;

public class ShippingAddress: AuditableEntity
{
  public ShippingAddress() {}
  public ShippingAddress(
    Guid userId, string recipientName, string phone,
    string houseNo, string street, string city, string state, string postalCode, string country)
  {
    this.UserId = userId;
    this.RecipientName = recipientName;
    this.Phone = phone;
    this.HouseNo = houseNo;
    this.Street = street;
    this.City = city;
    this.State = state;
    this.PostalCode = postalCode;
    this.Country = country;
  }
  public string RecipientName { get; set; } = string.Empty;
  public string Phone { get; set; } = string.Empty;
  public string HouseNo { get; set; } = string.Empty;
  public string Street { get; set; } = string.Empty;
  public string City { get; set; } = string.Empty;
  public string State { get; set; } = string.Empty;
  public string PostalCode { get; set; } = string.Empty;
  public string Country { get; set; } = string.Empty;
  public bool IsActive { get; set; }
  public Guid UserId { get; set; }
  public User User { get; set; }

  public void setActive()
  {
    this.IsActive = true;
  }
}
