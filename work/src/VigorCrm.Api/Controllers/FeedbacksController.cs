using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Feedbacks;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("feedbacks")]
[Authorize(Roles = "external")]
public class FeedbacksController : ControllerBase
{
    private readonly IFeedbackService _svc;
    private readonly CreateFeedbackValidator _val = new();

    public FeedbacksController(IFeedbackService svc) { _svc = svc; }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFeedbackRequest req)
    {
        var vr = await _val.ValidateAsync(req);
        if (!vr.IsValid) return BadRequest(vr.ToDictionary());

        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var customerId)) return Unauthorized();

        var res = await _svc.CreateAsync(customerId, req);
        return Ok(res);
    }
}
