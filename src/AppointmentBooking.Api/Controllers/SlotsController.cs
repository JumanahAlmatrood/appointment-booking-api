using AppointmentBooking.Application.Slots;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentBooking.Api.Controllers;

[ApiController]
[Route("api/consultants/{consultantId:guid}/slots")]
public class SlotsController : ControllerBase
{
    private readonly ISlotService _slots;

    public SlotsController(ISlotService slots) => _slots = slots;

    /// <summary>Returns the consultant's free slots, optionally within a date range (UTC).</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<SlotDto>>> GetAvailable(
        Guid consultantId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct) =>
        Ok(await _slots.GetAvailableAsync(consultantId, fromUtc, toUtc, ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SlotDto>> Create(Guid consultantId, CreateSlotRequest request, CancellationToken ct)
    {
        var slot = await _slots.CreateAsync(consultantId, request, ct);
        return Created($"/api/consultants/{consultantId}/slots", slot);
    }
}
