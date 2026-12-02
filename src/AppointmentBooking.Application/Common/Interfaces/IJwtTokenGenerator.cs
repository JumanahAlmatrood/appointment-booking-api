using AppointmentBooking.Application.Auth;
using AppointmentBooking.Domain.Entities;

namespace AppointmentBooking.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    AuthResponse Generate(User user);
}
