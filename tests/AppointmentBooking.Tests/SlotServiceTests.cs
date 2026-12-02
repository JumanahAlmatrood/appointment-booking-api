using AppointmentBooking.Application.Common.Exceptions;
using AppointmentBooking.Application.Slots;

namespace AppointmentBooking.Tests;

public class SlotServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    private readonly TestDb _db = new();
    private readonly SlotService _service;

    public SlotServiceTests() => _service = new SlotService(_db.Context, new FakeClock(Now));

    [Fact]
    public async Task Create_OverlappingSlot_ThrowsConflict()
    {
        var existing = _db.AddSlot(Now.AddDays(1), minutes: 60);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(
            existing.ConsultantId,
            new CreateSlotRequest(existing.StartUtc.AddMinutes(30), existing.EndUtc.AddMinutes(30))));
    }

    [Fact]
    public async Task Create_EndBeforeStart_ThrowsValidation()
    {
        var existing = _db.AddSlot(Now.AddDays(1));
        var start = Now.AddDays(3);

        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.CreateAsync(existing.ConsultantId, new CreateSlotRequest(start, start.AddMinutes(-30))));
    }

    [Fact]
    public async Task GetAvailable_HidesBookedAndPastSlots()
    {
        var free = _db.AddSlot(Now.AddDays(1));
        var consultantId = free.ConsultantId;

        _db.Context.Slots.Add(new() { ConsultantId = consultantId, StartUtc = Now.AddDays(2), EndUtc = Now.AddDays(2).AddMinutes(45), IsBooked = true });
        _db.Context.Slots.Add(new() { ConsultantId = consultantId, StartUtc = Now.AddDays(-1), EndUtc = Now.AddDays(-1).AddMinutes(45) });
        await _db.Context.SaveChangesAsync();

        var slots = await _service.GetAvailableAsync(consultantId, null, null);

        var only = Assert.Single(slots);
        Assert.Equal(free.Id, only.Id);
    }

    public void Dispose() => _db.Dispose();
}
