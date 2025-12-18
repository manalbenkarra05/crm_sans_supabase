using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Profile;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("profile")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly IProfileService _svc;
    private readonly UpdateProfileValidator _validator = new();

    public ProfileController(IProfileService svc)
    {
        _svc = svc;
    }

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException());

    [HttpGet]
    public async Task<ActionResult<UserProfileDto>> Get()
        => Ok(await _svc.GetAsync(CurrentUserId()));

    [HttpPut]
    public async Task<ActionResult<UserProfileDto>> Update([FromBody] UpdateProfileRequest req)
    {
        var vr = await _validator.ValidateAsync(req);
        if (!vr.IsValid)
            return BadRequest(vr.ToDictionary());

        var updated = await _svc.UpdateAsync(CurrentUserId(), req);
        return Ok(updated);
    }
}
