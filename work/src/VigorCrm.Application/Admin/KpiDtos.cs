namespace VigorCrm.Application.Admin;

public record KpiComputeRequest(int Year, int Month);
public record KpiEntryDto(Guid EmployeeId, string Email, int OrdersHandled, int TicketsResolved, int CustomersManaged, double AvgFirstResponseMinutes, double Score);
public record KpiRankingDto(int Year, int Month, KpiEntryDto[] Ranking);
