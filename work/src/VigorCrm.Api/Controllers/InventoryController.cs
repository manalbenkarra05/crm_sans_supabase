// Inventory API disabled for now; controller kept commented to avoid build errors.
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using VigorCrm.Application.Inventory;
//
//namespace VigorCrm.Api.Controllers;
//
//[ApiController]
//[Route("inventory")]
//[Authorize(Roles = "admin,user")]
//public class InventoryController : ControllerBase
//{
//    private readonly IInventoryService _svc;
//    public InventoryController(IInventoryService svc) { _svc = svc; }
//
//    [HttpPost("adjust")]
//    public async Task<IActionResult> Adjust([FromBody] StockAdjustRequest req)
//    {
//        var userId = User?.FindFirst("sub")?.Value;
//        if (string.IsNullOrEmpty(userId)) return Unauthorized();
//        await _svc.StockAdjustAsync(req, Guid.Parse(userId));
//        return NoContent();
//    }
//
//    [HttpGet("product/{id:guid}")]
//    public async Task<ActionResult<StockView>> GetProductStock(Guid id)
//        => Ok(await _svc.GetStockAsync(id));
//
//    [HttpGet("list")]
//    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null)
//        => Ok(await _svc.GetStockListAsync(Math.Max(page, 1), Math.Clamp(pageSize, 1, 200), search));
//}
