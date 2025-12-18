using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Products;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("products")]
[Authorize(Roles = "admin")]
public class ProductsController : ControllerBase
{
    private readonly IProductsService _svc;
    private readonly CreateProductValidator _createV = new();
    private readonly UpdateProductValidator _updateV = new();

    public ProductsController(IProductsService svc) { _svc = svc; }

    [HttpGet]
    [AllowAnonymous] // si tu veux lister dans le front public
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] bool? active, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => Ok(await _svc.ListAsync(search, active, Math.Max(1, page), Math.Clamp(pageSize, 1, 200)));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(Guid id)
    {
        var p = await _svc.GetAsync(id);
        return p is null ? NotFound() : Ok(p);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest req)
    {
        var vr = await _createV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());
        var created = await _svc.CreateAsync(req);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest req)
    {
        var vr = await _updateV.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());
        var updated = await _svc.UpdateAsync(id, req);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _svc.DeleteAsync(id);
        return NoContent();
    }
}
