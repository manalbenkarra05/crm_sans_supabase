using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VigorCrm.Application.Reminders;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("reminders")]
[Authorize]
public class RemindersController : ControllerBase
{
    private readonly IRemindersService _svc;
    private readonly CreateReminderValidator _createV = new();
    private readonly UpdateReminderValidator _updateV = new();
    private readonly PatchReminderStatusValidator _statusV = new();

    public RemindersController(IRemindersService svc) { _svc = svc; }

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException());

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? assignedTo,
        [FromQuery] string? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] Guid? userId,
        [FromQuery] Guid? groupId,
        [FromQuery] Guid? interactionId,
        [FromQuery] int limit = 100)
    {
        var currentUserId = CurrentUserId();
        var isAdmin = User.IsInRole("admin");
        var data = await _svc.ListAsync(assignedTo, status, from, to, userId, groupId, interactionId, Math.Clamp(limit, 1, 500), currentUserId, isAdmin);
        return Ok(data);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var r = await _svc.GetAsync(id);
        return r is null ? NotFound() : Ok(r);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReminderRequest req)
    {
        var vr = await _createV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var created = await _svc.CreateAsync(CurrentUserId(), req);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateReminderRequest req)
    {
        var vr = await _updateV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var updated = await _svc.UpdateAsync(id, req);
        return Ok(updated);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> PatchStatus(Guid id, [FromBody] PatchReminderStatusRequest req)
    {
        var vr = await _statusV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var updated = await _svc.SetStatusAsync(id, req.Status);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _svc.DeleteAsync(id, CurrentUserId(), User.IsInRole("admin"));
        return NoContent();
    }
}
