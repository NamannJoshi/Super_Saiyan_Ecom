using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperSaiyanEcom.Api.Extensions;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

// A user manages only their own addresses; the owner is always the token's user id.
[ApiController]
[Route("api/shipping-addresses")]
[Authorize]
public class ShippingAddressesController : ControllerBase
{
  private readonly IShippingAddressService addressService;

  public ShippingAddressesController(IShippingAddressService addressService)
  {
    this.addressService = addressService;
  }

  [HttpGet]
  public async Task<ActionResult<List<ShippingAddressReadDto>>> GetMine(CancellationToken cancellationToken)
  {
    return Ok(await this.addressService.GetMine(this.User.GetUserId(), cancellationToken));
  }

  [HttpPost]
  public async Task<ActionResult<ShippingAddressReadDto>> Create([FromBody] ShippingAddressWriteDto payload, CancellationToken cancellationToken)
  {
    var created = await this.addressService.Create(this.User.GetUserId(), payload, cancellationToken);
    return StatusCode(StatusCodes.Status201Created, created);
  }

  [HttpPut("{id:guid}")]
  public async Task<IActionResult> Update(Guid id, [FromBody] ShippingAddressWriteDto payload, CancellationToken cancellationToken)
  {
    await this.addressService.Update(this.User.GetUserId(), id, payload, cancellationToken);
    return NoContent();
  }

  [HttpDelete("{id:guid}")]
  public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
  {
    await this.addressService.Delete(this.User.GetUserId(), id, cancellationToken);
    return NoContent();
  }
}
