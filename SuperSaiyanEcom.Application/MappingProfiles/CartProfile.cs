using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public class CartProfile : Profile
{
  public CartProfile()
  {
    // Needs CartItem.Product loaded (CartRepository.GetActiveByUserId includes it).
    CreateMap<CartItem, CartItemDto>()
      .ForMember(d => d.ProductTitle, o => o.MapFrom(s => s.Product.Title))
      .ForMember(d => d.ImageUrl, o => o.MapFrom(s => s.Product.ImageUrls.FirstOrDefault()));
  }
}
