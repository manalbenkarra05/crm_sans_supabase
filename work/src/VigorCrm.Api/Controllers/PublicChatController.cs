using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.External;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("public/chat")]
public class PublicChatController : ControllerBase
{
    private readonly IExternalChatService _chat;

    public PublicChatController(IExternalChatService chat) => _chat = chat;

    [HttpPost("sessions")]
    public async Task<ActionResult<ChatSessionResponse>> Start([FromBody] StartChatRequest req, CancellationToken ct)
    {
        var s = await _chat.StartSessionAsync(req.CustomerId, req.Channel ?? "web", ct);
        return Ok(s);
    }

    [HttpPost("messages")]
    public async Task<ActionResult<ChatMessageResponse>> Post([FromBody] ChatPostMessageRequest req, CancellationToken ct)
    {
        var r = await _chat.PostMessageAsync(req, ct);
        return Ok(r);
    }

    [HttpGet("messages")]
    public async Task<ActionResult<List<ChatMessageResponse>>> Get([FromQuery] Guid sessionId, [FromQuery] Guid customerId, CancellationToken ct)
    {
        var list = await _chat.GetMessagesAsync(sessionId, customerId, ct);
        return Ok(list);
    }
}

public record StartChatRequest(Guid CustomerId, string? Channel);
