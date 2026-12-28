using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

// Reads are public. Writing needs a login, and a review can only be changed by its author or an admin.
public class ReviewsController : CrudController<ReviewWriteDto, ReviewReadDto>
{
  private readonly IReviewService reviewService;

  public ReviewsController(IReviewService service) : base(service)
  {
    this.reviewService = service;
  }

  // Replaced by GetReviews, which can filter by product.
  [NonAction]
  public override Task<ActionResult<List<ReviewReadDto>>> GetAll(CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  // GET api/reviews?productId= : newest first.
  [HttpGet]
  [EnableRateLimiting(RateLimitPolicies.PublicRead)]
  public async Task<ActionResult<List<ReviewReadDto>>> GetReviews([FromQuery] Guid? productId, CancellationToken cancellationToken)
  {
    return Ok(await this.reviewService.GetForProduct(productId).ToListAsync(cancellationToken));
  }

  [Authorize]
  public override Task<IActionResult> Create([FromBody] ReviewWriteDto payload, CancellationToken cancellationToken)
  {
    // The author always comes from the token; a UserId in the body is ignored.
    payload.UserId = this.User.GetUserId();
    return base.Create(payload, cancellationToken);
  }

  [Authorize]
  public override async Task<IActionResult> Update(Guid id, [FromBody] ReviewWriteDto payload, CancellationToken cancellationToken)
  {
    var existing = await this.GetOwnedReview(id, cancellationToken);
    if (existing is null) return NotFound();

    // The author and product can't be reassigned.
    payload.UserId = existing.UserId;
    payload.ProductId = existing.ProductId;
    return await base.Update(id, payload, cancellationToken);
  }

  [Authorize]
  public override async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
  {
    if (await this.GetOwnedReview(id, cancellationToken) is null) return NotFound();
    return await base.Delete(id, cancellationToken);
  }

  // The review if it exists and the caller is its author or an admin; otherwise null (404, no id probing).
  private async Task<ReviewReadDto?> GetOwnedReview(Guid id, CancellationToken cancellationToken)
  {
    var review = await this.service.GetById(new object[] { id }, cancellationToken);
    return review is not null && (this.User.IsAdmin() || review.UserId == this.User.GetUserId()) ? review : null;
  }
}
