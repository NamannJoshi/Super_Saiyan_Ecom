using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SuperSaiyanEcom.Application.Models;
using SuperSaiyanEcom.Application.Options;
using SuperSaiyanEcom.Application.Services;
using SuperSaiyanEcom.Domain.Enums;

namespace SuperSaiyanEcom.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class UploadsController : ControllerBase
{
  private readonly CloudinarySettings settings;

  public UploadsController(CloudinarySettings settings)
  {
    this.settings = settings;
  }

  // The browser uploads straight to Cloudinary with these short-lived parameters; the API secret never leaves the server.
  [HttpPost("signature")]
  public ActionResult<UploadSignatureDto> CreateSignature()
  {
    if (!this.settings.IsConfigured)
      return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, detail: "Image uploads are not configured on the server.");

    return Ok(CloudinaryUploads.CreateSignature(this.settings, DateTimeOffset.UtcNow));
  }
}
