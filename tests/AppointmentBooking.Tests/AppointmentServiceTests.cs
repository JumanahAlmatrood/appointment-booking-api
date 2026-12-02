using AppointmentBooking.Application.Appointments;
using AppointmentBooking.Application.Common.Exceptions;
using AppointmentBooking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Tests;

public class AppointmentServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    private readonly TestDb _db = new();
    private readonly FakeClock _clock = new(Now);
    private readonly AppointmentService _service;

    public AppointmentServiceTests() => _service = new AppointmentService(_db.Context, _clock);

    [Fact]
    public async Task Book_FreeSlot_CreatesAppointmentAndMarksSlotBooked()
    {
        var client = _db.AddClient();
        var slot = _db.AddSlot(Now.AddDays(1));

        var result = await _service.BookAsync(client.Id, new BookAppointmentRequest(slot.Id, "First visit"));

        Assert.Equal(AppointmentStatus.Booked, result.Status);
        Assert.Equal(slot.Id, result.SlotId);

        using var verify = _db.CreateContext();
        Assert.True((await verify.Slots.SingleAsync(s => s.Id == slot.Id)).IsBooked);
    }

    [Fact]
    public async Task Book_SlotAlreadyBooked_ThrowsConflict()
    {
        var first = _db.AddClient("first@test.local");
        var second = _db.AddClient("second@test.local");
        var slot = _db.AddSlot(Now.AddDays(1));

        await _service.BookAsync(first.Id, new BookAppointmentRequest(slot.Id, null));

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.BookAsync(second.Id, new BookAppointmentRequest(slot.Id, null)));
    }

    [Fact]
    public async Task Book_SlotInThePast_ThrowsValidation()
    {
        var client = _db.AddClient();
        var slot = _db.AddSlot(Now.AddHours(-1));

        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.BookAsync(client.Id, new BookAppointmentRequest(slot.Id, null)));
    }

    [Fact]
    public async Task Book_InactiveConsultant_ThrowsValidation()
    {
        var client = _db.AddClient();
        var slot = _db.AddSlot(Now.AddDays(1), activeConsultant: false);

        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.BookAsync(client.Id, new BookAppointmentRequest(slot.Id, null)));
    }

    [Fact]
    public async Task Cancel_ByOwner_ReleasesSlotForNewBooking()
    {
        var client = _db.AddClient();
        var other = _db.AddClient("other@test.local");
        var slot = _db.AddSlot(Now.AddDays(1));
        var booked = await _service.BookAsync(client.Id, new BookAppointmentRequest(slot.Id, null));

        await _service.CancelAsync(booked.Id, client.Id, isAdmin: false);
        var rebooked = await _service.BookAsync(other.Id, new BookAppointmentRequest(slot.Id, null));

        Assert.Equal(AppointmentStatus.Booked, rebooked.Status);
        Assert.Equal(other.Id, rebooked.ClientId);
    }

    [Fact]
    public async Task Cancel_ByAnotherClient_ThrowsForbidden()
    {
        var owner = _db.AddClient("owner@test.local");
        var stranger = _db.AddClient("stranger@test.local");
        var slot = _db.AddSlot(Now.AddDays(1));
        var booked = await _service.BookAsync(owner.Id, new BookAppointmentRequest(slot.Id, null));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _service.CancelAsync(booked.Id, stranger.Id, isAdmin: false));
    }

    [Fact]
    public async Task Cancel_LessThanTwoHoursBefore_ThrowsValidation()
    {
        var client = _db.AddClient();
        var slot = _db.AddSlot(Now.AddHours(1));
        var booked = await _service.BookAsync(client.Id, new BookAppointmentRequest(slot.Id, null));

        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.CancelAsync(booked.Id, client.Id, isAdmin: false));
    }

    [Fact]
    public async Task GetForClient_ReturnsOnlyThatClientsAppointments()
    {
        var client = _db.AddClient("mine@test.local");
        var other = _db.AddClient("theirs@test.local");
        var slotA = _db.AddSlot(Now.AddDays(1));
        var slotB = _db.AddSlot(Now.AddDays(2));
        await _service.BookAsync(client.Id, new BookAppointmentRequest(slotA.Id, null));
        await _service.BookAsync(other.Id, new BookAppointmentRequest(slotB.Id, null));

        var page = await _service.GetForClientAsync(client.Id, status: null, page: 1, pageSize: 10);

        Assert.Equal(1, page.TotalCount);
        Assert.All(page.Items, a => Assert.Equal(client.Id, a.ClientId));
    }

    public void Dispose() => _db.Dispose();
}
