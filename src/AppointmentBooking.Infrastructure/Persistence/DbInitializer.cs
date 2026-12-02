using AppointmentBooking.Application.Common.Interfaces;
using AppointmentBooking.Domain.Entities;
using AppointmentBooking.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AppointmentBooking.Infrastructure.Persistence;

/// <summary>
/// Creates the database and adds demo data the first time the API starts.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(
        AppDbContext db, IPasswordHasher hasher, IDateTimeProvider clock, IConfiguration configuration)
    {
        await db.Database.EnsureCreatedAsync();

        if (!await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
        {
            var email = configuration["Seed:AdminEmail"];
            var password = configuration["Seed:AdminPassword"];

            if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
            {
                db.Users.Add(new User
                {
                    FullName = "System Admin",
                    Email = email.Trim().ToLowerInvariant(),
                    PasswordHash = hasher.Hash(password),
                    Role = UserRole.Admin,
                    CreatedAtUtc = clock.UtcNow
                });
            }
        }

        if (!await db.Consultants.AnyAsync())
        {
            var consultants = new[]
            {
                new Consultant { FullName = "Dr. Sara Alharbi", Specialty = "Career Coaching", Bio = "Helps graduates plan their first career steps." },
                new Consultant { FullName = "Eng. Fahad Alotaibi", Specialty = "Software Architecture", Bio = "Reviews system designs and technical plans." },
                new Consultant { FullName = "Noura Alqahtani", Specialty = "Business Analysis", Bio = "Turns business needs into clear requirements." }
            };

            var firstDay = clock.UtcNow.Date.AddDays(1);
            foreach (var consultant in consultants)
            {
                for (var day = 0; day < 5; day++)
                {
                    foreach (var hour in new[] { 6, 7, 9, 10 }) // 9 AM to 1 PM Saudi time
                    {
                        var start = firstDay.AddDays(day).AddHours(hour);
                        consultant.Slots.Add(new AvailabilitySlot { StartUtc = start, EndUtc = start.AddMinutes(45) });
                    }
                }
            }

            db.Consultants.AddRange(consultants);
        }

        await db.SaveChangesAsync();
    }
}
