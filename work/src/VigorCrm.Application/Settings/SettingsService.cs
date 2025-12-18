using Microsoft.EntityFrameworkCore;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Settings;

public interface ISettingsService
{
    Task<SettingsDto> GetAllAsync();
    Task<Dictionary<string, string>> GetByCategoryAsync(string category);
    Task<string?> GetValueAsync(string key);
    Task UpdateSettingsAsync(string category, Dictionary<string, string> settings);
    Task SetValueAsync(string key, string value, string? category = null);
}

public class SettingsService : ISettingsService
{
    private readonly CrmDbContext _db;

    public SettingsService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<SettingsDto> GetAllAsync()
    {
        var allSettings = await _db.AppSettings.ToListAsync();
        
        var grouped = allSettings.GroupBy(s => s.Category ?? "general")
            .ToDictionary(g => g.Key, g => g.ToDictionary(s => s.Key, s => s.Value));

        return new SettingsDto(
            General: grouped.GetValueOrDefault("general", new Dictionary<string, string>()),
            Notifications: grouped.GetValueOrDefault("notifications", new Dictionary<string, string>()),
            Security: grouped.GetValueOrDefault("security", new Dictionary<string, string>()),
            Email: grouped.GetValueOrDefault("email", new Dictionary<string, string>()),
            Database: grouped.GetValueOrDefault("database", new Dictionary<string, string>()),
            Api: grouped.GetValueOrDefault("api", new Dictionary<string, string>())
        );
    }

    public async Task<Dictionary<string, string>> GetByCategoryAsync(string category)
    {
        var settings = await _db.AppSettings
            .Where(s => s.Category == category)
            .ToDictionaryAsync(s => s.Key, s => s.Value);
        
        return settings;
    }

    public async Task<string?> GetValueAsync(string key)
    {
        var setting = await _db.AppSettings
            .FirstOrDefaultAsync(s => s.Key == key);
        
        return setting?.Value;
    }

    public async Task UpdateSettingsAsync(string category, Dictionary<string, string> settings)
    {
        var existingSettings = await _db.AppSettings
            .Where(s => s.Category == category)
            .ToListAsync();

        foreach (var (key, value) in settings)
        {
            var existing = existingSettings.FirstOrDefault(s => s.Key == key);
            
            if (existing != null)
            {
                existing.Value = value;
                existing.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _db.AppSettings.Add(new AppSettings
                {
                    Key = key,
                    Value = value,
                    Category = category,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task SetValueAsync(string key, string value, string? category = null)
    {
        var existing = await _db.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
        
        if (existing != null)
        {
            existing.Value = value;
            existing.UpdatedAt = DateTime.UtcNow;
            if (category != null)
                existing.Category = category;
        }
        else
        {
            _db.AppSettings.Add(new AppSettings
            {
                Key = key,
                Value = value,
                Category = category ?? "general",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
    }
}

