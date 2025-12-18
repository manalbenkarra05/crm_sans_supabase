using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Orders;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("orders")]
[Authorize] // external + staff
public class OrdersController : ControllerBase
{
    private readonly IOrdersService _svc;
    private readonly CreateOrderValidator _createV = new();
    private readonly UpdateOrderStatusValidator _statusV = new();

    public OrdersController(IOrdersService svc) { _svc = svc; }

    [HttpPost]
    [Authorize(Roles = "external,user,admin")]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest req)
    {
        var vr = await _createV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var customerId)) return Unauthorized();

        var order = await _svc.CreateAsync(customerId, req);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "external,user,admin")]
    public async Task<IActionResult> Get(Guid id)
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var userId)) return Unauthorized();
        var isAdmin = User.IsInRole("admin") || User.IsInRole("user");
        var o = await _svc.GetAsync(id, userId, isAdmin);
        return o is null ? NotFound() : Ok(o);
    }

    [HttpGet("me")]
    [Authorize(Roles = "external")]
    public async Task<IActionResult> ListMine([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var customerId)) return Unauthorized();
        return Ok(await _svc.ListMyAsync(customerId, Math.Max(1, page), Math.Clamp(pageSize, 1, 200)));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "admin,user")] // staff only
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateOrderStatusRequest req)
    {
        var vr = await _statusV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());
        var o = await _svc.UpdateStatusAsync(id, req.Status);
        return Ok(o);
    }
}
