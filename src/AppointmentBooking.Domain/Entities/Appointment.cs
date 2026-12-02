using AppointmentBooking.Domain.Enums;

namespace AppointmentBooking.Domain.Entities;

public class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SlotId { get; set; }
    public AvailabilitySlot Slot { get; set; } = null!;
    public Guid ClientId { get; set; }
    public User Client { get; set; } = null!;
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Booked;
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>
    /// Cancels the appointment and releases its slot so it can be booked again.
    /// </summary>
    public void Cancel(DateTime nowUtc)
    {
        Status = AppointmentStatus.Cancelled;
        CancelledAtUtc = nowUtc;
        Slot.IsBooked = false;
    }
}
