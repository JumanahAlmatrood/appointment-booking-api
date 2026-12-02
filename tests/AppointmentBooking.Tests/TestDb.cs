using AppointmentBooking.Application.Common.Interfaces;
using AppointmentBooking.Domain.Entities;
using AppointmentBooking.Domain.Enums;
using AppointmentBooking.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Tests;

/// <summary>
/// A real SQLite database kept in memory for one test, so constraints and indexes behave as in production.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        Context = CreateContext();
        Context.Database.EnsureCreated();
    }

    public AppDbContext Context { get; }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public User AddClient(string email = "client@test.local")
    {
        var user = new User { FullName = "Test Client", Email = email, PasswordHash = "x", Role = UserRole.Client };
        Context.Users.Add(user);
        Context.SaveChanges();
        return user;
    }

    public AvailabilitySlot AddSlot(DateTime startUtc, int minutes = 45, bool activeConsultant = true)
    {
        var consultant = new Consultant { FullName = "Test Consultant", Specialty = "Testing", IsActive = activeConsultant };
        var slot = new AvailabilitySlot { Consultant = consultant, StartUtc = startUtc, EndUtc = startUtc.AddMinutes(minutes) };
        Context.Slots.Add(slot);
        Context.SaveChanges();
        return slot;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}

public sealed class FakeClock : IDateTimeProvider
{
    public FakeClock(DateTime utcNow) => UtcNow = utcNow;
    public DateTime UtcNow { get; set; }
}
