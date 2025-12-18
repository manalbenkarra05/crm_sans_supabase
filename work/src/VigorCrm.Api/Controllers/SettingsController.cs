using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Settings;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("api/settings")]
[Authorize(Roles = "admin")]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _settingsService;

    public SettingsController(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [HttpGet]
    public async Task<ActionResult<SettingsDto>> GetAll()
    {
        var settings = await _settingsService.GetAllAsync();
        return Ok(settings);
    }

    [HttpGet("{category}")]
    public async Task<ActionResult<Dictionary<string, string>>> GetByCategory(string category)
    {
        var settings = await _settingsService.GetByCategoryAsync(category);
        return Ok(settings);
    }

    [HttpPut("{category}")]
    public async Task<IActionResult> UpdateCategory(string category, [FromBody] Dictionary<string, string> settings)
    {
        try
        {
            await _settingsService.UpdateSettingsAsync(category, settings);
            return Ok(new { message = "Paramètres mis à jour avec succès" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("initialize")]
    public async Task<IActionResult> InitializeDefaults()
    {
        try
        {
            // Initialiser les paramètres par défaut
            var defaults = new Dictionary<string, Dictionary<string, string>>
            {
                ["general"] = new Dictionary<string, string>
                {
                    ["companyName"] = "Mon Entreprise",
                    ["timezone"] = "Europe/Paris",
                    ["language"] = "fr",
                    ["currency"] = "EUR"
                },
                ["notifications"] = new Dictionary<string, string>
                {
                    ["emailNotifications"] = "true",
                    ["pushNotifications"] = "false",
                    ["weeklyReports"] = "true"
                },
                ["security"] = new Dictionary<string, string>
                {
                    ["twoFactorAuth"] = "false",
                    ["sessionTimeout"] = "60",
                    ["passwordPolicy"] = "strong"
                },
                ["email"] = new Dictionary<string, string>
                {
                    ["smtpServer"] = "smtp.gmail.com",
                    ["smtpPort"] = "587",
                    ["smtpUser"] = "",
                    ["smtpPassword"] = "",
                    ["emailSignature"] = "Cordialement,\nÉquipe CRM"
                },
                ["database"] = new Dictionary<string, string>
                {
                    ["autoBackup"] = "true",
                    ["backupFrequency"] = "daily",
                    ["retentionPeriod"] = "30"
                },
                ["api"] = new Dictionary<string, string>
                {
                    ["apiEnabled"] = "true",
                    ["apiRateLimit"] = "1000"
                }
            };

            foreach (var (category, settings) in defaults)
            {
                await _settingsService.UpdateSettingsAsync(category, settings);
            }

            return Ok(new { message = "Paramètres par défaut initialisés" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}

