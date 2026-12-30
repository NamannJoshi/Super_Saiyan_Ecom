using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public class ProductProfile : Profile
{
  public ProductProfile()
  {
    CreateMap<ProductWriteDto, Product>()
      .IgnoreAuditFields()
      .ForMember(d => d.Category, o => o.Ignore())
      .ForMember(d => d.Reviews, o => o.Ignore());

    CreateMap<Product, ProductReadDto>()
      .ForMember(d => d.CategoryName, o => o.MapFrom(s => s.Category.Name));

    CreateMap<Product, ProductDetailDto>()
      .IncludeBase<Product, ProductReadDto>()
      .ForMember(d => d.SimilarProducts, o => o.Ignore())
      .ForMember(d => d.FrequentlyBoughtTogether, o => o.Ignore());
  }
}
