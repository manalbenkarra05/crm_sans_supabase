using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VigorCrm.Application.Dashboard;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<DashboardStatsDto>> GetStats()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        Guid? userId = null;
        
        if (Guid.TryParse(userIdClaim, out var parsedUserId))
        {
            userId = parsedUserId;
        }

        var isAdmin = User.IsInRole("admin");
        var stats = await _dashboardService.GetStatsAsync(userId, isAdmin);
        return Ok(stats);
    }

    [HttpGet("activities")]
    public async Task<ActionResult<RecentActivityDto[]>> GetRecentActivities([FromQuery] int limit = 10)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        Guid? userId = null;
        
        if (Guid.TryParse(userIdClaim, out var parsedUserId))
        {
            userId = parsedUserId;
        }

        var isAdmin = User.IsInRole("admin");
        var activities = await _dashboardService.GetRecentActivitiesAsync(userId, limit, isAdmin);
        return Ok(activities);
    }
}

