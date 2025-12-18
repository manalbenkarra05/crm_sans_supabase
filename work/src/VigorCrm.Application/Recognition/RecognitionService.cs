using Microsoft.EntityFrameworkCore;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Recognition;

public interface IRecognitionService
{
    Task<RecognitionStatsDto> GetQuarterlyStatsAsync(int year, int quarter);
    Task SendCongratulationAsync(Guid adminUserId, Guid targetUserId, string badgeType, string? reason);
    Task<PerformerDto[]> GetTopPerformersAsync(int year, int quarter, int limit = 10);
}

public class RecognitionService : IRecognitionService
{
    private readonly CrmDbContext _db;

    public RecognitionService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<RecognitionStatsDto> GetQuarterlyStatsAsync(int year, int quarter)
    {
        var (startDate, endDate) = GetQuarterDates(year, quarter);
        
        // Récupérer tous les deals gagnés dans le trimestre
        var wonDeals = await _db.Deals
            .Where(d => 
                d.Stage == "won" && 
                d.CloseDate >= startDate && 
                d.CloseDate < endDate)
            .Include(d => d.Owner)
            .ToListAsync();

        // Calculer les performances par utilisateur
        var userPerformance = wonDeals
            .GroupBy(d => d.OwnerId)
            .Select(g => new
            {
                UserId = g.Key,
                User = g.First().Owner,
                WonDeals = g.Count(),
                TotalValue = g.Sum(d => d.Amount ?? 0)
            })
            .ToList();

        var quarterLabel = $"Q{quarter}-{year}";

        // Si aucun deal gagné, retourner une liste vide
        if (!userPerformance.Any())
        {
            return new RecognitionStatsDto(
                quarterLabel,
                year,
                quarter,
                Array.Empty<PerformerDto>()
            );
        }

        // Calculer le score pour chaque utilisateur
        // Score = (nombre de deals gagnés * 100) + (valeur totale / 1000)
        var performers = userPerformance
            .Select(p => new PerformerDto(
                p.UserId,
                p.User.Email,
                p.User.FirstName,
                p.User.LastName,
                p.WonDeals,
                p.TotalValue,
                (p.WonDeals * 100) + (double)(p.TotalValue / 1000),
                0 // Rank sera calculé après tri
            ))
            .OrderByDescending(p => p.Score)
            .ToList();

        // Assigner les rangs
        for (int i = 0; i < performers.Count; i++)
        {
            performers[i] = performers[i] with { Rank = i + 1 };
        }

        return new RecognitionStatsDto(
            quarterLabel,
            year,
            quarter,
            performers.ToArray()
        );
    }

    public async Task<PerformerDto[]> GetTopPerformersAsync(int year, int quarter, int limit = 10)
    {
        var stats = await GetQuarterlyStatsAsync(year, quarter);
        return stats.Performers.Take(limit).ToArray();
    }

    public async Task SendCongratulationAsync(Guid adminUserId, Guid targetUserId, string badgeType, string? reason)
    {
        // Vérifier que le badge type est valide
        var validBadgeTypes = new[] { "top_performer", "rising_star", "team_player", "problem_solver", "customer_favorite" };
        if (!validBadgeTypes.Contains(badgeType))
        {
            throw new ArgumentException($"Type de badge invalide: {badgeType}");
        }

        // Vérifier que l'utilisateur cible existe
        var targetUser = await _db.AppUsers.FindAsync(targetUserId);
        if (targetUser == null)
        {
            throw new KeyNotFoundException("Utilisateur introuvable");
        }

        // Créer le badge
        var badge = new Domain.Entities.UserBadge
        {
            UserId = targetUserId,
            BadgeType = badgeType,
            AwardedBy = adminUserId,
            AwardedAt = DateTime.UtcNow,
            Reason = reason,
            Active = true
        };

        _db.UserBadges.Add(badge);
        await _db.SaveChangesAsync();

        // Optionnel: Créer une notification pour l'utilisateur
        // (si vous avez un système de notifications)
    }

    private (DateTime startDate, DateTime endDate) GetQuarterDates(int year, int quarter)
    {
        var startMonth = (quarter - 1) * 3 + 1;
        var startDate = new DateTime(year, startMonth, 1, 0, 0, 0, DateTimeKind.Utc);
        var endDate = startDate.AddMonths(3);
        return (startDate, endDate);
    }
}

