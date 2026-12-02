using AppointmentBooking.Application.Common.Exceptions;
using AppointmentBooking.Application.Common.Interfaces;
using AppointmentBooking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Application.Slots;

public interface ISlotService
{
    Task<IReadOnlyList<SlotDto>> GetAvailableAsync(Guid consultantId, DateTime? fromUtc, DateTime? toUtc, CancellationToken ct = default);
    Task<SlotDto> CreateAsync(Guid consultantId, CreateSlotRequest request, CancellationToken ct = default);
}

public sealed class SlotService : ISlotService
{
    private static readonly TimeSpan MaxSlotLength = TimeSpan.FromHours(4);

    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public SlotService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<SlotDto>> GetAvailableAsync(
        Guid consultantId, DateTime? fromUtc, DateTime? toUtc, CancellationToken ct = default)
    {
        await EnsureActiveConsultantAsync(consultantId, ct);

        var now = _clock.UtcNow;
        var from = fromUtc.HasValue && fromUtc.Value > now ? fromUtc.Value : now;

        var query = _db.Slots.AsNoTracking()
            .Where(s => s.ConsultantId == consultantId && !s.IsBooked && s.StartUtc >= from);

        if (toUtc.HasValue)
            query = query.Where(s => s.StartUtc < toUtc.Value);

        return await query
            .OrderBy(s => s.StartUtc)
            .Select(s => new SlotDto(s.Id, s.ConsultantId, s.StartUtc, s.EndUtc, s.IsBooked))
            .ToListAsync(ct);
    }

    public async Task<SlotDto> CreateAsync(Guid consultantId, CreateSlotRequest request, CancellationToken ct = default)
    {
        if (request.EndUtc <= request.StartUtc)
            throw new ValidationException("Slot end time must be after its start time.");
        if (request.EndUtc - request.StartUtc > MaxSlotLength)
            throw new ValidationException($"A slot cannot be longer than {MaxSlotLength.TotalHours} hours.");
        if (request.StartUtc <= _clock.UtcNow)
            throw new ValidationException("A slot must start in the future.");

        await EnsureActiveConsultantAsync(consultantId, ct);

        var overlaps = await _db.Slots.AnyAsync(s =>
            s.ConsultantId == consultantId &&
            s.StartUtc < request.EndUtc &&
            request.StartUtc < s.EndUtc, ct);

        if (overlaps)
            throw new ConflictException("This slot overlaps an existing slot for the consultant.");

        var slot = new AvailabilitySlot
        {
            ConsultantId = consultantId,
            StartUtc = request.StartUtc,
            EndUtc = request.EndUtc
        };

        _db.Slots.Add(slot);
        await _db.SaveChangesAsync(ct);

        return new SlotDto(slot.Id, slot.ConsultantId, slot.StartUtc, slot.EndUtc, slot.IsBooked);
    }

    private async Task EnsureActiveConsultantAsync(Guid consultantId, CancellationToken ct)
    {
        var exists = await _db.Consultants.AnyAsync(c => c.Id == consultantId && c.IsActive, ct);
        if (!exists)
            throw new NotFoundException(nameof(Consultant), consultantId);
    }
}
