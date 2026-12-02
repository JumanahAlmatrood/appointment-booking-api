using AppointmentBooking.Application.Common.Interfaces;

namespace AppointmentBooking.Infrastructure.Services;

public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
