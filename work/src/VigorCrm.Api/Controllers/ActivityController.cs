using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Activity;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("activity")]
[Authorize]
public class ActivityController : ControllerBase
{
    private readonly IActivityService _svc;
    public ActivityController(IActivityService svc) { _svc = svc; }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? entity, [FromQuery] string? entityId, [FromQuery] Guid? userId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int limit = 200)
    {
        var data = await _svc.ListAsync(new ActivityQuery(entity, entityId, userId, from, to), Math.Clamp(limit, 1, 1000));
        return Ok(data);
    }
}
