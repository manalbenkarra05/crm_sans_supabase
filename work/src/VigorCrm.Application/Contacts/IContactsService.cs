using System.Threading.Tasks;
using System.Threading;
using VigorCrm.Application.Common;

namespace VigorCrm.Application.Contacts;

public interface IContactsService
{
    Task<ContactDetails?> GetAsync(Guid id, Guid currentUserId, bool isAdmin, CancellationToken ct);
    Task<PagedResult<ContactListItem>> SearchAsync(ContactSearchQuery query, Guid currentUserId, bool isAdmin, CancellationToken ct);
    Task<ContactDetails> CreateAsync(Guid currentUserId, ContactCreateRequest req, CancellationToken ct);
    Task<ContactDetails> UpdateAsync(Guid id, Guid currentUserId, bool isAdmin, ContactUpdateRequest req, CancellationToken ct);
    Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin, CancellationToken ct);

    Task<int> ImportCsvAsync(byte[] csvData, Guid currentUserId, CancellationToken ct);
    Task<byte[]> ExportCsvAsync(ContactSearchQuery query, Guid currentUserId, bool isAdmin, CancellationToken ct);
}
