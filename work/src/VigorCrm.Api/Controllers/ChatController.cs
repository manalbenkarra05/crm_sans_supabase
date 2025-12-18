using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Chat;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("chat")]
[Authorize(Roles = "external")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chat;

    public ChatController(IChatService chat) { _chat = chat; }

    [HttpPost("sessions")]
    public async Task<IActionResult> Start([FromBody] StartSessionRequest req)
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var customerId)) return Unauthorized();
        var s = await _chat.StartAsync(customerId, req.Channel);
        return Ok(s);
    }

    [HttpPost("sessions/{sessionId:guid}/messages")]
    public async Task<IActionResult> Send(Guid sessionId, [FromBody] ChatMessageRequest req)
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var customerId)) return Unauthorized();
        var turn = await _chat.SendAsync(customerId, sessionId, req.Text);
        return Ok(turn);
    }

    [HttpGet("sessions/{sessionId:guid}/history")]
    public async Task<IActionResult> History(Guid sessionId)
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var customerId)) return Unauthorized();
        var msgs = await _chat.HistoryAsync(customerId, sessionId);
        return Ok(msgs);
    }

    [HttpPatch("sessions/{sessionId:guid}/close")]
    public async Task<IActionResult> Close(Guid sessionId)
    {
        var sub = User.FindFirst("sub")?.Value ?? User.FindFirst("nameid")?.Value;
        if (!Guid.TryParse(sub, out var customerId)) return Unauthorized();
        await _chat.CloseAsync(customerId, sessionId);
        return NoContent();
    }
}
