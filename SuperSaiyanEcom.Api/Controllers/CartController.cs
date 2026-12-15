using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController : ControllerBase
{
  private readonly ICartService cartService;

  public CartController(ICartService cartService)
  {
    this.cartService = cartService;
  }

  [HttpGet]
  public async Task<ActionResult<CartDto>> Get(CancellationToken cancellationToken)
  {
    return Ok(await this.cartService.GetActiveCartByUserId(this.User.GetUserId(), cancellationToken));
  }

  [HttpPost("items")]
  public async Task<IActionResult> AddItem([FromBody] CartWriteDto payload, CancellationToken cancellationToken)
  {
    await this.cartService.AddItem(this.User.GetUserId(), payload, cancellationToken);
    return NoContent();
  }

  [HttpPut("items")]
  public async Task<IActionResult> SetQuantity([FromBody] CartWriteDto payload, CancellationToken cancellationToken)
  {
    await this.cartService.SetQuantity(this.User.GetUserId(), payload, cancellationToken);
    return NoContent();
  }

  [HttpDelete("items/{productId:guid}")]
  public async Task<IActionResult> RemoveItem(Guid productId, CancellationToken cancellationToken)
  {
    await this.cartService.RemoveItem(this.User.GetUserId(), productId, cancellationToken);
    return NoContent();
  }

  [HttpDelete]
  public async Task<IActionResult> Clear(CancellationToken cancellationToken)
  {
    await this.cartService.ClearCart(this.User.GetUserId(), cancellationToken);
    return NoContent();
  }
}
