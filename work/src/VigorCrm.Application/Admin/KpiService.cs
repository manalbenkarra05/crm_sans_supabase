using Microsoft.EntityFrameworkCore;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Admin;

public interface IAdminKpiService
{
    Task<KpiRankingDto> ComputeAndStoreAsync(int year, int month);
    Task<KpiRankingDto> GetAsync(int year, int month);
}

public class AdminKpiService : IAdminKpiService
{
    private readonly CrmDbContext _db;
    public AdminKpiService(CrmDbContext db) { _db = db; }

    public async Task<KpiRankingDto> ComputeAndStoreAsync(int year, int month)
    {
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);

        // Hypothèses : 
        // - OrdersHandled : commandes dont le statut a changé par un staff (admin|user)
        // - TicketsResolved : tickets passés à "resolved" par l’agent
        // - CustomersManaged : nb de clients uniques (customerId) liés à des deals ou tickets traités par l’agent
        // - AvgFirstResponseMinutes : temps moyen (minutes) entre premier message client et première réponse staff dans ChatMessages

        // OrdersHandled (approx via updates d'orders par staff = user/admin)
        var staff = await _db.AppUsers
            .Where(u => u.IsActive && _db.UserRoles.Any(ur => ur.UserId == u.Id && ( _db.AppRoles.Any(r => r.Id == ur.RoleId && (r.Name=="user" || r.Name=="admin")))))
            .Select(u => new { u.Id, u.Email })
            .ToListAsync();

        var ordersHandled = await _db.ActivityLogs
            .Where(a => a.Entity == "Order" && a.Action == "status_update" && a.OccurredAt >= start && a.OccurredAt < end)
            .GroupBy(a => a.UserId)
            .Select(g => new { StaffId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.StaffId, x => x.Count);

        var ticketsResolved = await _db.ActivityLogs
            .Where(a => a.Entity == "Ticket" && a.Action == "resolve" && a.OccurredAt >= start && a.OccurredAt < end)
            .GroupBy(a => a.UserId)
            .Select(g => new { StaffId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.StaffId, x => x.Count);

        var customersManaged = await _db.Deals
            .Where(d => d.OwnerId != Guid.Empty && d.UpdatedAt >= start && d.UpdatedAt < end && d.CustomerId != null)
            .GroupBy(d => new { d.OwnerId })
            .Select(g => new { StaffId = g.Key.OwnerId, Clients = g.Select(x => x.CustomerId!.Value).Distinct().Count() })
            .ToDictionaryAsync(x => x.StaffId, x => x.Clients);

        // First response time (chat)
        var firstResp = await _db.ChatMessages
            .Where(m => m.CreatedAt >= start && m.CreatedAt < end)
            .GroupBy(m => m.SessionId)
            .Select(g => g.OrderBy(x => x.CreatedAt).ToList())
            .ToListAsync();

        var avgByStaff = new Dictionary<Guid, double>();
        foreach (var msgs in firstResp)
        {
            var firstCustomer = msgs.FirstOrDefault(x => x.SenderType == "customer");
            var firstAgent = msgs.FirstOrDefault(x => x.SenderType != "customer" && x.SenderId != null);
            if (firstCustomer != null && firstAgent != null && firstAgent.CreatedAt > firstCustomer.CreatedAt)
            {
                var span = firstAgent.CreatedAt - firstCustomer.CreatedAt;
                var agentId = firstAgent.SenderId!.Value;
                if (!avgByStaff.ContainsKey(agentId)) avgByStaff[agentId] = 0;
                // On garde une moyenne simple en sommant, on divisera après
                avgByStaff[agentId] += span.TotalMinutes;
            }
        }
        // normalisation par nombre de conversations traitées par agent (approx via nombre d’occurrences)
        var convCount = await _db.ChatMessages
            .Where(m => m.CreatedAt >= start && m.CreatedAt < end && m.SenderType != "customer" && m.SenderId != null)
            .GroupBy(m => m.SenderId!.Value)
            .Select(g => new { StaffId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.StaffId, x => x.Count);

        foreach (var k in avgByStaff.Keys.ToList())
        {
            if (convCount.TryGetValue(k, out var c) && c > 0) avgByStaff[k] = avgByStaff[k] / c;
            else avgByStaff[k] = 0;
        }

        // Score = 0.4*Orders + 0.3*Tickets + 0.2*Clients + 0.1*(inverse temps réponse)
        // Pour l’inverse: scoreTR = 100 / (1 + avgMinutes)
        var entries = new List<(Guid Id, string Email, int Ord, int Tic, int Cli, double Resp, double Score)>();
        foreach (var s in staff)
        {
            ordersHandled.TryGetValue(s.Id, out var o);
            ticketsResolved.TryGetValue(s.Id, out var t);
            customersManaged.TryGetValue(s.Id, out var c);
            avgByStaff.TryGetValue(s.Id, out var r);

            var respScore = 100.0 / (1.0 + Math.Max(0, r));
            var score = 0.4 * o + 0.3 * t + 0.2 * c + 0.1 * respScore;

            entries.Add((s.Id, s.Email, o, t, c, r, score));
        }

        // Persist snapshots
        var olds = await _db.EmployeeKpiSnapshots.Where(x => x.Year == year && x.Month == month).ToListAsync();
        _db.EmployeeKpiSnapshots.RemoveRange(olds);
        foreach (var e in entries)
        {
            _db.EmployeeKpiSnapshots.Add(new Domain.Entities.EmployeeKpiSnapshot
            {
                EmployeeId = e.Id, Year = year, Month = month,
                OrdersHandled = e.Ord, TicketsResolved = e.Tic, CustomersManaged = e.Cli,
                AvgFirstResponseMinutes = e.Resp, Score = e.Score
            });
        }
        await _db.SaveChangesAsync();

        var ranking = entries.OrderByDescending(e => e.Score)
            .Select(e => new KpiEntryDto(e.Id, e.Email, e.Ord, e.Tic, e.Cli, e.Resp, e.Score))
            .ToArray();

        return new KpiRankingDto(year, month, ranking);
    }

    public async Task<KpiRankingDto> GetAsync(int year, int month)
    {
        var snaps = await _db.EmployeeKpiSnapshots
            .Where(x => x.Year == year && x.Month == month)
            .Join(_db.AppUsers, s => s.EmployeeId, u => u.Id, (s,u) => new { s, u.Email })
            .OrderByDescending(x => x.s.Score)
            .Select(x => new KpiEntryDto(x.s.EmployeeId, x.Email, x.s.OrdersHandled, x.s.TicketsResolved, x.s.CustomersManaged, x.s.AvgFirstResponseMinutes, x.s.Score))
            .ToArrayAsync();

        return new KpiRankingDto(year, month, snaps);
    }
}
