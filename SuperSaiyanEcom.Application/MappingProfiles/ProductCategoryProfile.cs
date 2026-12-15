using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.MappingProfiles;

public class ProductCategoryProfile : Profile
{
  public ProductCategoryProfile()
  {
    CreateMap<ProductCategoryWriteDto, ProductCategory>()
      .IgnoreAuditFields()
      .ForMember(d => d.ParentCategory, o => o.Ignore())
      .ForMember(d => d.Categories, o => o.Ignore())
      .ForMember(d => d.Products, o => o.Ignore());

    CreateMap<ProductCategory, ProductCategoryReadDto>();
  }
}
