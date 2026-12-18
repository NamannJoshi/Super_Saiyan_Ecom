using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ProductService : Service<ProductWriteDto, ProductReadDto, Product>, IProductService
{
  private const int MaxSearchLength = 100;

  private readonly IProductRepository productRepository;

  public ProductService(IProductRepository repository, IMapper mapper) : base(repository, mapper)
  {
    this.productRepository = repository;
  }

  public async Task<CursorResult<ProductReadDto>> GetCatalog(string? search, string? cursor, int limit, CancellationToken cancellationToken = default)
  {
    if (search is { Length: > MaxSearchLength })
      throw new ArgumentException($"search must be at most {MaxSearchLength} characters.");

    limit = Math.Clamp(limit, 1, PageRequest.MaxPageSize);
    var decoded = string.IsNullOrEmpty(cursor) ? null : ProductCursor.Decode(cursor);

    var page = await this.productRepository.GetCatalogPage(search, decoded, limit, cancellationToken);

    return new CursorResult<ProductReadDto>(
      this.mapper.Map<List<ProductReadDto>>(page.Items),
      page.Next?.Encode());
  }
}
