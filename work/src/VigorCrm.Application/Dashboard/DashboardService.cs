using Microsoft.EntityFrameworkCore;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Dashboard;

public interface IDashboardService
{
    Task<DashboardStatsDto> GetStatsAsync(Guid? userId = null, bool isAdmin = false);
    Task<RecentActivityDto[]> GetRecentActivitiesAsync(Guid? userId = null, int limit = 10, bool isAdmin = false);
}

public class DashboardService : IDashboardService
{
    private readonly CrmDbContext _db;

    public DashboardService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardStatsDto> GetStatsAsync(Guid? userId = null, bool isAdmin = false)
    {
        var now = DateTime.UtcNow;
        var lastMonth = now.AddMonths(-1);
        var thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        // Contacts
        int totalContacts;
        double contactsChange;
        
        if (!isAdmin && userId.HasValue)
        {
            // Pour un utilisateur non-admin, on compte uniquement ses contacts
            totalContacts = await _db.Contacts.CountAsync(c => c.OwnerId == userId.Value);
            var contactsLastMonth = await _db.Contacts
                .CountAsync(c => c.OwnerId == userId.Value && c.CreatedAt < thisMonthStart);
            var contactsThisMonth = totalContacts - contactsLastMonth;
            contactsChange = contactsLastMonth > 0 
                ? Math.Round((double)(contactsThisMonth - contactsLastMonth) / contactsLastMonth * 100, 1)
                : 0;
        }
        else
        {
            // Admin ou pas d'utilisateur spécifique : tous les contacts
            totalContacts = await _db.Contacts.CountAsync();
            var contactsLastMonth = await _db.Contacts
                .CountAsync(c => c.CreatedAt < thisMonthStart);
            var contactsThisMonth = totalContacts - contactsLastMonth;
            contactsChange = contactsLastMonth > 0 
                ? Math.Round((double)(contactsThisMonth - contactsLastMonth) / contactsLastMonth * 100, 1)
                : 0;
        }

        // Interactions
        int totalInteractions;
        double interactionsChange;
        
        if (!isAdmin && userId.HasValue)
        {
            // Récupérer les groupes où l'utilisateur est membre
            var userGroupIds = await _db.GroupMembers
                .Where(gm => gm.UserId == userId.Value)
                .Select(gm => gm.GroupId)
                .ToListAsync();

            // Pour un utilisateur non-admin : interactions créées OU où il est membre du groupe
            totalInteractions = await _db.Interactions
                .CountAsync(i => 
                    i.CreatedBy == userId.Value || 
                    (i.GroupId.HasValue && userGroupIds.Contains(i.GroupId.Value))
                );
            var interactionsLastMonth = await _db.Interactions
                .CountAsync(i => 
                    i.CreatedAt < thisMonthStart &&
                    (i.CreatedBy == userId.Value || 
                     (i.GroupId.HasValue && userGroupIds.Contains(i.GroupId.Value)))
                );
            var interactionsThisMonth = totalInteractions - interactionsLastMonth;
            interactionsChange = interactionsLastMonth > 0
                ? Math.Round((double)(interactionsThisMonth - interactionsLastMonth) / interactionsLastMonth * 100, 1)
                : 0;
        }
        else
        {
            // Admin ou pas d'utilisateur spécifique : toutes les interactions
            totalInteractions = await _db.Interactions.CountAsync();
            var interactionsLastMonth = await _db.Interactions
                .CountAsync(i => i.CreatedAt < thisMonthStart);
            var interactionsThisMonth = totalInteractions - interactionsLastMonth;
            interactionsChange = interactionsLastMonth > 0
                ? Math.Round((double)(interactionsThisMonth - interactionsLastMonth) / interactionsLastMonth * 100, 1)
                : 0;
        }

        // Deals/Opportunities - Optionnel (table peut ne pas exister)
        int totalDeals = 0;
        double dealsChange = 0;
        double conversionRate = 0;
        
        try
        {
            if (!isAdmin && userId.HasValue)
            {
                // Pour un utilisateur non-admin : uniquement ses deals
                totalDeals = await _db.Deals.CountAsync(d => d.OwnerId == userId.Value);
                var dealsLastMonth = await _db.Deals
                    .CountAsync(d => d.OwnerId == userId.Value && d.CreatedAt < thisMonthStart);
                var dealsThisMonth = totalDeals - dealsLastMonth;
                dealsChange = dealsLastMonth > 0
                    ? Math.Round((double)(dealsThisMonth - dealsLastMonth) / dealsLastMonth * 100, 1)
                    : 0;

                // Conversion rate (won deals / total deals)
                var wonDealsUser = await _db.Deals
                    .CountAsync(d => d.OwnerId == userId.Value && d.Stage == "won");
                conversionRate = totalDeals > 0 
                    ? Math.Round((double)wonDealsUser / totalDeals * 100, 1)
                    : 0;
            }
            else
            {
                // Admin ou pas d'utilisateur spécifique : tous les deals
                totalDeals = await _db.Deals.CountAsync();
                var dealsLastMonth = await _db.Deals
                    .CountAsync(d => d.CreatedAt < thisMonthStart);
                var dealsThisMonth = totalDeals - dealsLastMonth;
                dealsChange = dealsLastMonth > 0
                    ? Math.Round((double)(dealsThisMonth - dealsLastMonth) / dealsLastMonth * 100, 1)
                    : 0;

                var wonDeals = await _db.Deals.CountAsync(d => d.Stage == "won");
                conversionRate = totalDeals > 0 
                    ? Math.Round((double)wonDeals / totalDeals * 100, 1)
                    : 0;
            }
        }
        catch
        {
            // Table deal n'existe pas, on garde les valeurs par défaut (0)
        }

        return new DashboardStatsDto(
            totalContacts,
            contactsChange,
            totalInteractions,
            interactionsChange,
            totalDeals,
            dealsChange,
            conversionRate
        );
    }

