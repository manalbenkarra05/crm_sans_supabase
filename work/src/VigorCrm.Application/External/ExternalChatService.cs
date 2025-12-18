using Microsoft.EntityFrameworkCore;
using FluentValidation;
using VigorCrm.Infrastructure.Persistence;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Application.External;

public interface IBotService
{
    Task<BotReply> GetReplyAsync(string text, CancellationToken ct = default);
}

public record BotReply(string Answer, bool NeedsHuman);

public class SimpleBotService : IBotService
{
    // Bot ultra-simple : clé-words. Si doute -> handoff.
    public Task<BotReply> GetReplyAsync(string text, CancellationToken ct = default)
    {
        text = (text ?? string.Empty).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(text))
            return Task.FromResult(new BotReply("Pouvez-vous préciser votre question ?", true));

        if (text.Contains("prix") || text.Contains("tarif"))
            return Task.FromResult(new BotReply("Nos tarifs sont visibles dans la section Produits du portail.", false));

        if (text.Contains("commande"))
            return Task.FromResult(new BotReply("Pour passer commande, choisissez vos produits puis validez le panier.", false));

        // Inconnu => besoin humain
        return Task.FromResult(new BotReply("Je ne suis pas sûr. Je transfère votre demande à un agent.", true));
    }
}

public interface IExternalChatService
{
    Task<ChatSessionResponse> StartSessionAsync(Guid customerId, string channel, CancellationToken ct = default);
    Task<ChatMessageResponse> PostMessageAsync(ChatPostMessageRequest req, CancellationToken ct = default);
    Task<List<ChatMessageResponse>> GetMessagesAsync(Guid sessionId, Guid customerId, CancellationToken ct = default);
}

public class ExternalChatService : IExternalChatService
{
    private readonly CrmDbContext _db;
    private readonly IBotService _bot;

    public ExternalChatService(CrmDbContext db, IBotService bot)
    {
        _db = db;
        _bot = bot;
    }

    public async Task<ChatSessionResponse> StartSessionAsync(Guid customerId, string channel, CancellationToken ct = default)
    {
        var exists = await _db.AppUsers.AnyAsync(u => u.Id == customerId && u.IsActive, ct);
        if (!exists) throw new InvalidOperationException("Client inexistant ou inactif.");

        var session = new ChatSession
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            IsClosed = false,
            CreatedAt = DateTime.UtcNow
        };
        _db.ChatSessions.Add(session);
        await _db.SaveChangesAsync(ct);

        return new ChatSessionResponse(session.Id, session.CustomerId, channel ?? "web", session.IsClosed, session.CreatedAt, session.ClosedAt);
    }

    public async Task<ChatMessageResponse> PostMessageAsync(ChatPostMessageRequest req, CancellationToken ct = default)
    {
        // vérifier session & ownership
        var session = await _db.ChatSessions.FirstOrDefaultAsync(s => s.Id == req.SessionId, ct);
        if (session is null || session.IsClosed) throw new InvalidOperationException("Session introuvable/fermée.");
        if (session.CustomerId != req.CustomerId) throw new InvalidOperationException("Session non liée à ce client.");

        // enregistrer message client
        var msg = new ChatMessage
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            SenderType = "client",
            SenderId = req.CustomerId,
            Text = req.Text,
            CreatedAt = DateTime.UtcNow
        };
        _db.ChatMessages.Add(msg);
        await _db.SaveChangesAsync(ct);

        // réponse bot
        var bot = await _bot.GetReplyAsync(req.Text, ct);

        var botMsg = new ChatMessage
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            SenderType = "bot",
            SenderId = null,
            Text = bot.Answer,
            CreatedAt = DateTime.UtcNow
        };
        _db.ChatMessages.Add(botMsg);

        // handoff => créer un ticket si besoin
        Ticket? ticket = null;
        if (bot.NeedsHuman)
        {
            ticket = new Ticket
            {
                Id = Guid.NewGuid(),
                Title = $"Handoff chatbot - session {session.Id}",
                Description = $"Client: {session.CustomerId}\nDernier message: {req.Text}",
                Status = "open",
                OpenedBy = session.CustomerId,
                CreatedAt = DateTime.UtcNow
            };
            _db.Tickets.Add(ticket);
        }

        await _db.SaveChangesAsync(ct);

        return new ChatMessageResponse(
            CustomerMessageId: msg.Id,
            BotMessageId: botMsg.Id,
            BotText: botMsg.Text,
            TicketId: ticket?.Id
        );
    }

    public async Task<List<ChatMessageResponse>> GetMessagesAsync(Guid sessionId, Guid customerId, CancellationToken ct = default)
    {
        var session = await _db.ChatSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is null || session.CustomerId != customerId) throw new InvalidOperationException("Session invalide.");

        var list = await _db.ChatMessages.AsNoTracking()
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

        // Retourne une liste simplifiée (id bot peut être null)
        return list.Select(m => new ChatMessageResponse(
            CustomerMessageId: m.SenderType == "client" ? m.Id : null,
            BotMessageId:     m.SenderType == "bot"    ? m.Id : null,
            BotText:          m.SenderType == "bot"    ? m.Text : null,
            TicketId:         null
        )).ToList();
    }
}

// ---------------- DTOs ----------------

public record ChatSessionResponse(
    Guid Id, Guid CustomerId, string Channel, bool IsClosed, DateTime? CreatedAt, DateTime? ClosedAt);

public record ChatPostMessageRequest(Guid SessionId, Guid CustomerId, string Text);

public record ChatMessageResponse(Guid? CustomerMessageId, Guid? BotMessageId, string? BotText, Guid? TicketId);
