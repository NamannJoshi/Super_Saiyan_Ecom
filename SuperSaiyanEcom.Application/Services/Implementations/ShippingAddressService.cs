using AutoMapper;
using SuperSaiyanEcom.Application.Exceptions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ShippingAddressService: IShippingAddressService
{
  private readonly IShippingAddressRepository addresses;
  private readonly IMapper mapper;

  public ShippingAddressService(IShippingAddressRepository addresses, IMapper mapper)
  {
    this.addresses = addresses;
    this.mapper = mapper;
  }

  public async Task<List<ShippingAddressReadDto>> GetMine(Guid userId, CancellationToken cancellationToken = default)
  {
    var list = await this.addresses.GetByUser(userId, cancellationToken);
    return this.mapper.Map<List<ShippingAddressReadDto>>(list);
  }

  public async Task<ShippingAddressReadDto> Create(Guid userId, ShippingAddressWriteDto payload, CancellationToken cancellationToken = default)
  {
    var address = this.mapper.Map<ShippingAddress>(payload);
    address.UserId = userId;

    await this.addresses.Create(address, cancellationToken);
    await this.addresses.SaveChangesAsync(cancellationToken);
    return this.mapper.Map<ShippingAddressReadDto>(address);
  }

  public async Task Update(Guid userId, Guid addressId, ShippingAddressWriteDto payload, CancellationToken cancellationToken = default)
  {
    var address = await this.GetOwned(userId, addressId, cancellationToken);

    // Orders keep their own snapshot, so editing an address never changes existing orders.
    this.mapper.Map(payload, address);
    address.Touch();
    await this.addresses.SaveChangesAsync(cancellationToken);
  }

  public async Task Delete(Guid userId, Guid addressId, CancellationToken cancellationToken = default)
  {
    var address = await this.GetOwned(userId, addressId, cancellationToken);

    this.addresses.Remove(address);
    await this.addresses.SaveChangesAsync(cancellationToken);
  }

  private async Task<ShippingAddress> GetOwned(Guid userId, Guid addressId, CancellationToken cancellationToken) =>
    await this.addresses.GetOwned(addressId, userId, cancellationToken)
      ?? throw new NotFoundException("Shipping address not found.");
}
