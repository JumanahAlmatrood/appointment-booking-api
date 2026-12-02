namespace AppointmentBooking.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the clock so time-based rules can be unit tested.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
