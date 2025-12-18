using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Contacts;
using VigorCrm.Application.Common;
using System.Security.Claims;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("contacts")]
[Authorize] // admin & user
public class ContactsController : ControllerBase
{
    private readonly IContactsService _svc;

    public ContactsController(IContactsService svc) => _svc = svc;

    private Guid CurrentUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
           ?? User.FindFirstValue("sub")
           ?? throw new UnauthorizedAccessException());

    private bool IsAdmin() => User.IsInRole("admin");

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ContactDetails>> Get(Guid id, CancellationToken ct)
        => (await _svc.GetAsync(id, CurrentUserId(), IsAdmin(), ct)) is { } c ? Ok(c) : NotFound();

    [HttpGet]
    public async Task<ActionResult<PagedResult<ContactListItem>>> Search(
        [FromQuery] string? text,
        [FromQuery] Guid? companyId,
        [FromQuery] bool? active,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var q = new ContactSearchQuery(text, companyId, active, Math.Max(1, page), Math.Clamp(pageSize, 1, 500));
        return Ok(await _svc.SearchAsync(q, CurrentUserId(), IsAdmin(), ct));
    }

    [HttpPost]
    public async Task<ActionResult<ContactDetails>> Create([FromBody] ContactCreateRequest req, CancellationToken ct)
    {
        var created = await _svc.CreateAsync(CurrentUserId(), req, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ContactDetails>> Update(Guid id, [FromBody] ContactUpdateRequest req, CancellationToken ct)
        => Ok(await _svc.UpdateAsync(id, CurrentUserId(), IsAdmin(), req, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _svc.DeleteAsync(id, CurrentUserId(), IsAdmin(), ct);
        return NoContent();
    }

    // ---------- CSV ----------
    [HttpPost("import")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<ActionResult<object>> Import([FromForm] IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest("Fichier manquant.");
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var count = await _svc.ImportCsvAsync(ms.ToArray(), CurrentUserId(), ct);
        return Ok(new { imported = count });
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] string? text, [FromQuery] Guid? companyId, [FromQuery] bool? active, CancellationToken ct)
    {
        var bytes = await _svc.ExportCsvAsync(new ContactSearchQuery(text, companyId, active, 1, int.MaxValue), CurrentUserId(), IsAdmin(), ct);
        return File(bytes, "text/csv", "contacts.csv");
    }
}
