using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VigorCrm.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("api/chatbot")]
public class ChatbotController : ControllerBase
{
    private readonly CrmDbContext _context;

    public ChatbotController(CrmDbContext context)
    {
        _context = context;
    }

    public record ChatRequest(string Message);

    [HttpPost("ask")]
    [AllowAnonymous]
    public async Task<IActionResult> Ask([FromBody] ChatRequest req)
    {
        var message = req.Message ?? string.Empty;
        var txt = message.ToLowerInvariant();

        // 0. Identify User
        var currentUserIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Guid? currentUserId = null;
        if (!string.IsNullOrEmpty(currentUserIdStr) && Guid.TryParse(currentUserIdStr, out var uid))
        {
            currentUserId = uid;
        }

        ChatSession? session = null;

        if (currentUserId.HasValue)
        {
            // Check for ANY open session (active, pending, or bot)
            session = await _context.ChatSessions
               .OrderByDescending(s => s.CreatedAt)
               .FirstOrDefaultAsync(c => c.CustomerId == currentUserId.Value && !c.IsClosed);

            if (session != null)
            {
                // If already in support mode (active/pending), bypass bot logic
                if (session.Status == "active" || session.Status == "pending")
                {
                    return await HandoverToExpert(message, session);
                }
            }
            else
            {
                // Create new 'bot' session if none exists
                session = new ChatSession
                {
                    CustomerId = currentUserId.Value,
                    Status = "bot",
                    IsClosed = false,
                    AssignedAgentId = null,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.ChatSessions.Add(session);
                await _context.SaveChangesAsync();
            }

            // Log User Message (since we are in 'bot' mode or just created it)
            var userMsg = new ChatMessage
            {
                SessionId = session.Id,
                SenderType = "client",
                SenderId = currentUserId.Value,
                Text = message,
                CreatedAt = DateTime.UtcNow
            };
            _context.ChatMessages.Add(userMsg);
            await _context.SaveChangesAsync();
        }

        // 1. Search in Knowledge Base
        var kbEntry = await _context.ChatbotKnowledgeBase
            .Where(k => k.IsActive)
            .ToListAsync();
            
        // Simple client-side filtering (better to use Full Text Search in prod)
        var matches = kbEntry.Where(k => 
            txt.Contains(k.Question.ToLowerInvariant()) || 
            (k.Keywords != null && k.Keywords.Any(kw => txt.Contains(kw.ToLowerInvariant())))
        ).ToList();

        var match = matches
            .OrderByDescending(k => txt.Contains(k.Question.ToLowerInvariant())) // Priority 1: Full phrase match
            .ThenByDescending(k => k.Keywords?.Count(kw => txt.Contains(kw.ToLowerInvariant())) ?? 0) // Priority 2: Keyword count
            .ThenByDescending(k => k.Question.Length) // Priority 3: Specificity
            .FirstOrDefault();

        if (match != null)
        {
            object? data = null;
            string? dataType = null;

            if (!string.IsNullOrEmpty(match.ActionCode) && currentUserId.HasValue)
            {
                var userId = currentUserId.Value;
                if (match.ActionCode == "FETCH_CONTACTS")
                {
                    data = await _context.Contacts
                        .Where(c => c.OwnerId == userId || c.UserId == userId)
                        .OrderByDescending(c => c.UpdatedAt)
                        .Take(5)
                        .Select(c => new { c.Id, c.FirstName, c.LastName, c.Email, c.Company })
                        .ToListAsync();
                    dataType = "contacts";
                }
                else if (match.ActionCode == "FETCH_OPPORTUNITIES")
                {
                    data = await _context.Deals
                        .Where(d => d.OwnerId == userId && (d.Stage != "won" && d.Stage != "lost"))
                        .OrderByDescending(d => d.CreatedAt)
                        .Take(5)
                        .Select(d => new { d.Id, d.Title, d.Amount, d.Stage, d.Currency })
                        .ToListAsync();
                    dataType = "opportunities";
                }
                else if (match.ActionCode == "FETCH_INTERACTIONS")
                {
                    data = await _context.Interactions
                        .Include(i => i.TypeLinks).ThenInclude(tl => tl.InteractionType)
                        .Where(i => i.CreatedBy == userId)
                        .OrderByDescending(i => i.OccurredAt ?? i.CreatedAt)
                        .Take(5)
                        .Select(i => new { 
                            i.Id, 
                            i.Subject, 
                            i.Content, 
                            Date = i.OccurredAt ?? i.CreatedAt,
                            Type = i.TypeLinks.Select(tl => tl.InteractionType.Label).FirstOrDefault() ?? "Autre"
                        })
                        .ToListAsync();
                    dataType = "interactions";
                }
            }

            // Save Bot Response if session exists
            if (session != null)
            {
                var botMsg = new ChatMessage
                {
                    SessionId = session.Id,
                    SenderType = "bot",
                    Text = match.Answer,
                    CreatedAt = DateTime.UtcNow
                };
                _context.ChatMessages.Add(botMsg);
                await _context.SaveChangesAsync();
            }

            return Ok(new { response = match.Answer, data, dataType, sessionId = session?.Id });
        }

        // 2. Fallback to Expert
        // If we are here, it means we are in 'bot' mode (or anonymous) but found no answer.
        // We need to escalate to 'pending'.
        return await HandoverToExpert(message, session, skipLogMessage: true);
    }

    private async Task<IActionResult> HandoverToExpert(string userMessage, ChatSession? existingSession = null, bool skipLogMessage = false)
    {
        // Get current user
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
        {
            return Ok(new { response = "Je ne trouve pas de réponse. Veuillez vous connecter pour parler à un expert." });
        }

        var conversation = existingSession;
        bool isNew = false;

        if (conversation == null)
        {
            // Double check if not passed
            conversation = await _context.ChatSessions
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync(c => c.CustomerId == userId && !c.IsClosed);
        }

        if (conversation == null)
        {
            conversation = new ChatSession
            {
                CustomerId = userId,
                Status = "pending", // New status for "Waiting for help"
                IsClosed = false, 
                AssignedAgentId = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _context.ChatSessions.Add(conversation);
            await _context.SaveChangesAsync();
            isNew = true;
        }
        else
        {
            // If it was 'bot', upgrade to 'pending'
            if (conversation.Status == "bot")
            {
                conversation.Status = "pending";
                conversation.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                isNew = true; // Treat as new request for the user perspective (notification)
            }
        }

        // Log the user message if not already logged
        if (!skipLogMessage)
        {
            var userMsg = new ChatMessage
            {
                SessionId = conversation.Id,
                SenderType = "client",
                SenderId = userId,
                Text = userMessage,
                CreatedAt = DateTime.UtcNow
            };
            _context.ChatMessages.Add(userMsg);
            await _context.SaveChangesAsync();
        }

        if (conversation.Status == "active" && conversation.AssignedAgentId != null)
        {
            // Already connected to an expert
            var expert = await _context.AppUsers.FindAsync(conversation.AssignedAgentId);
            
            return Ok(new { 
                response = "", // No bot response, just ack
                action = "handover",
                sessionId = conversation.Id,
                expert = new {
                    id = expert?.Id,
                    name = expert != null ? $"{expert.FirstName} {expert.LastName}" : "Expert",
                    role = "Expert CRM"
                }
            });
        }

        // Return response indicating we are waiting for an expert
        return Ok(new { 
            response = isNew ? "Je ne trouve pas de réponse dans ma base. J'ai notifié les experts, veuillez patienter un instant..." : "",
            action = "waiting_for_expert",
            sessionId = conversation.Id
        });
    }

    [HttpGet("session/{sessionId}/messages")]
    public async Task<IActionResult> GetSessionMessages(Guid sessionId)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
        {
            return Unauthorized();
        }

        // Verify ownership
        var session = await _context.ChatSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.CustomerId == userId);
        if (session == null) return NotFound("Session introuvable ou accès refusé.");

        var messages = await _context.ChatMessages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new
            {
                m.Id,
                m.Text,
                m.SenderType,
                m.CreatedAt
            })
            .ToListAsync();

