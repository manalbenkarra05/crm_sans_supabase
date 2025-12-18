using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Activity;

public interface IActivityService
{
    Task<IEnumerable<ActivityLogDto>> ListAsync(ActivityQuery q, int limit = 200);
    Task LogAsync(Guid userId, string action, string entity, string entityId, string? metadataJson = null);
}

public class ActivityService : IActivityService
{
    private readonly CrmDbContext _db;
    public ActivityService(CrmDbContext db) { _db = db; }

    public async Task<IEnumerable<ActivityLogDto>> ListAsync(ActivityQuery q, int limit = 200)
    {
        var qr = _db.ActivityLogs.AsQueryable();
        
        // Note: Entity et EntityId sont stockés dans metadata (jsonb)
        // On ne peut pas filtrer directement sur ces champs sans parsing JSON
        // Pour l'instant, on ignore ces filtres ou on les applique après chargement
        
        if (q.UserId.HasValue) qr = qr.Where(a => a.UserId == q.UserId);
        if (q.From.HasValue) qr = qr.Where(a => a.OccurredAt >= q.From.Value);
        if (q.To.HasValue) qr = qr.Where(a => a.OccurredAt < q.To.Value);

        var logs = await qr.OrderByDescending(a => a.OccurredAt).Take(limit).ToListAsync();
        
        // Extraire Entity et EntityId depuis metadata
        var result = new List<ActivityLogDto>();
        foreach (var log in logs)
        {
            string entity = "unknown";
            string entityId = "";
            
            if (!string.IsNullOrEmpty(log.MetadataJson))
            {
                try
                {
                    var metadata = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(log.MetadataJson);
                    if (metadata != null)
                    {
                        if (metadata.TryGetValue("entity", out var entityElem))
                            entity = entityElem.GetString() ?? "unknown";
                        if (metadata.TryGetValue("entityId", out var entityIdElem))
                            entityId = entityIdElem.GetString() ?? "";
                    }
                }
                catch
                {
                    // Si le parsing échoue, on garde les valeurs par défaut
                }
            }
            
            // Appliquer les filtres Entity et EntityId après chargement
            if (!string.IsNullOrWhiteSpace(q.Entity) && entity != q.Entity) continue;
            if (!string.IsNullOrWhiteSpace(q.EntityId) && entityId != q.EntityId) continue;
            
            result.Add(new ActivityLogDto(log.Id, log.OccurredAt, log.UserId, log.Action, entity, entityId, log.MetadataJson));
        }
        
        return result;
    }

    public async Task LogAsync(Guid userId, string action, string entity, string entityId, string? metadataJson = null)
    {
        // Construire le metadata JSON avec entity et entityId
        var metadata = new Dictionary<string, object>
        {
            { "entity", entity },
            { "entityId", entityId }
        };
        
        // Si metadataJson est fourni, le parser et le fusionner
        if (!string.IsNullOrEmpty(metadataJson))
        {
            try
            {
                var existingMetadata = JsonSerializer.Deserialize<Dictionary<string, object>>(metadataJson);
                if (existingMetadata != null)
                {
                    foreach (var kvp in existingMetadata)
                    {
                        metadata[kvp.Key] = kvp.Value;
                    }
                }
            }
            catch
            {
                // Si le parsing échoue, on garde juste entity et entityId
            }
        }
        
        var metadataJsonFinal = JsonSerializer.Serialize(metadata);
        
        _db.ActivityLogs.Add(new Domain.Entities.ActivityLog
        {
            UserId = userId,
            Action = action,
            MetadataJson = metadataJsonFinal
        });
        await _db.SaveChangesAsync();
    }
}
