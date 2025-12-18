using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Admin;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("admin/notifications")]
[Authorize(Roles = "admin")]
public class AdminNotificationsController : ControllerBase
{
    private readonly IAdminNotificationsService _svc;
    public AdminNotificationsController(IAdminNotificationsService svc) { _svc = svc; }

    [HttpPost]
    public async Task<IActionResult> Send([FromBody] SendNotificationRequest req)
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var adminId)) return Unauthorized();
        var n = await _svc.SendAsync(adminId, req);
        return Ok(n);
    }
}
