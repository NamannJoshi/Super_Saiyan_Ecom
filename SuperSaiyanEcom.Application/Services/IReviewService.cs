using SuperSaiyanEcom.Application.Models;

namespace SuperSaiyanEcom.Application.Services;

public interface IReviewService : IService<ReviewWriteDto, ReviewReadDto>
{
  // Newest first; only the given product's reviews when productId is set.
  IQueryable<ReviewReadDto> GetForProduct(Guid? productId);
}
