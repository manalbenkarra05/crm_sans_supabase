using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VigorCrm.Application.Recognition;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("api/recognition")]
[Authorize(Roles = "admin")]
public class RecognitionController : ControllerBase
{
    private readonly IRecognitionService _recognitionService;

    public RecognitionController(IRecognitionService recognitionService)
    {
        _recognitionService = recognitionService;
    }

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException());

    [HttpGet("quarterly/{year:int}/{quarter:int}")]
    public async Task<ActionResult<RecognitionStatsDto>> GetQuarterlyStats(int year, int quarter)
    {
        if (quarter < 1 || quarter > 4)
            return BadRequest("Le trimestre doit être entre 1 et 4");

        var stats = await _recognitionService.GetQuarterlyStatsAsync(year, quarter);
        return Ok(stats);
    }

    [HttpGet("top-performers")]
    public async Task<ActionResult<PerformerDto[]>> GetTopPerformers(
        [FromQuery] int year,
        [FromQuery] int quarter,
        [FromQuery] int limit = 10)
    {
        if (quarter < 1 || quarter > 4)
            return BadRequest("Le trimestre doit être entre 1 et 4");

        var performers = await _recognitionService.GetTopPerformersAsync(year, quarter, limit);
        return Ok(performers);
    }

    [HttpPost("congratulate")]
    public async Task<IActionResult> SendCongratulation([FromBody] SendCongratulationRequest request)
    {
        try
        {
            await _recognitionService.SendCongratulationAsync(
                CurrentUserId(),
                request.UserId,
                request.BadgeType,
                request.Reason
            );
            return Ok(new { message = "Félicitations envoyées avec succès" });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}

