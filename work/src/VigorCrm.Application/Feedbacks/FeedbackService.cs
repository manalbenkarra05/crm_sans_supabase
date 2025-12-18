using Microsoft.EntityFrameworkCore;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Feedbacks;

public interface IFeedbackService
{
    Task<FeedbackDto> CreateAsync(Guid customerId, CreateFeedbackRequest req);
}

public class FeedbackService : IFeedbackService
{
    private readonly CrmDbContext _db;
    public FeedbackService(CrmDbContext db) { _db = db; }

    public async Task<FeedbackDto> CreateAsync(Guid customerId, CreateFeedbackRequest req)
    {
        if (req.OrderId.HasValue)
        {
            var exists = await _db.Orders.AnyAsync(o => o.Id == req.OrderId && o.CustomerId == customerId);
            if (!exists) throw new UnauthorizedAccessException("Commande non autorisée.");
        }

        var sentiment = InferSentiment(req.Rating, req.Comment);

        var fb = new CustomerFeedback
        {
            CustomerId = customerId,
            OrderId = req.OrderId,
            Rating = req.Rating,
            Comment = req.Comment,
            Sentiment = sentiment
        };
        _db.CustomerFeedbacks.Add(fb);
        await _db.SaveChangesAsync();

        // Auto-creation d’un ticket si avis négatif
        if (req.Rating <= 2)
        {
            var title = req.OrderId is null
                ? $"Avis négatif de client {customerId}"
                : $"Avis négatif sur commande {req.OrderId}";
            _db.Tickets.Add(new Ticket
            {
                Title = title,
                Description = req.Comment,
                Status = "open",
                OpenedBy = customerId
            });

            // ActivityLog
            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = customerId,
                Action = "feedback_negative",
                Entity = "CustomerFeedback",
                EntityId = fb.Id.ToString(),
                OccurredAt = DateTime.UtcNow,
                MetadataJson = req.Comment
            });

            await _db.SaveChangesAsync();
        }

        return new FeedbackDto(fb.Id, fb.Rating, fb.Comment, fb.Sentiment, fb.CreatedAt);
    }

    private static string InferSentiment(int rating, string? comment)
    {
        if (rating <= 2) return "negative";
        if (rating >= 4) return "positive";
        return "neutral";
    }
}
