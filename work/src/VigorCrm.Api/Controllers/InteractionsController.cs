using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VigorCrm.Application.Interactions;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("interactions")]
[Authorize]
public class InteractionsController : ControllerBase
{
    private readonly IInteractionsService _svc;
    private readonly CreateInteractionValidator _createV = new();
    private readonly UpdateInteractionValidator _updateV = new();
    private readonly AddTypeValidator _addTypeV = new();

    public InteractionsController(IInteractionsService svc) { _svc = svc; }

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
        [FromQuery] string? search,
        [FromQuery] string? type,
        [FromQuery] Guid? groupId,
        [FromQuery] Guid? createdBy,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var currentUserId = CurrentUserId();
        var isAdmin = User.IsInRole("admin");
        var result = await _svc.GetAllAsync(
            search, type, groupId, createdBy, from, to,
            Math.Max(1, page), Math.Clamp(pageSize, 1, 500), currentUserId, isAdmin);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var it = await _svc.GetByIdAsync(id);
        return it is null ? NotFound() : Ok(it);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateInteractionRequest req)
    {
        var vr = await _createV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var created = await _svc.CreateAsync(CurrentUserId(), req);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateInteractionRequest req)
    {
        var vr = await _updateV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var updated = await _svc.UpdateAsync(id, req);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var currentUserId = CurrentUserId();
        var isAdmin = User.IsInRole("admin");
        await _svc.DeleteAsync(id, currentUserId, isAdmin);
        return NoContent();
    }

    [HttpPost("{id:guid}/types")]
    public async Task<IActionResult> AddType(Guid id, [FromBody] AddTypeRequest req)
    {
        var vr = await _addTypeV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var updated = await _svc.AddTypeAsync(id, req.Code);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}/types/{code}")]
    public async Task<IActionResult> RemoveType(Guid id, string code)
    {
        var updated = await _svc.RemoveTypeAsync(id, code);
        return Ok(updated);
    }
}
