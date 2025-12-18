using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VigorCrm.Application.Notes;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("notes")]
[Authorize]
public class NotesController : ControllerBase
{
    private readonly INotesService _svc;
    private readonly CreateNoteValidator _createV = new();
    private readonly UpdateNoteValidator _updateV = new();

    public NotesController(INotesService svc) { _svc = svc; }

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException());

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] Guid? userId, [FromQuery] Guid? groupId, [FromQuery] Guid? interactionId, [FromQuery] int limit = 100)
        => Ok(await _svc.ListAsync(search, userId, groupId, interactionId, Math.Clamp(limit, 1, 500)));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var n = await _svc.GetAsync(id);
        return n is null ? NotFound() : Ok(n);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateNoteRequest req)
    {
        var vr = await _createV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var created = await _svc.CreateAsync(CurrentUserId(), req);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateNoteRequest req)
    {
        var vr = await _updateV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var updated = await _svc.UpdateAsync(id, req);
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
