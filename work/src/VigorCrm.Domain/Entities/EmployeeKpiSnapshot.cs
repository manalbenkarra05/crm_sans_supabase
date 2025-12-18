namespace VigorCrm.Domain.Entities;

public class EmployeeKpiSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }     // AppUser avec role user|admin (staff)
    public int Year { get; set; }
    public int Month { get; set; }           // 1..12

    public int OrdersHandled { get; set; }
    public int TicketsResolved { get; set; }
    public int CustomersManaged { get; set; }
    public double AvgFirstResponseMinutes { get; set; }

    public double Score { get; set; }        // pondération globale
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;

    public AppUser Employee { get; set; } = null!;
}
