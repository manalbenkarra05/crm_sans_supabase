namespace VigorCrm.Application.Dashboard;

public record DashboardStatsDto(
    int TotalContacts,
    double ContactsChange,
    int TotalInteractions,
    double InteractionsChange,
    int TotalDeals,
    double DealsChange,
    double ConversionRate
);

public record RecentActivityDto(
    Guid Id,
    string Action,
    string Entity,
    string EntityId,
    string UserName,
    DateTime OccurredAt,
    string? Title = null,
    string? Description = null
);

