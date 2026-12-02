using AppointmentBooking.Application.Auth;
using AppointmentBooking.Application.Common.Exceptions;
using AppointmentBooking.Infrastructure.Authentication;
using Microsoft.Extensions.Options;

namespace AppointmentBooking.Tests;

public class AuthServiceTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        var clock = new FakeClock(new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
        var settings = Options.Create(new JwtSettings
        {
            Issuer = "test",
            Audience = "test",
            SecretKey = "test-secret-key-that-is-long-enough-123456",
            ExpiryMinutes = 30
        });
        _service = new AuthService(_db.Context, new PasswordHasher(), new JwtTokenGenerator(settings, clock), clock);
    }

    [Fact]
    public async Task Register_ThenLogin_ReturnsToken()
    {
        await _service.RegisterAsync(new RegisterRequest("Jumanah", "Jumanah@Test.local", "Strong#Pass1"));

        var login = await _service.LoginAsync(new LoginRequest("jumanah@test.local", "Strong#Pass1"));

        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.Equal("Client", login.Role);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ThrowsConflict()
    {
        await _service.RegisterAsync(new RegisterRequest("A", "dup@test.local", "Strong#Pass1"));

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.RegisterAsync(new RegisterRequest("B", "DUP@test.local", "Strong#Pass1")));
    }

    [Fact]
    public async Task Register_ShortPassword_ThrowsValidation()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.RegisterAsync(new RegisterRequest("A", "a@test.local", "short")));
    }

    [Fact]
    public async Task Login_WrongPassword_ThrowsUnauthorized()
    {
        await _service.RegisterAsync(new RegisterRequest("A", "user@test.local", "Strong#Pass1"));

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _service.LoginAsync(new LoginRequest("user@test.local", "Wrong#Pass1")));
    }

    public void Dispose() => _db.Dispose();
}
