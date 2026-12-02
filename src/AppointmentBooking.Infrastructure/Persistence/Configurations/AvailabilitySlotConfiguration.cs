using AppointmentBooking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointmentBooking.Infrastructure.Persistence.Configurations;

public class AvailabilitySlotConfiguration : IEntityTypeConfiguration<AvailabilitySlot>
{
    public void Configure(EntityTypeBuilder<AvailabilitySlot> builder)
    {
        builder.HasKey(s => s.Id);

        builder.HasOne(s => s.Consultant)
            .WithMany(c => c.Slots)
            .HasForeignKey(s => s.ConsultantId)
            .OnDelete(DeleteBehavior.Cascade);

        // Speeds up "available slots for a consultant from a date" queries.
        builder.HasIndex(s => new { s.ConsultantId, s.StartUtc });
    }
}
