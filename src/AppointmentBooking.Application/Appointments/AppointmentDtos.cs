using AppointmentBooking.Domain.Enums;

namespace AppointmentBooking.Application.Appointments;

public sealed record BookAppointmentRequest(Guid SlotId, string? Notes);

public sealed record AppointmentDto(
    Guid Id,
    Guid SlotId,
    Guid ConsultantId,
    string ConsultantName,
    Guid ClientId,
    DateTime StartUtc,
    DateTime EndUtc,
    AppointmentStatus Status,
    string? Notes,
    DateTime CreatedAtUtc);
