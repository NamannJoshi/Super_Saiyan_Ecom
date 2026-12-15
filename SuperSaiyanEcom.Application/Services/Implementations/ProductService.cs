using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ProductService : Service<ProductWriteDto, ProductReadDto, Product>, IProductService
{
  public ProductService(IRepository<Product> repository, IMapper mapper) : base(repository, mapper) { }
}
