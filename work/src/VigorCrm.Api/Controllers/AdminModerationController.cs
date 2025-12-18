using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Admin;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("admin/moderation")]
[Authorize(Roles = "admin")]
public class AdminModerationController : ControllerBase
{
    private readonly IAdminModerationService _svc;
    public AdminModerationController(IAdminModerationService svc) { _svc = svc; }

    [HttpPost("groups/{groupId:guid}/lock")]
    public async Task<IActionResult> LockGroup(Guid groupId, [FromBody] LockGroupRequest req)
    {
        var adminId = GetUserId();
        await _svc.LockGroupAsync(adminId, groupId, req.Reason);
        return NoContent();
    }

    [HttpPost("groups/{groupId:guid}/unlock")]
    public async Task<IActionResult> UnlockGroup(Guid groupId, [FromBody] LockGroupRequest req)
    {
        var adminId = GetUserId();
        await _svc.UnlockGroupAsync(adminId, groupId, req.Reason);
        return NoContent();
    }

    [HttpPost("interactions/{interactionId:guid}/lock")]
    public async Task<IActionResult> LockInteraction(Guid interactionId, [FromBody] LockInteractionRequest req)
    {
        var adminId = GetUserId();
        await _svc.LockInteractionAsync(adminId, interactionId, req.Reason);
        return NoContent();
    }

    [HttpPost("interactions/{interactionId:guid}/unlock")]
    public async Task<IActionResult> UnlockInteraction(Guid interactionId, [FromBody] LockInteractionRequest req)
    {
        var adminId = GetUserId();
        await _svc.UnlockInteractionAsync(adminId, interactionId, req.Reason);
        return NoContent();
    }

    [HttpPost("chat-sessions/{sessionId:guid}/close")]
    public async Task<IActionResult> CloseChat(Guid sessionId, [FromBody] CloseChatSessionRequest req)
    {
        var adminId = GetUserId();
        await _svc.CloseChatSessionAsync(adminId, sessionId, req.Reason);
        return NoContent();
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var id)) throw new UnauthorizedAccessException();
        return id;
    }
}
