using AppointmentBooking.Application.Common.Exceptions;
using AppointmentBooking.Application.Common.Interfaces;
using AppointmentBooking.Domain.Entities;
using AppointmentBooking.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AppointmentBooking.Application.Auth;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

public sealed class AuthService : IAuthService
{
    private const int MinPasswordLength = 8;

    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _tokens;
    private readonly IDateTimeProvider _clock;

    public AuthService(IApplicationDbContext db, IPasswordHasher hasher, IJwtTokenGenerator tokens, IDateTimeProvider clock)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _clock = clock;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ValidationException("Full name is required.");
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            throw new ValidationException("A valid email is required.");
        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < MinPasswordLength)
            throw new ValidationException($"Password must be at least {MinPasswordLength} characters.");

        var email = NormalizeEmail(request.Email);

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("An account with this email already exists.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = _hasher.Hash(request.Password),
            Role = UserRole.Client,
            CreatedAtUtc = _clock.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return _tokens.Generate(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = NormalizeEmail(request.Email ?? string.Empty);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        // Same message for both cases so the API does not reveal which emails exist.
        if (user is null || !_hasher.Verify(user.PasswordHash, request.Password ?? string.Empty))
            throw new UnauthorizedException("Invalid email or password.");

        return _tokens.Generate(user);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
