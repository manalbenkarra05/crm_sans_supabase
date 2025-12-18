using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Linq;
using VigorCrm.Application.Employee;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("employee/interactions")]
[Authorize(Roles = "user,admin")]
public class EmployeeInteractionsController : ControllerBase
{
    private readonly IEmployeeInteractionsService _svc;
    private readonly bool _isDevelopment;
    private readonly Guid? _devFallbackUserId;

    public EmployeeInteractionsController(
        IEmployeeInteractionsService svc,
        IWebHostEnvironment env,
        IConfiguration configuration)
    {
        _svc = svc;
        _isDevelopment = env.IsDevelopment();
        if (Guid.TryParse(configuration["Debug:FallbackUserId"], out var userId))
        {
            _devFallbackUserId = userId;
        }
    }

    private Guid Me()
    {
        // Récupérer l'identifiant utilisateur à partir des claims JWT
        // On supporte à la fois le subject standard (sub) et NameIdentifier
        var claimValue =
            User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value ??
            User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ??
            User.FindFirst("sub")?.Value ??
            User.FindFirst("nameid")?.Value;

        if (Guid.TryParse(claimValue, out var id))
        {
            return id;
        }

        if (Request.Headers.TryGetValue("X-Debug-UserId", out var headerValues) &&
            Guid.TryParse(headerValues.FirstOrDefault(), out id))
        {
            return id;
        }

        if (Request.Query.TryGetValue("debugUserId", out var queryValues) &&
            Guid.TryParse(queryValues.FirstOrDefault(), out id))
        {
            return id;
        }

        if (_isDevelopment && _devFallbackUserId.HasValue)
        {
            return _devFallbackUserId.Value;
        }

        throw new UnauthorizedAccessException("Aucun utilisateur authentifié. Fournissez un bearer token, le header 'X-Debug-UserId' ou définissez Debug:FallbackUserId en développement.");
    }

    // ---------- Notifications ----------
    [HttpGet("notifications")]
    public Task<MyNotificationDto[]> MyNotifications([FromQuery] bool unreadOnly = false)
        => _svc.GetMyNotificationsAsync(Me(), unreadOnly);

    [HttpPost("notifications/{id:guid}/read")]
    public async Task<IActionResult> ReadNotif(Guid id)
    {
        await _svc.MarkNotificationReadAsync(Me(), id);
        return NoContent();
    }

    // ---------- Meetings / Groupes ----------
    [HttpPost("meetings/groups")]
    public Task<MeetingGroupDto> CreateMeetingGroup([FromBody] CreateMeetingGroupRequest req)
        => _svc.CreateMeetingGroupAsync(Me(), req);

    [HttpPost("meetings/groups/{groupId:guid}/members")]
    public async Task<IActionResult> AddMember(Guid groupId, [FromBody] AddMemberToGroupRequest req)
    {
        await _svc.AddMemberAsync(Me(), groupId, req);
        return NoContent();
    }

    [HttpDelete("meetings/groups/{groupId:guid}/members")]
    public async Task<IActionResult> RemoveMember(Guid groupId, [FromBody] RemoveMemberFromGroupRequest req)
    {
        await _svc.RemoveMemberAsync(Me(), groupId, req.UserId);
        return NoContent();
    }

    [HttpPost("meetings/groups/{groupId:guid}/thread")]
    public Task<EnsureMeetingThreadResponse> EnsureThread(Guid groupId)
        => _svc.EnsureMeetingThreadAsync(groupId, Me());

    [HttpPost("meetings/interactions/{interactionId:guid}/messages")]
    public async Task<IActionResult> PostMessage(Guid interactionId, [FromBody] PostMessageRequest req)
    {
        var isAdmin = User.IsInRole("admin");
        try
        {
            var msg = await _svc.PostMessageAsync(Me(), interactionId, req, isAdmin);
            return Ok(msg);
        }
        catch (InvalidOperationException ex)
        {
            // Erreurs métier (ex: réunion terminée) → 400
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("meetings/interactions/{interactionId:guid}/messages")]
    public Task<MessageDto[]> ListMessages(Guid interactionId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        => _svc.ListMessagesAsync(interactionId, page, pageSize);

    [HttpPost("meetings/messages/seen")]
    public async Task<IActionResult> MarkSeen([FromBody] MarkSeenRequest req)
    {
        await _svc.MarkMessageSeenAsync(Me(), req.MessageId);
        return NoContent();
    }

    [HttpGet("meetings/messages/{messageId:guid}/viewers")]
    public Task<MessageViewerDto[]> Viewers(Guid messageId)
        => _svc.ListMessageViewersAsync(messageId);

    [HttpPost("meetings/interactions/{interactionId:guid}/end")]
    public async Task<IActionResult> EndMeeting(Guid interactionId)
    {
        try
        {
            await _svc.EndMeetingAsync(Me(), interactionId);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            // Erreurs métier (ex: pas une réunion) → 400
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("meetings/interactions/{interactionId:guid}/resume")]
    public async Task<IActionResult> ResumeMeeting(Guid interactionId)
    {
        try
        {
            await _svc.ResumeMeetingAsync(Me(), interactionId);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            // Erreurs métier (ex: pas une réunion) → 400
            return BadRequest(new { message = ex.Message });
        }
    }

    // ---------- Appels / Emails ----------
    [HttpPost("calls")]
    public async Task<IActionResult> LogCall([FromBody] LogCallRequest req)
    {
        await _svc.LogCallAsync(Me(), req);
        return NoContent();
    }

    [HttpPost("emails")]
    public async Task<IActionResult> LogEmail([FromBody] LogEmailRequest req)
    {
        await _svc.LogEmailAsync(Me(), req);
        return NoContent();
    }

    // ---------- Externe (chat) ----------
    [HttpPost("external/chats")]
    public Task<Guid> StartExternalChat([FromBody] StartExternalChatRequest req)
        => _svc.StartExternalChatAsync(Me(), req);

    [HttpPost("external/chats/messages")]
    public Task<ChatMessageDto> SendChat([FromBody] SendChatMessageRequest req)
        => _svc.SendChatMessageAsync(Me(), req);

    [HttpGet("external/chats/{sessionId:guid}/messages")]
    public Task<ChatMessageDto[]> ListChat(Guid sessionId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        => _svc.ListChatMessagesAsync(sessionId, page, pageSize);
}
