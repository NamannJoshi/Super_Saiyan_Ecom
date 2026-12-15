using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public class ReviewProfile : Profile
{
  public ReviewProfile()
  {
    CreateMap<ReviewWriteDto, Review>()
      .IgnoreAuditFields()
      .ForMember(d => d.User, o => o.Ignore())
      .ForMember(d => d.Product, o => o.Ignore());

    CreateMap<Review, ReviewReadDto>()
      .ForMember(d => d.Username, o => o.MapFrom(s => s.User.Username));
  }
}
