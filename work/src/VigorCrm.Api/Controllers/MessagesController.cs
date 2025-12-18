using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VigorCrm.Application.Messages;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("messages")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly IMessagesService _svc;
    private readonly CreateMessageValidator _createV = new();
    private readonly UpdateMessageStatusValidator _statusV = new();

    public MessagesController(IMessagesService svc) { _svc = svc; }

    private Guid CurrentUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue(ClaimTypes.Name)
               ?? User.FindFirstValue(ClaimTypes.Sid)
               ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? interactionId,
        [FromQuery] Guid? participantId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _svc.ListAsync(interactionId, participantId, search, Math.Max(1, page), Math.Clamp(pageSize, 1, 200));
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var m = await _svc.GetAsync(id);
        return m is null ? NotFound() : Ok(m);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMessageRequest req)
    {
        var vr = await _createV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var created = await _svc.CreateAsync(CurrentUserId(), req);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPatch("{id:guid}/receipts/{recipientId:guid}")]
    public async Task<IActionResult> UpdateReceipt(Guid id, Guid recipientId, [FromBody] UpdateMessageStatusRequest req)
    {
        var vr = await _statusV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var updated = await _svc.UpdateReceiptAsync(id, recipientId, req.Status);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _svc.DeleteAsync(id);
        return NoContent();
    }
}
