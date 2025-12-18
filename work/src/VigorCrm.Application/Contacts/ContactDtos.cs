namespace VigorCrm.Application.Contacts;

public record ContactListItem(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    bool IsActive
);

public record ContactDetails(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? Company,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? PostalCode,
    string? Country,
    string? Notes,
    bool IsActive
);

public record ContactCreateRequest(
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? Company,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? PostalCode,
    string? Country,
    string? Notes
);

public record ContactUpdateRequest(
    string? FirstName,
    string? LastName,
    string? Email,
    string? Phone,
    string? Company,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? PostalCode,
    string? Country,
    string? Notes,
    bool? IsActive
);

public record ContactSearchQuery(
    string? Text,
    Guid? CompanyId,
    bool? Active,
    int Page,
    int PageSize
);
