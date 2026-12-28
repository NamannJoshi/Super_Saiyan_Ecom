using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ReviewService : Service<ReviewWriteDto, ReviewReadDto, Review>, IReviewService
{
  public ReviewService(IRepository<Review> repository, IMapper mapper) : base(repository, mapper) { }

  public IQueryable<ReviewReadDto> GetForProduct(Guid? productId)
  {
    var query = this.repository.GetAll();

    if (productId is Guid id)
      query = query.Where(r => r.ProductId == id);

    return this.mapper.ProjectTo<ReviewReadDto>(query.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id));
  }
}
