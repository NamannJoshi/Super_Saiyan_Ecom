using AutoMapper;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.RepoInterfaces;
using SuperSaiyanEcom.Domain.Entities;

namespace SuperSaiyanEcom.Application.Services.Implementations;

public class ReviewService : Service<ReviewWriteDto, ReviewReadDto, Review>, IReviewService
{
  public ReviewService(IRepository<Review> repository, IMapper mapper) : base(repository, mapper) { }
}
