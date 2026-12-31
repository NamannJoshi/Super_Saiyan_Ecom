using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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
  private const string AdminRole = nameof(UserRole.Admin);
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

  // GET api/orders/all?status=&page=&pageSize= : every user's orders.
  [HttpGet("all")]
  [Authorize(Roles = AdminRole)]
  public async Task<ActionResult<PagedResult<OrderDto>>> GetAll(
    [FromQuery] OrderStatus? status,
    [FromQuery] PageRequest paging,
    CancellationToken cancellationToken)
  {
    return Ok(await this.orderService.GetAllOrders(status, paging, cancellationToken));
  }

  // Owner or admin.
  [HttpGet("{orderId:guid}")]
  public async Task<ActionResult<OrderDto>> GetById(Guid orderId)
  {
    return Ok(await this.orderService.GetOrder(orderId, this.User.GetUserId(), this.User.IsAdmin()));
  }

  [HttpPost("checkout")]
  [EnableRateLimiting(RateLimitPolicies.Checkout)]
  public async Task<ActionResult<OrderDto>> Checkout([FromBody] CheckoutRequestDto? request)
  {
    var order = await this.orderService.Checkout(this.User.GetUserId(), request?.ShippingAddressId);
    return StatusCode(StatusCodes.Status201Created, order);
  }

  // Owner or admin.
  [HttpPost("{orderId:guid}/cancel")]
  [EnableRateLimiting(RateLimitPolicies.Checkout)]
  public async Task<IActionResult> Cancel(Guid orderId)
  {
    await this.orderService.CancelOrder(orderId, this.User.GetUserId(), this.User.IsAdmin());
    return NoContent();
  }

  [HttpPut("{orderId:guid}/status")]
  [Authorize(Roles = AdminRole)]
  public async Task<IActionResult> UpdateStatus(Guid orderId, [FromBody] UpdateOrderStatusDto payload)
  {
    await this.orderService.UpdateOrderStatus(orderId, payload.Status);
    return NoContent();
  }

  [HttpDelete("{orderId:guid}")]
  [Authorize(Roles = AdminRole)]
  public async Task<IActionResult> Delete(Guid orderId)
  {
    await this.orderService.DeleteOrder(orderId);
    return NoContent();
  }
}
