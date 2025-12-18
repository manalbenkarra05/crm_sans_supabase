using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Deals;
using System.Security.Claims;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("deals")]
[Authorize]
public class DealsController : ControllerBase
{
    private readonly IDealsService _svc;
    private readonly CreateDealValidator _createV = new();
    private readonly UpdateDealValidator _updateV = new();
    private readonly AddDealItemValidator _addItemV = new();
    private readonly UpdateDealItemValidator _updItemV = new();

    public DealsController(IDealsService svc) { _svc = svc; }

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException());

    private bool IsAdmin() => User.IsInRole("admin");

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search, [FromQuery] string? stage, [FromQuery] Guid? ownerId, [FromQuery] Guid? customerId,
        [FromQuery] DateTime? closeFrom, [FromQuery] DateTime? closeTo,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = CurrentUserId();
        var isAdmin = IsAdmin();
        var effectiveOwner = isAdmin ? ownerId : userId;
        var data = await _svc.ListAsync(search, stage, effectiveOwner, customerId, closeFrom, closeTo, Math.Max(1, page), Math.Clamp(pageSize, 1, 500), userId, isAdmin);
        return Ok(data);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var d = await _svc.GetAsync(id, CurrentUserId(), IsAdmin());
        return d is null ? NotFound() : Ok(d);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDealRequest req)
    {
        if (!IsAdmin())
            req = req with { OwnerId = CurrentUserId() };

        var vr = await _createV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());
        var created = await _svc.CreateAsync(req, CurrentUserId(), IsAdmin());
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDealRequest req)
    {
        var vr = await _updateV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());
        var updated = await _svc.UpdateAsync(id, req, CurrentUserId(), IsAdmin());
        return Ok(updated);
    }

    [HttpPatch("{id:guid}/stage")]
    public async Task<IActionResult> SetStage(Guid id, [FromQuery] string stage)
        => Ok(await _svc.SetStageAsync(id, stage, CurrentUserId(), IsAdmin()));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _svc.DeleteAsync(id, CurrentUserId(), IsAdmin());
        return NoContent();
    }

    // ----- Items -----

    [HttpPost("{dealId:guid}/items")]
    public async Task<IActionResult> AddItem(Guid dealId, [FromBody] AddDealItemRequest req)
    {
        var vr = await _addItemV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());
        var updated = await _svc.AddItemAsync(dealId, req, CurrentUserId(), IsAdmin());
        return Ok(updated);
    }

    [HttpPut("{dealId:guid}/items/{productId:guid}")]
    public async Task<IActionResult> UpdateItem(Guid dealId, Guid productId, [FromBody] UpdateDealItemRequest req)
    {
        var vr = await _updItemV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());
        var updated = await _svc.UpdateItemAsync(dealId, productId, req, CurrentUserId(), IsAdmin());
        return Ok(updated);
    }

    [HttpDelete("{dealId:guid}/items/{productId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid dealId, Guid productId)
    {
        var updated = await _svc.RemoveItemAsync(dealId, productId, CurrentUserId(), IsAdmin());
        return Ok(updated);
    }
}
