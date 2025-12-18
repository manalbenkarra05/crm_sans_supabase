using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.External;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("public/feedback")]
public class PublicFeedbackController : ControllerBase
{
    private readonly IExternalFeedbackService _feedback;

    public PublicFeedbackController(IExternalFeedbackService feedback) => _feedback = feedback;

    [HttpPost]
    public async Task<ActionResult<FeedbackResponse>> Create([FromBody] FeedbackCreateRequest req, CancellationToken ct)
    {
        var r = await _feedback.CreateAsync(req, ct);
        return Ok(r);
    }
}
