using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrderController : ControllerBase
{
  private readonly IOrderService orderService;

  public OrderController(IOrderService orderService)
  {
    this.orderService = orderService;
  }

  // GET api/orders?status=&page=&pageSize=
  [HttpGet]
  public async Task<ActionResult<PagedResult<OrderDto>>> Get(
    [FromQuery] OrderStatus? status,
    [FromQuery] PageRequest paging,
    CancellationToken cancellationToken)
  {
    return Ok(await this.orderService.GetOrdersByUserId(this.User.GetUserId(), status, paging, cancellationToken));
  }

  [HttpPost("checkout")]
  public async Task<IActionResult> Checkout()
  {
    await this.orderService.Checkout(this.User.GetUserId());
    return NoContent();
  }

  [HttpPost("{orderId:guid}/cancel")]
  public async Task<IActionResult> Cancel(Guid orderId)
  {
    await this.orderService.CancelOrder(orderId);
    return NoContent();
  }
}
