using System.ComponentModel.DataAnnotations;

namespace SuperSaiyanEcom.Application.Models;

public class ShippingAddressWriteDto
{
  [Required, StringLength(200)]
  public string RecipientName { get; set; } = string.Empty;

  [Required, Phone, StringLength(32)]
  public string Phone { get; set; } = string.Empty;

  [Required, StringLength(64)]
  public string HouseNo { get; set; } = string.Empty;

  [Required, StringLength(256)]
  public string Street { get; set; } = string.Empty;

  [Required, StringLength(128)]
  public string City { get; set; } = string.Empty;

  [Required, StringLength(128)]
  public string State { get; set; } = string.Empty;

  [Required, StringLength(16)]
  public string PostalCode { get; set; } = string.Empty;

  [Required, StringLength(64)]
  public string Country { get; set; } = string.Empty;
}

public class ShippingAddressReadDto
{
  public Guid Id { get; set; }
  public string RecipientName { get; set; } = string.Empty;
  public string Phone { get; set; } = string.Empty;
  public string HouseNo { get; set; } = string.Empty;
  public string Street { get; set; } = string.Empty;
  public string City { get; set; } = string.Empty;
  public string State { get; set; } = string.Empty;
  public string PostalCode { get; set; } = string.Empty;
  public string Country { get; set; } = string.Empty;
}

// Delivery address as stored on an order (snapshot taken at checkout).
public class ShippingInfoDto
{
  public string RecipientName { get; set; } = string.Empty;
  public string Phone { get; set; } = string.Empty;
  public string HouseNo { get; set; } = string.Empty;
  public string Street { get; set; } = string.Empty;
  public string City { get; set; } = string.Empty;
  public string State { get; set; } = string.Empty;
  public string PostalCode { get; set; } = string.Empty;
  public string Country { get; set; } = string.Empty;
}

public class CheckoutRequestDto
{
  // Optional: falls back to the address already chosen on the cart.
  public Guid? ShippingAddressId { get; set; }
}
