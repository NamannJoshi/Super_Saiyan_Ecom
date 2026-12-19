namespace SuperSaiyanEcom.Domain.Entities;

// Immutable copy of a ShippingAddress taken when an order is placed. Orders keep this, not a live
// reference, so later edits or deletion of the user's address never change where a paid order ships.
public class ShippingInfo
{
  private ShippingInfo() {}

  public static ShippingInfo From(ShippingAddress address) => new()
  {
    RecipientName = address.RecipientName,
    Phone = address.Phone,
    HouseNo = address.HouseNo,
    Street = address.Street,
    City = address.City,
    State = address.State,
    PostalCode = address.PostalCode,
    Country = address.Country,
  };

  public string RecipientName { get; private set; } = string.Empty;
  public string Phone { get; private set; } = string.Empty;
  public string HouseNo { get; private set; } = string.Empty;
  public string Street { get; private set; } = string.Empty;
  public string City { get; private set; } = string.Empty;
  public string State { get; private set; } = string.Empty;
  public string PostalCode { get; private set; } = string.Empty;
  public string Country { get; private set; } = string.Empty;
}
