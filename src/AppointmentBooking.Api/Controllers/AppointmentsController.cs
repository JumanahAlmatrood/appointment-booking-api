using AppointmentBooking.Api.Extensions;
using AppointmentBooking.Application.Appointments;
using AppointmentBooking.Application.Common.Models;
using AppointmentBooking.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentBooking.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsController(IAppointmentService appointments) => _appointments = appointments;

    /// <summary>Books a free slot for the signed-in user.</summary>
    [HttpPost]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentDto>> Book(BookAppointmentRequest request, CancellationToken ct)
    {
        var appointment = await _appointments.BookAsync(User.GetUserId(), request, ct);
        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, appointment);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AppointmentDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _appointments.GetByIdAsync(id, User.GetUserId(), User.IsAdmin(), ct));

    /// <summary>Lists the signed-in user's appointments, newest first.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<PagedResult<AppointmentDto>>> GetMine(
        [FromQuery] AppointmentStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default) =>
        Ok(await _appointments.GetForClientAsync(User.GetUserId(), status, page, pageSize, ct));

    /// <summary>Admin view of all appointments with filters.</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PagedResult<AppointmentDto>>> GetAll(
        [FromQuery] Guid? consultantId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default) =>
        Ok(await _appointments.GetAllAsync(consultantId, fromUtc, toUtc, page, pageSize, ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _appointments.CancelAsync(id, User.GetUserId(), User.IsAdmin(), ct);
        return NoContent();
    }
}
