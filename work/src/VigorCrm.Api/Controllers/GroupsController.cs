using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VigorCrm.Application.Groups;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("groups")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly IGroupsService _groups;
    private readonly CreateGroupValidator _createValidator = new();
    private readonly UpdateGroupValidator _updateValidator = new();
    private readonly AddMemberValidator _addMemberValidator = new();

    public GroupsController(IGroupsService groups) { _groups = groups; }

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.Sid) ?? throw new UnauthorizedAccessException());

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] string? visibility, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await _groups.GetAllAsync(search, visibility, Math.Max(1, page), Math.Clamp(pageSize, 1, 200)));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var g = await _groups.GetByIdAsync(id);
        return g is null ? NotFound() : Ok(g);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGroupRequest req)
    {
        var vr = await _createValidator.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var created = await _groups.CreateAsync(CurrentUserId(), req);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "admin")] // ou contrôle fin (owner/manager) plus tard
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGroupRequest req)
    {
        var vr = await _updateValidator.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var updated = await _groups.UpdateAsync(id, req);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _groups.DeleteAsync(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/members")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> AddMember(Guid id, [FromBody] AddMemberRequest req)
    {
        var vr = await _addMemberValidator.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var updated = await _groups.AddMemberAsync(id, req);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId)
    {
        await _groups.RemoveMemberAsync(id, userId);
        return NoContent();
    }
}
