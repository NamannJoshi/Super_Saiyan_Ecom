using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public class CartProfile : Profile
{
  public CartProfile()
  {
    CreateMap<CartItem, CartItemDto>();
    CreateMap<Cart, CartDto>();
  }
}
