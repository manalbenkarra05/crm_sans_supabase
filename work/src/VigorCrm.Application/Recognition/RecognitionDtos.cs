namespace VigorCrm.Application.Recognition;

public record PerformerDto(
    Guid UserId,
    string Email,
    string? FirstName,
    string? LastName,
    int WonDeals,
    decimal TotalValue,
    double Score,
    int Rank
);

public record RecognitionStatsDto(
    string Quarter,
    int Year,
    int QuarterNumber,
    PerformerDto[] Performers
);

public record SendCongratulationRequest(
    Guid UserId,
    string BadgeType,
    string? Reason
);

