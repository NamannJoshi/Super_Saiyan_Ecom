using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuperSaiyanEcom.Application.Services;

namespace SuperSaiyanEcom.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class CrudController<WriteDto, ReadDto> : ControllerBase
{
  protected readonly IService<WriteDto, ReadDto> service;

  protected CrudController(IService<WriteDto, ReadDto> service)
  {
    this.service = service;
  }

  [HttpGet]
  public virtual async Task<ActionResult<List<ReadDto>>> GetAll(CancellationToken cancellationToken)
  {
    return Ok(await this.service.GetAll().ToListAsync(cancellationToken));
  }

  [HttpGet("{id:guid}")]
  public virtual async Task<ActionResult<ReadDto>> GetById(Guid id, CancellationToken cancellationToken)
  {
    var result = await this.service.GetById(new object[] { id }, cancellationToken);
    return result is null ? NotFound() : Ok(result);
  }

  [HttpPost]
  public virtual async Task<IActionResult> Create([FromBody] WriteDto payload, CancellationToken cancellationToken)
  {
    await this.service.Create(payload, cancellationToken);
    return StatusCode(StatusCodes.Status201Created);
  }

  [HttpPut("{id:guid}")]
  public virtual async Task<IActionResult> Update(Guid id, [FromBody] WriteDto payload, CancellationToken cancellationToken)
  {
    var ids = new object[] { id };
    if (await this.service.GetById(ids, cancellationToken) is null) return NotFound();

    await this.service.Update(payload, ids, cancellationToken);
    return NoContent();
  }

  [HttpDelete("{id:guid}")]
  public virtual async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
  {
    var ids = new object[] { id };
    if (await this.service.GetById(ids, cancellationToken) is null) return NotFound();

    await this.service.Delete(ids, cancellationToken);
    return NoContent();
  }
}
