namespace VigorCrm.Application.Settings;

public record SettingsDto(
    Dictionary<string, string> General,
    Dictionary<string, string> Notifications,
    Dictionary<string, string> Security,
    Dictionary<string, string> Email,
    Dictionary<string, string> Database,
    Dictionary<string, string> Api
);

public record UpdateSettingsRequest(
    string Category,
    Dictionary<string, string> Settings
);

public record SettingItemDto(
    string Key,
    string Value,
    string? Category,
    string? Description
);

