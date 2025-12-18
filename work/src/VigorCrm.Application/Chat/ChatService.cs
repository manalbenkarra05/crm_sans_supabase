using Microsoft.EntityFrameworkCore;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Chat;

public interface IChatService
{
    Task<ChatSessionDto> StartAsync(Guid customerId, string channel);
    Task<ChatTurnDto> SendAsync(Guid customerId, Guid sessionId, string text);
    Task CloseAsync(Guid customerId, Guid sessionId);
    Task<ChatMessageDto[]> HistoryAsync(Guid customerId, Guid sessionId);
}

public class ChatService : IChatService
{
    private readonly CrmDbContext _db;
    public ChatService(CrmDbContext db) { _db = db; }

    public async Task<ChatSessionDto> StartAsync(Guid customerId, string channel)
    {
        var s = new ChatSession { CustomerId = customerId };
        _db.ChatSessions.Add(s);
        await _db.SaveChangesAsync();
        return new ChatSessionDto(s.Id, channel ?? "web", s.IsClosed, s.CreatedAt);
    }

    public async Task<ChatTurnDto> SendAsync(Guid customerId, Guid sessionId, string text)
    {
        var s = await _db.ChatSessions.FirstOrDefaultAsync(x => x.Id == sessionId && x.CustomerId == customerId)
            ?? throw new UnauthorizedAccessException("Session introuvable.");
        if (s.IsClosed) throw new InvalidOperationException("Session fermée.");

        // Enregistre message client
        var userMsg = new ChatMessage { SessionId = sessionId, SenderType = "customer", SenderId = customerId, Text = text };
        _db.ChatMessages.Add(userMsg);
        await _db.SaveChangesAsync();

        // Réponse bot (FAQ minimale / règles simples)
        var botText = GenerateBotReply(text);
        var botMsg = new ChatMessage { SessionId = sessionId, SenderType = "bot", Text = botText };
        _db.ChatMessages.Add(botMsg);
        await _db.SaveChangesAsync();

        return new ChatTurnDto(
            new ChatMessageDto(userMsg.Id, userMsg.SenderType, userMsg.SenderId?.ToString(), userMsg.Text, userMsg.CreatedAt),
            new ChatMessageDto(botMsg.Id, botMsg.SenderType, null, botMsg.Text, botMsg.CreatedAt)
        );
    }

    public async Task CloseAsync(Guid customerId, Guid sessionId)
    {
        var s = await _db.ChatSessions.FirstOrDefaultAsync(x => x.Id == sessionId && x.CustomerId == customerId)
            ?? throw new UnauthorizedAccessException("Session introuvable.");
        if (!s.IsClosed)
        {
            s.IsClosed = true;
            s.ClosedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<ChatMessageDto[]> HistoryAsync(Guid customerId, Guid sessionId)
    {
        var ok = await _db.ChatSessions.AnyAsync(x => x.Id == sessionId && x.CustomerId == customerId);
        if (!ok) throw new UnauthorizedAccessException("Session introuvable.");

        var msgs = await _db.ChatMessages.AsNoTracking()
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();

        return msgs.Select(m => new ChatMessageDto(m.Id, m.SenderType, m.SenderId?.ToString(), m.Text, m.CreatedAt)).ToArray();
    }

    // Stub très simple (à remplacer par LLM si besoin)
    private static string GenerateBotReply(string input)
    {
        var txt = input.ToLowerInvariant();
        if (txt.Contains("prix") || txt.Contains("tarif")) return "Nos tarifs dépendent du produit choisi. Consultez le catalogue ou précisez le SKU.";
        if (txt.Contains("commande") || txt.Contains("livraison")) return "Pour suivre une commande, allez sur 'Mes commandes'. Délai standard: 3-5 jours ouvrés.";
        if (txt.Contains("rembourse")) return "Pour un remboursement, ouvrez un ticket dans l'espace assistance en mentionnant votre numéro de commande.";
        return "Merci pour votre question ! Un agent vous répondra si nécessaire. Souhaitez-vous ouvrir un ticket ?";
    }
}