        return Ok(messages);
    }

    [HttpPost("session/{sessionId}/close")]
    public async Task<IActionResult> CloseSession(Guid sessionId)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
        {
            return Unauthorized();
        }

        var session = await _context.ChatSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.CustomerId == userId);
        if (session == null) return NotFound();

        session.Status = "closed";
        session.IsClosed = true;
        session.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new { message = "Session fermée par le client" });
    }

    [HttpGet("active-session")]
    public async Task<IActionResult> GetActiveSession()
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
        {
            return Unauthorized(); // Or Ok(null) if we want to allow anonymous checks that return nothing
        }

        var session = await _context.ChatSessions
            .Include(s => s.Messages)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(s => s.CustomerId == userId && (s.Status == "active" || s.Status == "pending" || s.Status == "bot") && !s.IsClosed);

        if (session == null)
        {
            return Ok(null);
        }

        object? expertInfo = null;
        if (session.AssignedAgentId != null)
        {
            var expert = await _context.AppUsers.FindAsync(session.AssignedAgentId);
            if (expert != null)
            {
                expertInfo = new {
                    id = expert.Id,
                    name = $"{expert.FirstName} {expert.LastName}",
                    role = "Expert CRM"
                };
            }
        }

        return Ok(new {
            sessionId = session.Id,
            status = session.Status,
            expert = expertInfo,
            messages = session.Messages.OrderBy(m => m.CreatedAt).Select(m => new {
                Id = m.Id,
                Text = m.Text,
                SenderType = m.SenderType,
                CreatedAt = m.CreatedAt
            })
        });
    }
}
