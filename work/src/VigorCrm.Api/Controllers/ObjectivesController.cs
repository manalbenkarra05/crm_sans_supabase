using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Objectives;
using VigorCrm.Application.Common;
using System.Security.Claims;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("objectives")]
[Authorize]
public class ObjectivesController : ControllerBase
{
    private readonly IObjectivesService _svc;

    public ObjectivesController(IObjectivesService svc) => _svc = svc;

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException());

    [HttpGet]
    public async Task<ActionResult<PagedResult<ObjectiveListItem>>> List(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] Guid? assigneeId,
        [FromQuery] Guid? createdBy,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var data = await _svc.GetAllAsync(
            search,
            status,
            assigneeId,
            createdBy,
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 200),
            CurrentUserId(),
            User.IsInRole("admin"));
        return Ok(data);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ObjectiveDetails>> Get(Guid id)
    {
        var obj = await _svc.GetByIdAsync(id, CurrentUserId(), User.IsInRole("admin"));
        return obj is null ? NotFound() : Ok(obj);
    }

    [HttpPost]
    public async Task<ActionResult<ObjectiveDetails>> Create([FromBody] CreateObjectiveRequest req)
    {
        var created = await _svc.CreateAsync(CurrentUserId(), req);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ObjectiveDetails>> Update(Guid id, [FromBody] UpdateObjectiveRequest req)
    {
        var updated = await _svc.UpdateAsync(id, req, CurrentUserId(), User.IsInRole("admin"));
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _svc.DeleteAsync(id, CurrentUserId(), User.IsInRole("admin"));
        return NoContent();
    }
}