    public async Task<RecentActivityDto[]> GetRecentActivitiesAsync(Guid? userId = null, int limit = 10, bool isAdmin = false)
    {
        // Utiliser les interactions récentes comme activités
        var interactionsQuery = _db.Interactions
            .Include(i => i.Creator)
            .OrderByDescending(i => i.CreatedAt)
            .AsQueryable();

        if (!isAdmin && userId.HasValue)
        {
            // Récupérer les groupes où l'utilisateur est membre
            var userGroupIds = await _db.GroupMembers
                .Where(gm => gm.UserId == userId.Value)
                .Select(gm => gm.GroupId)
                .ToListAsync();

            // Pour un utilisateur non-admin : interactions créées OU où il est membre du groupe
            interactionsQuery = interactionsQuery.Where(i => 
                i.CreatedBy == userId.Value || 
                (i.GroupId.HasValue && userGroupIds.Contains(i.GroupId.Value))
            );
        }

        var interactions = await interactionsQuery
            .Take(limit)
            .Select(i => new
            {
                i.Id,
                i.Content,
                CreatorName = i.Creator != null ? (i.Creator.FirstName ?? "") + " " + (i.Creator.LastName ?? "") : "Unknown",
                i.CreatedAt
            })
            .ToArrayAsync();

        var interactionDtos = interactions.Select(i => new RecentActivityDto(
            i.Id,
            "created",
            "interaction",
            i.Id.ToString(),
            i.CreatorName,
            i.CreatedAt,
            i.Content != null && i.Content.Length > 50 ? i.Content.Substring(0, 50) + "..." : i.Content,
            "Interaction créée"
        )).ToArray();

        // Si on a moins que le limit demandé, essayer d'ajouter des deals récents (optionnel)
        if (interactionDtos.Length < limit)
        {
            try
            {
                var dealsQuery = _db.Deals
                    .Include(d => d.Owner)
                    .OrderByDescending(d => d.CreatedAt)
                    .AsQueryable();

                if (!isAdmin && userId.HasValue)
                {
                    dealsQuery = dealsQuery.Where(d => d.OwnerId == userId.Value);
                }

                var deals = await dealsQuery
                    .Take(limit - interactionDtos.Length)
                    .Select(d => new
                    {
                        d.Id,
                        d.Title,
                        d.Amount,
                        d.Currency,
                        d.Stage,
                        OwnerName = d.Owner.FirstName + " " + d.Owner.LastName,
                        d.CreatedAt
                    })
                    .ToArrayAsync();

                var dealDtos = deals.Select(d => new RecentActivityDto(
                    d.Id,
                    d.Stage == "won" ? "won" : "created",
                    "deal",
                    d.Id.ToString(),
                    d.OwnerName,
                    d.CreatedAt,
                    d.Title,
                    d.Amount.HasValue ? $"Montant: {d.Amount} {d.Currency}" : "Opportunité créée"
                )).ToArray();

                return interactionDtos.Concat(dealDtos)
                    .OrderByDescending(a => a.OccurredAt)
                    .Take(limit)
                    .ToArray();
            }
            catch
            {
                // Table deal n'existe pas, on retourne juste les interactions
            }
        }

        return interactionDtos;
    }
}

