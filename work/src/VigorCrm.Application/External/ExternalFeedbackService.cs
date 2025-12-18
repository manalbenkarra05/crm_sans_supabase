using Microsoft.EntityFrameworkCore;
using FluentValidation;
using VigorCrm.Infrastructure.Persistence;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Application.External;

public interface IExternalFeedbackService
{
    Task<FeedbackResponse> CreateAsync(FeedbackCreateRequest req, CancellationToken ct = default);
}

public class ExternalFeedbackService : IExternalFeedbackService
{
    private readonly CrmDbContext _db;
    private readonly IValidator<FeedbackCreateRequest> _validator;

    public ExternalFeedbackService(CrmDbContext db, IValidator<FeedbackCreateRequest> validator)
    {
        _db = db;
        _validator = validator;
    }

    public async Task<FeedbackResponse> CreateAsync(FeedbackCreateRequest req, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(req, ct);

        var exists = await _db.AppUsers.AnyAsync(u => u.Id == req.CustomerId && u.IsActive, ct);
        if (!exists) throw new InvalidOperationException("Client inexistant ou inactif.");

        // règle très simple de "sentiment"
        var sentiment = InferSentiment(req.Rating, req.Comment);

        var fb = new CustomerFeedback
        {
            Id = Guid.NewGuid(),
            CustomerId = req.CustomerId,
            OrderId = req.OrderId,
            Rating = req.Rating,
            Comment = req.Comment,
            Sentiment = sentiment,
            CreatedAt = DateTime.UtcNow
        };
        _db.CustomerFeedbacks.Add(fb);

        // Création d’un ticket d’amélioration si note basse ou sentiment négatif
        Ticket? ticket = null;
        if (req.Rating <= 2 || sentiment == "negative")
        {
            ticket = new Ticket
            {
                Id = Guid.NewGuid(),
                Title = "Amélioration service - retour négatif",
                Description = $"Client: {req.CustomerId}\nOrder: {req.OrderId}\nNote: {req.Rating}\nComment: {req.Comment}",
                Status = "open",
                OpenedBy = req.CustomerId,
                CreatedAt = DateTime.UtcNow
            };
            _db.Tickets.Add(ticket);
        }

        await _db.SaveChangesAsync(ct);

        return new FeedbackResponse(fb.Id, fb.Sentiment, ticket?.Id);
    }

    private static string InferSentiment(int rating, string? comment)
    {
        if (rating >= 4) return "positive";
        if (rating <= 2) return "negative";
        // neutre sinon (mini heuristique)
        var c = (comment ?? string.Empty).ToLowerInvariant();
        if (c.Contains("mauvais") || c.Contains("problème") || c.Contains("lent")) return "negative";
        if (c.Contains("excellent") || c.Contains("merci") || c.Contains("rapide")) return "positive";
        return "neutral";
    }
}

// ---------------- DTOs & Validator ----------------

public record FeedbackCreateRequest(Guid CustomerId, Guid? OrderId, int Rating, string? Comment);

public class FeedbackCreateRequestValidator : AbstractValidator<FeedbackCreateRequest>
{
    public FeedbackCreateRequestValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Comment).MaximumLength(2000).When(x => !string.IsNullOrWhiteSpace(x.Comment));
    }
}

public record FeedbackResponse(Guid FeedbackId, string Sentiment, Guid? TicketId);
