namespace AppointmentBooking.Domain.Entities;

public class Consultant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<AvailabilitySlot> Slots { get; set; } = new List<AvailabilitySlot>();
}
