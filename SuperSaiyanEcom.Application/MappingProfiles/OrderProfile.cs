using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public class OrderProfile : Profile
{
  public OrderProfile()
  {
    CreateMap<OrderItem, OrderItemDto>();
    CreateMap<Order, OrderDto>();
  }
}
