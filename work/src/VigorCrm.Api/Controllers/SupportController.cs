using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("api/support")]
[Authorize]
public class SupportController : ControllerBase
{
    private readonly CrmDbContext _context;

    public SupportController(CrmDbContext context)
    {
        _context = context;
    }

    // GET: api/support/pending
    [HttpGet("pending")]
    public async Task<IActionResult> GetPendingRequests()
    {
        var pendingSessions = await _context.ChatSessions
            .Where(s => s.Status == "pending")
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new
            {
                s.Id,
                s.CustomerId,
                CustomerName = _context.AppUsers
                    .Where(u => u.Id == s.CustomerId)
                    .Select(u => u.FirstName + " " + u.LastName)
                    .FirstOrDefault(),
                LastMessage = _context.ChatMessages
                    .Where(m => m.SessionId == s.Id)
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => m.Text)
                    .FirstOrDefault(),
                s.CreatedAt
            })
            .ToListAsync();

        return Ok(pendingSessions);
    }

    // GET: api/support/active
    [HttpGet("active")]
    public async Task<IActionResult> GetMyActiveSessions()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var activeSessions = await _context.ChatSessions
            .Where(s => s.Status == "active" && s.AssignedAgentId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new
            {
                s.Id,
                s.CustomerId,
                CustomerName = _context.AppUsers
                    .Where(u => u.Id == s.CustomerId)
                    .Select(u => u.FirstName + " " + u.LastName)
                    .FirstOrDefault(),
                LastMessage = _context.ChatMessages
                    .Where(m => m.SessionId == s.Id)
                    .OrderByDescending(m => m.CreatedAt)
                    .Select(m => m.Text)
                    .FirstOrDefault(),
                s.CreatedAt
            })
            .ToListAsync();

        return Ok(activeSessions);
    }

    // POST: api/support/accept/{sessionId}
    [HttpPost("accept/{sessionId}")]
    public async Task<IActionResult> AcceptRequest(Guid sessionId)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        var session = await _context.ChatSessions.FindAsync(sessionId);
        if (session == null) return NotFound();

        if (session.Status != "pending")
            return BadRequest("Cette session n'est plus en attente.");

        session.Status = "active";
        session.AssignedAgentId = userId;
        session.UpdatedAt = DateTime.UtcNow;

        // Log system message
        var agent = await _context.AppUsers.FindAsync(userId);
        var sysMsg = new ChatMessage
        {
            SessionId = session.Id,
            SenderType = "bot",
            Text = $"{agent?.FirstName} a rejoint la conversation.",
            CreatedAt = DateTime.UtcNow
        };
        _context.ChatMessages.Add(sysMsg);

        await _context.SaveChangesAsync();

        return Ok(new { message = "Session acceptée", sessionId });
    }

    // POST: api/support/close/{sessionId}
    [HttpPost("close/{sessionId}")]
    public async Task<IActionResult> CloseSession(Guid sessionId)
    {
        var session = await _context.ChatSessions.FindAsync(sessionId);
        if (session == null) return NotFound();

        session.Status = "closed";
        session.IsClosed = true;
        session.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new { message = "Session terminée" });
    }

    // GET: api/support/session/{sessionId}/messages
    [HttpGet("session/{sessionId}/messages")]
    public async Task<IActionResult> GetSessionMessages(Guid sessionId)
    {
        var messages = await _context.ChatMessages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new
            {
                m.Id,
                m.Text,
                m.SenderType,
                m.CreatedAt,
                SenderName = m.SenderType == "client" 
                    ? "Client" 
                    : (m.SenderType == "bot" ? "Système" : "Expert")
            })
            .ToListAsync();

        return Ok(messages);
    }

    // POST: api/support/session/{sessionId}/message
    [HttpPost("session/{sessionId}/message")]
    public async Task<IActionResult> SendMessage(Guid sessionId, [FromBody] SendMessageRequest req)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdStr, out var userId)) return Unauthorized();

        var session = await _context.ChatSessions.FindAsync(sessionId);
        if (session == null) return NotFound();

        var msg = new ChatMessage
        {
            SessionId = sessionId,
            SenderType = "agent",
            SenderId = userId,
            Text = req.Message,
            CreatedAt = DateTime.UtcNow
        };

        _context.ChatMessages.Add(msg);
        session.UpdatedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync();

        return Ok(new { message = "Message envoyé" });
    }

    public record SendMessageRequest(string Message);
}
