using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Contacts;
using System.Security.Claims;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("contacts/csv")]
[Authorize]
public class ContactsCsvController : ControllerBase
{
    private readonly IContactsService _contacts;
    public ContactsCsvController(IContactsService contacts) => _contacts = contacts;

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException());

    private bool IsAdmin() => User.IsInRole("admin");

    [HttpPost("import")]
    [ApiExplorerSettings(IgnoreApi = true)]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB
    public async Task<IActionResult> Import([FromForm] IFormFile file, CancellationToken ct)
    {
        if (file == null) return BadRequest("Aucun fichier envoyé.");
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var count = await _contacts.ImportCsvAsync(ms.ToArray(), CurrentUserId(), ct);
        return Ok(new { imported = count });
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? text, [FromQuery] Guid? companyId, [FromQuery] bool? active, CancellationToken ct)
    {
        var query = new ContactSearchQuery(text, companyId, active, 1, int.MaxValue);
        var bytes = await _contacts.ExportCsvAsync(query, CurrentUserId(), IsAdmin(), ct);
        return File(bytes, "text/csv", "contacts_export.csv");
    }
}
