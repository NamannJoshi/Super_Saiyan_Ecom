using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

public class ReviewsController : CrudController<ReviewWriteDto, ReviewReadDto>
{
  public ReviewsController(IReviewService service) : base(service) { }
}
