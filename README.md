# Appointment Booking API

A REST API for booking appointments with consultants, built with **ASP.NET Core 8**, **Entity Framework Core** and **Clean Architecture**.

Clients sign up, browse consultants, see their free time slots and book or cancel appointments. Admins manage consultants and their availability.

[![CI](https://github.com/JumanahAlmatrood/appointment-booking-api/actions/workflows/ci.yml/badge.svg)](https://github.com/JumanahAlmatrood/appointment-booking-api/actions/workflows/ci.yml)

## Tech stack

| Area | Used |
|---|---|
| Framework | .NET 8, ASP.NET Core Web API, C# 12 |
| Data | Entity Framework Core 8, LINQ, SQL Server (Docker) or SQLite (local) |
| Security | JWT bearer authentication, role-based authorization, PBKDF2 password hashing, rate limiting |
| Quality | xUnit tests on a real in-memory SQLite database, GitHub Actions CI |
| Delivery | Docker, Docker Compose, Swagger / OpenAPI |

## Architecture

```
src/
├── AppointmentBooking.Domain          Entities and enums. No dependencies.
├── AppointmentBooking.Application     Use cases (services), DTOs, interfaces, business rules.
├── AppointmentBooking.Infrastructure  EF Core DbContext, entity configurations, JWT, password hashing.
└── AppointmentBooking.Api             Controllers, authentication setup, error handling, Swagger.
tests/
└── AppointmentBooking.Tests           Unit tests for the booking, slot and auth rules.
```

Dependencies point inward: `Api → Infrastructure → Application → Domain`. The Application layer depends only on interfaces (`IApplicationDbContext`, `IPasswordHasher`, `IJwtTokenGenerator`, `IDateTimeProvider`), and Infrastructure implements them. This keeps the business rules independent of the database and framework, and lets the tests swap in a fake clock.

## Business rules

- A slot can have only **one active booking**. This is checked in the service and also enforced by a **filtered unique index** on `Appointments.SlotId` (`WHERE Status = Booked`), so two requests arriving at the same moment cannot both succeed.
- Cancelling an appointment releases its slot so someone else can book it. Cancelled appointments are kept for history.
- Clients can cancel only their own appointments, and at least **2 hours** before they start. Admins can cancel any appointment.
- Slots for the same consultant cannot overlap, must start in the future and can be at most 4 hours long.
- Deleting a consultant is a **soft delete** (`IsActive = false`) so past appointments stay valid.
- Errors are returned as **RFC 7807 ProblemDetails** with the right status code (400, 401, 403, 404, 409).

## Endpoints

| Method | Route | Access |
|---|---|---|
| POST | `/api/auth/register` | Public (rate limited) |
| POST | `/api/auth/login` | Public (rate limited) |
| GET | `/api/consultants?search=&specialty=&page=&pageSize=` | Public |
| GET | `/api/consultants/{id}` | Public |
| POST / PUT / DELETE | `/api/consultants/{id}` | Admin |
| GET | `/api/consultants/{id}/slots?fromUtc=&toUtc=` | Public |
| POST | `/api/consultants/{id}/slots` | Admin |
| POST | `/api/appointments` | Signed-in user |
| GET | `/api/appointments/me?status=&page=&pageSize=` | Signed-in user |
| GET | `/api/appointments/{id}` | Owner or Admin |
| POST | `/api/appointments/{id}/cancel` | Owner or Admin |
| GET | `/api/appointments?consultantId=&fromUtc=&toUtc=` | Admin |
| GET | `/health` | Public |

## Running locally

**Option 1: .NET SDK + SQLite (no setup)**

```bash
dotnet run --project src/AppointmentBooking.Api
```

Open `http://localhost:5080/swagger`. The database is created on first run with three demo consultants and their slots.

Demo admin (Development only): `admin@demo.local` / `Admin@12345`

**Option 2: Docker Compose + SQL Server**

```bash
docker compose up --build
```

Open `http://localhost:8080/swagger`.

**Run the tests**

```bash
dotnet test
```

## Try it

1. `POST /api/auth/register` with a name, email and password, and copy the `accessToken`.
2. Click **Authorize** in Swagger and paste the token.
3. `GET /api/consultants`, pick a consultant, then `GET /api/consultants/{id}/slots`.
4. `POST /api/appointments` with a `slotId`.
5. `GET /api/appointments/me` to see the booking, or `POST /api/appointments/{id}/cancel`.

## Configuration

| Key | Description |
|---|---|
| `Database:Provider` | `Sqlite` (default) or `SqlServer` |
| `ConnectionStrings:Default` | Database connection string |
| `Jwt:SecretKey` | Signing key, at least 32 characters. Set it with an environment variable or user secrets outside Development. |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes` | Token settings |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Creates the first admin account on startup if set |

## Next steps

- EF Core migrations instead of `EnsureCreated`
- Refresh tokens
- Email reminders before an appointment
- Integration tests with `WebApplicationFactory`
