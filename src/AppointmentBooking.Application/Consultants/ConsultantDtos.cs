namespace AppointmentBooking.Application.Consultants;

public sealed record ConsultantDto(Guid Id, string FullName, string Specialty, string? Bio, bool IsActive);

public sealed record CreateConsultantRequest(string FullName, string Specialty, string? Bio);

public sealed record UpdateConsultantRequest(string FullName, string Specialty, string? Bio, bool IsActive);
