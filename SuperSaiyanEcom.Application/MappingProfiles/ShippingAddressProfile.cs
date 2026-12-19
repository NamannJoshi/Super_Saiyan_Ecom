using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public class ShippingAddressProfile : Profile
{
  public ShippingAddressProfile()
  {
    CreateMap<ShippingAddressWriteDto, ShippingAddress>()
      .IgnoreAuditFields()
      .ForMember(d => d.UserId, o => o.Ignore())
      .ForMember(d => d.User, o => o.Ignore())
      .ForMember(d => d.IsActive, o => o.Ignore());

    CreateMap<ShippingAddress, ShippingAddressReadDto>();
    CreateMap<ShippingInfo, ShippingInfoDto>();
  }
}
