using AppointmentBooking.Application.Common.Models;
using AppointmentBooking.Application.Consultants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentBooking.Api.Controllers;

[ApiController]
[Route("api/consultants")]
public class ConsultantsController : ControllerBase
{
    private readonly IConsultantService _consultants;

    public ConsultantsController(IConsultantService consultants) => _consultants = consultants;

    /// <summary>Lists active consultants with optional search, specialty filter and paging.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<ConsultantDto>>> Search(
        [FromQuery] string? search, [FromQuery] string? specialty,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default) =>
        Ok(await _consultants.SearchAsync(search, specialty, page, pageSize, ct));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ConsultantDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _consultants.GetByIdAsync(id, ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ConsultantDto>> Create(CreateConsultantRequest request, CancellationToken ct)
    {
        var created = await _consultants.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ConsultantDto>> Update(Guid id, UpdateConsultantRequest request, CancellationToken ct) =>
        Ok(await _consultants.UpdateAsync(id, request, ct));

    /// <summary>Deactivates a consultant (soft delete).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await _consultants.DeactivateAsync(id, ct);
        return NoContent();
    }
}
