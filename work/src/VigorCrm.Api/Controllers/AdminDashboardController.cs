using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Admin;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("admin/dashboard")]
[Authorize(Roles = "admin")]
public class AdminDashboardController : ControllerBase
{
    private readonly IAdminDashboardService _svc;
    public AdminDashboardController(IAdminDashboardService svc) { _svc = svc; }

    [HttpGet("stock-sales")]
    public async Task<IActionResult> StockSales([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int top = 10)
    {
        var f = from ?? DateTime.UtcNow.AddDays(-30);
        var t = to   ?? DateTime.UtcNow;
        var res = await _svc.GetStockSalesSummaryAsync(f, t, Math.Clamp(top, 1, 50));
        return Ok(res);
    }
}
