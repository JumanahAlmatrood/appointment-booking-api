using AppointmentBooking.Application.Common.Exceptions;
using AppointmentBooking.Application.Common.Interfaces;
using AppointmentBooking.Application.Common.Models;
using AppointmentBooking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Application.Consultants;

public interface IConsultantService
{
    Task<PagedResult<ConsultantDto>> SearchAsync(string? search, string? specialty, int page, int pageSize, CancellationToken ct = default);
    Task<ConsultantDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ConsultantDto> CreateAsync(CreateConsultantRequest request, CancellationToken ct = default);
    Task<ConsultantDto> UpdateAsync(Guid id, UpdateConsultantRequest request, CancellationToken ct = default);
    Task DeactivateAsync(Guid id, CancellationToken ct = default);
}

public sealed class ConsultantService : IConsultantService
{
    private readonly IApplicationDbContext _db;

    public ConsultantService(IApplicationDbContext db) => _db = db;

    public async Task<PagedResult<ConsultantDto>> SearchAsync(
        string? search, string? specialty, int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var query = _db.Consultants.AsNoTracking().Where(c => c.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.FullName.Contains(term) || c.Specialty.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var value = specialty.Trim();
            query = query.Where(c => c.Specialty == value);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(c => c.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ConsultantDto(c.Id, c.FullName, c.Specialty, c.Bio, c.IsActive))
            .ToListAsync(ct);

        return new PagedResult<ConsultantDto>(items, page, pageSize, total);
    }

    public async Task<ConsultantDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var consultant = await _db.Consultants.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Consultant), id);

        return ToDto(consultant);
    }

    public async Task<ConsultantDto> CreateAsync(CreateConsultantRequest request, CancellationToken ct = default)
    {
        Validate(request.FullName, request.Specialty);

        var consultant = new Consultant
        {
            FullName = request.FullName.Trim(),
            Specialty = request.Specialty.Trim(),
            Bio = request.Bio?.Trim()
        };

        _db.Consultants.Add(consultant);
        await _db.SaveChangesAsync(ct);

        return ToDto(consultant);
    }

    public async Task<ConsultantDto> UpdateAsync(Guid id, UpdateConsultantRequest request, CancellationToken ct = default)
    {
        Validate(request.FullName, request.Specialty);

        var consultant = await _db.Consultants.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Consultant), id);

        consultant.FullName = request.FullName.Trim();
        consultant.Specialty = request.Specialty.Trim();
        consultant.Bio = request.Bio?.Trim();
        consultant.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return ToDto(consultant);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct = default)
    {
        var consultant = await _db.Consultants.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(nameof(Consultant), id);

        // Soft delete: past appointments keep pointing at a valid consultant.
        consultant.IsActive = false;
        await _db.SaveChangesAsync(ct);
    }

    private static void Validate(string fullName, string specialty)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ValidationException("Full name is required.");
        if (string.IsNullOrWhiteSpace(specialty))
            throw new ValidationException("Specialty is required.");
    }

    private static ConsultantDto ToDto(Consultant c) => new(c.Id, c.FullName, c.Specialty, c.Bio, c.IsActive);
}
