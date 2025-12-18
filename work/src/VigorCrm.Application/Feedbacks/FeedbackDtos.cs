namespace VigorCrm.Application.Feedbacks;

public record CreateFeedbackRequest(int Rating, string? Comment, Guid? OrderId);
public record FeedbackDto(Guid Id, int Rating, string? Comment, string Sentiment, DateTime CreatedAt);
