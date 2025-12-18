using System.Text;
using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Common;
using VigorCrm.Infrastructure.Persistence;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Application.Contacts;

public class ContactsService : IContactsService
{
    private readonly CrmDbContext _db;
    public ContactsService(CrmDbContext db) => _db = db;

    private IQueryable<Contact> Scoped(Guid currentUserId, bool isAdmin)
        => isAdmin
            ? _db.Contacts.AsQueryable()
            : _db.Contacts.Where(c => c.OwnerId == currentUserId);

    public async Task<ContactDetails?> GetAsync(Guid id, Guid currentUserId, bool isAdmin, CancellationToken ct)
    {
        var contact = await Scoped(currentUserId, isAdmin)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return contact is null ? null : ToDetails(contact);
    }

    public async Task<PagedResult<ContactListItem>> SearchAsync(ContactSearchQuery query, Guid currentUserId, bool isAdmin, CancellationToken ct)
    {
        var q = Scoped(currentUserId, isAdmin).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var text = query.Text;
            q = q.Where(c =>
                (c.Email ?? "").Contains(text) ||
                (c.FirstName ?? "").Contains(text) ||
                (c.LastName ?? "").Contains(text));
        }

        if (query.Active.HasValue)
            q = q.Where(c => c.IsActive == query.Active.Value);

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new ContactListItem(
                c.Id,
                c.FirstName ?? "",
                c.LastName ?? "",
                c.Email ?? "",
                c.Phone,
                c.IsActive))
            .ToListAsync(ct);

        return new PagedResult<ContactListItem>(items, total, query.Page, query.PageSize);
    }

    public async Task<ContactDetails> CreateAsync(Guid currentUserId, ContactCreateRequest req, CancellationToken ct)
    {
        var entity = new Contact
        {
            FirstName = req.FirstName,
            LastName = req.LastName,
            Email = req.Email,
            Phone = req.Phone,
            Company = req.Company,
            AddressLine1 = req.AddressLine1,
            AddressLine2 = req.AddressLine2,
            City = req.City,
            PostalCode = req.PostalCode,
            Country = req.Country,
            Notes = req.Notes,
            OwnerId = currentUserId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _db.Contacts.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToDetails(entity);
    }

    public async Task<ContactDetails> UpdateAsync(Guid id, Guid currentUserId, bool isAdmin, ContactUpdateRequest req, CancellationToken ct)
    {
        var entity = await Scoped(currentUserId, isAdmin).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new KeyNotFoundException("Contact introuvable.");

        if (req.FirstName is not null) entity.FirstName = req.FirstName;
        if (req.LastName is not null) entity.LastName = req.LastName;
        if (req.Email is not null) entity.Email = req.Email;
        if (req.Phone is not null) entity.Phone = req.Phone;
        if (req.Company is not null) entity.Company = req.Company;
        if (req.AddressLine1 is not null) entity.AddressLine1 = req.AddressLine1;
        if (req.AddressLine2 is not null) entity.AddressLine2 = req.AddressLine2;
        if (req.City is not null) entity.City = req.City;
        if (req.PostalCode is not null) entity.PostalCode = req.PostalCode;
        if (req.Country is not null) entity.Country = req.Country;
        if (req.Notes is not null) entity.Notes = req.Notes;
        if (req.IsActive.HasValue) entity.IsActive = req.IsActive.Value;

        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return ToDetails(entity);
    }

    public async Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin, CancellationToken ct)
    {
        var entity = await Scoped(currentUserId, isAdmin).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new KeyNotFoundException("Contact introuvable.");
        _db.Contacts.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<int> ImportCsvAsync(byte[] csvData, Guid currentUserId, CancellationToken ct)
    {
        if (csvData == null || csvData.Length == 0) return 0;

        using var ms = new MemoryStream(csvData);
        using var reader = new StreamReader(ms, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        int imported = 0;
        bool headerSkipped = false;
        string? line;
        var now = DateTime.UtcNow;

        while ((line = await reader.ReadLineAsync()) != null)
        {
            if (!headerSkipped) { headerSkipped = true; continue; } // saute l'en-tête

            var cells = ParseCsvLine(line);
            if (cells.Length < 3) continue;

            var first = cells[0].Trim();
            var last = cells[1].Trim();
            var email = cells[2].Trim();
            var phone = cells.Length > 3 ? cells[3].Trim() : null;
            var company = cells.Length > 4 ? cells[4].Trim() : null;
            var addressLine1 = cells.Length > 5 ? cells[5].Trim() : null;
            var addressLine2 = cells.Length > 6 ? cells[6].Trim() : null;
            var city = cells.Length > 7 ? cells[7].Trim() : null;
            var postalCode = cells.Length > 8 ? cells[8].Trim() : null;
            var country = cells.Length > 9 ? cells[9].Trim() : null;
            var notes = cells.Length > 10 ? cells[10].Trim() : null;
            
            if (string.IsNullOrWhiteSpace(email)) continue;

            var exists = await Scoped(currentUserId, false).AsNoTracking().AnyAsync(c => c.Email == email, ct);
            if (exists) continue;

            var entity = new Contact
            {
                FirstName = first,
                LastName = last,
                Email = email,
                Phone = phone,
                Company = company,
                AddressLine1 = addressLine1,
                AddressLine2 = addressLine2,
                City = city,
                PostalCode = postalCode,
                Country = country,
                Notes = notes,
                OwnerId = currentUserId,
                IsActive = true,
                CreatedAt = now
            };
            _db.Contacts.Add(entity);
            imported++;
        }

        await _db.SaveChangesAsync(ct);
        return imported;
    }

    public async Task<byte[]> ExportCsvAsync(ContactSearchQuery query, Guid currentUserId, bool isAdmin, CancellationToken ct)
    {
        var scoped = Scoped(currentUserId, isAdmin).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var text = query.Text;
            scoped = scoped.Where(c =>
                (c.Email ?? "").Contains(text) ||
                (c.FirstName ?? "").Contains(text) ||
                (c.LastName ?? "").Contains(text));
        }

        if (query.Active.HasValue)
            scoped = scoped.Where(c => c.IsActive == query.Active.Value);

        var contacts = await scoped
            .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
            .Select(c => new { 
                c.FirstName, 
                c.LastName, 
                c.Email, 
                c.Phone, 
                c.Company,
                c.AddressLine1,
                c.AddressLine2,
                c.City,
                c.PostalCode,
                c.Country,
                c.Notes,
                c.IsActive 
            })
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("FirstName,LastName,Email,Phone,Company,AddressLine1,AddressLine2,City,PostalCode,Country,Notes,Status");
        foreach (var c in contacts)
            sb.AppendLine($"{Esc(c.FirstName)},{Esc(c.LastName)},{Esc(c.Email)},{Esc(c.Phone)},{Esc(c.Company)},{Esc(c.AddressLine1)},{Esc(c.AddressLine2)},{Esc(c.City)},{Esc(c.PostalCode)},{Esc(c.Country)},{Esc(c.Notes)},{(c.IsActive ? "Actif" : "Inactif")}");

        return Encoding.UTF8.GetBytes(sb.ToString());

        static string Esc(string? s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var t = s.Replace("\"", "\"\"");
            return t.Contains(',') ? $"\"{t}\"" : t;
        }
    }

    private static string[] ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++; // Skip next quote
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        result.Add(current.ToString());
        return result.ToArray();
    }

    private static ContactDetails ToDetails(Contact c)
        => new(
            c.Id,
            c.FirstName ?? "",
            c.LastName ?? "",
            c.Email ?? "",
            c.Phone,
            c.Company,
            c.AddressLine1,
            c.AddressLine2,
            c.City,
            c.PostalCode,
            c.Country,
            c.Notes,
            c.IsActive);
}
