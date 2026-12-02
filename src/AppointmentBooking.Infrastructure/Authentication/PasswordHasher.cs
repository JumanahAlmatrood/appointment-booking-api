using AppointmentBooking.Application.Common.Interfaces;
using AppointmentBooking.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace AppointmentBooking.Infrastructure.Authentication;

/// <summary>
/// Wraps ASP.NET Core Identity's hasher (PBKDF2 with a random salt per password).
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();
    private static readonly User HashContext = new();

    public string Hash(string password) => _inner.HashPassword(HashContext, password);

    public bool Verify(string passwordHash, string password) =>
        _inner.VerifyHashedPassword(HashContext, passwordHash, password) != PasswordVerificationResult.Failed;
}
