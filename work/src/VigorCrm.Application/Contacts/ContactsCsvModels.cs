namespace VigorCrm.Application.Contacts;

public record ContactCsvRow(string FirstName, string LastName, string Email, string? Phone, string? Company, string? Address);
