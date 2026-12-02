namespace AppointmentBooking.Application.Slots;

public sealed record SlotDto(Guid Id, Guid ConsultantId, DateTime StartUtc, DateTime EndUtc, bool IsBooked);

public sealed record CreateSlotRequest(DateTime StartUtc, DateTime EndUtc);
