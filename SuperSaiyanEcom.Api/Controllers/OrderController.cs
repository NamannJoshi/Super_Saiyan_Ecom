using AutoMapper;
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
  private readonly IMapper mapper;

  public OrderController(IOrderService orderService, IMapper mapper)
  {
    this.orderService = orderService;
    this.mapper = mapper;
  }

  [HttpGet]
  public ActionResult<IReadOnlyCollection<OrderDto>> Get([FromQuery] OrderStatus? status)
  {
    var orders = this.orderService.GetOrdersByUserId(this.User.GetUserId(), status).ToList();
    return Ok(this.mapper.Map<IReadOnlyCollection<OrderDto>>(orders));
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
