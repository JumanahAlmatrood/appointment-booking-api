namespace AppointmentBooking.Domain.Entities;

/// <summary>
/// A time window in which a consultant can receive one appointment.
/// </summary>
public class AvailabilitySlot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsultantId { get; set; }
    public Consultant Consultant { get; set; } = null!;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public bool IsBooked { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public bool OverlapsWith(DateTime startUtc, DateTime endUtc) =>
        StartUtc < endUtc && startUtc < EndUtc;
}
