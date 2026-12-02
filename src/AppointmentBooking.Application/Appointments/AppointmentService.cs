using System.Linq.Expressions;
using AppointmentBooking.Application.Common.Exceptions;
using AppointmentBooking.Application.Common.Interfaces;
using AppointmentBooking.Application.Common.Models;
using AppointmentBooking.Domain.Entities;
using AppointmentBooking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Application.Appointments;

public interface IAppointmentService
{
    Task<AppointmentDto> BookAsync(Guid clientId, BookAppointmentRequest request, CancellationToken ct = default);
    Task<AppointmentDto> GetByIdAsync(Guid appointmentId, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<PagedResult<AppointmentDto>> GetForClientAsync(Guid clientId, AppointmentStatus? status, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResult<AppointmentDto>> GetAllAsync(Guid? consultantId, DateTime? fromUtc, DateTime? toUtc, int page, int pageSize, CancellationToken ct = default);
    Task CancelAsync(Guid appointmentId, Guid userId, bool isAdmin, CancellationToken ct = default);
}

public sealed class AppointmentService : IAppointmentService
{
    private const int MaxNotesLength = 500;
    private static readonly TimeSpan MinCancellationNotice = TimeSpan.FromHours(2);

    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public AppointmentService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    // Single projection reused by every read query, translated to SQL by EF Core.
    private static readonly Expression<Func<Appointment, AppointmentDto>> ToDto = a => new AppointmentDto(
        a.Id,
        a.SlotId,
        a.Slot.ConsultantId,
        a.Slot.Consultant.FullName,
        a.ClientId,
        a.Slot.StartUtc,
        a.Slot.EndUtc,
        a.Status,
        a.Notes,
        a.CreatedAtUtc);

    public async Task<AppointmentDto> BookAsync(Guid clientId, BookAppointmentRequest request, CancellationToken ct = default)
    {
        if (request.Notes is { Length: > MaxNotesLength })
            throw new ValidationException($"Notes cannot be longer than {MaxNotesLength} characters.");

        var slot = await _db.Slots
            .Include(s => s.Consultant)
            .FirstOrDefaultAsync(s => s.Id == request.SlotId, ct)
            ?? throw new NotFoundException(nameof(AvailabilitySlot), request.SlotId);

        if (!slot.Consultant.IsActive)
            throw new ValidationException("This consultant is not accepting appointments.");
        if (slot.StartUtc <= _clock.UtcNow)
            throw new ValidationException("Cannot book a slot that has already started.");
        if (slot.IsBooked)
            throw new ConflictException("This slot is already booked.");

        var appointment = new Appointment
        {
            SlotId = slot.Id,
            Slot = slot,
            ClientId = clientId,
            Notes = request.Notes?.Trim(),
            CreatedAtUtc = _clock.UtcNow
        };

        slot.IsBooked = true;
        _db.Appointments.Add(appointment);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The filtered unique index on SlotId blocks two active bookings
            // for the same slot when two requests arrive at the same time.
            throw new ConflictException("This slot was just booked by someone else.");
        }

        return new AppointmentDto(
            appointment.Id, slot.Id, slot.ConsultantId, slot.Consultant.FullName, clientId,
            slot.StartUtc, slot.EndUtc, appointment.Status, appointment.Notes, appointment.CreatedAtUtc);
    }

    public async Task<AppointmentDto> GetByIdAsync(Guid appointmentId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var dto = await _db.Appointments.AsNoTracking()
            .Where(a => a.Id == appointmentId)
            .Select(ToDto)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(Appointment), appointmentId);

        if (!isAdmin && dto.ClientId != userId)
            throw new ForbiddenException("You can only view your own appointments.");

        return dto;
    }

    public async Task<PagedResult<AppointmentDto>> GetForClientAsync(
        Guid clientId, AppointmentStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _db.Appointments.AsNoTracking().Where(a => a.ClientId == clientId);

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await ToPagedAsync(query.OrderByDescending(a => a.Slot.StartUtc), page, pageSize, ct);
    }

    public async Task<PagedResult<AppointmentDto>> GetAllAsync(
        Guid? consultantId, DateTime? fromUtc, DateTime? toUtc, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _db.Appointments.AsNoTracking().AsQueryable();

        if (consultantId.HasValue)
            query = query.Where(a => a.Slot.ConsultantId == consultantId.Value);
        if (fromUtc.HasValue)
            query = query.Where(a => a.Slot.StartUtc >= fromUtc.Value);
        if (toUtc.HasValue)
            query = query.Where(a => a.Slot.StartUtc < toUtc.Value);

        return await ToPagedAsync(query.OrderBy(a => a.Slot.StartUtc), page, pageSize, ct);
    }

    public async Task CancelAsync(Guid appointmentId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var appointment = await _db.Appointments
            .Include(a => a.Slot)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, ct)
            ?? throw new NotFoundException(nameof(Appointment), appointmentId);

        if (!isAdmin && appointment.ClientId != userId)
            throw new ForbiddenException("You can only cancel your own appointments.");
        if (appointment.Status != AppointmentStatus.Booked)
            throw new ConflictException("Only booked appointments can be cancelled.");

        var now = _clock.UtcNow;
        if (!isAdmin && appointment.Slot.StartUtc - now < MinCancellationNotice)
            throw new ValidationException(
                $"Appointments can only be cancelled at least {MinCancellationNotice.TotalHours} hours before they start.");

        appointment.Cancel(now);
        await _db.SaveChangesAsync(ct);
    }

    private static async Task<PagedResult<AppointmentDto>> ToPagedAsync(
        IQueryable<Appointment> query, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDto)
            .ToListAsync(ct);

        return new PagedResult<AppointmentDto>(items, page, pageSize, total);
    }
}
