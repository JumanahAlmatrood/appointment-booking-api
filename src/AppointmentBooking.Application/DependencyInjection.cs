using AppointmentBooking.Application.Appointments;
using AppointmentBooking.Application.Auth;
using AppointmentBooking.Application.Consultants;
using AppointmentBooking.Application.Slots;
using Microsoft.Extensions.DependencyInjection;

namespace AppointmentBooking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IConsultantService, ConsultantService>();
        services.AddScoped<ISlotService, SlotService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        return services;
    }
}
