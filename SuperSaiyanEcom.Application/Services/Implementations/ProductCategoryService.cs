using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ProductCategoryService : Service<ProductCategoryWriteDto, ProductCategoryReadDto, ProductCategory>, IProductCategoryService
{
  public ProductCategoryService(IRepository<ProductCategory> repository, IMapper mapper) : base(repository, mapper) { }
}
