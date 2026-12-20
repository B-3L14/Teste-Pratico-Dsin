using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Teste_Pratico.Application.DTOs.Appointments;
using Teste_Pratico.Application.Interfaces.IServices;
using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.API.Controllers;

[ApiController]
[Route("api/appointments")]
[Authorize]
public sealed class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AppointmentResponse>> Create(CreateAppointmentRequest request)
    {
        if (!TryGetCurrentUserId(out var clientId))
        {
            return Unauthorized();
        }

        var appointment = await _appointmentService.CreateAsync(clientId, request);
        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, appointment);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentResponse>> GetById(Guid id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment is null)
        {
            return NotFound();
        }

        if (!User.IsInRole(nameof(Role.Admin))
            && (!TryGetCurrentUserId(out var clientId) || appointment.ClientId != clientId))
        {
            return NotFound();
        }

        return Ok(appointment);
    }

    [HttpGet("mine")]
    [ProducesResponseType(typeof(IEnumerable<AppointmentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AppointmentResponse>>> GetMyHistory(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
    {
        if (!TryGetCurrentUserId(out var clientId))
        {
            return Unauthorized();
        }

        return Ok(await _appointmentService.GetClientHistoryAsync(clientId, startDate, endDate));
    }

    [HttpGet("same-week-suggestion")]
    [ProducesResponseType(typeof(SameWeekSuggestionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SameWeekSuggestionResponse>> GetSameWeekSuggestion([FromQuery] DateTime serviceDate)
    {
        if (!TryGetCurrentUserId(out var clientId))
        {
            return Unauthorized();
        }

        return Ok(await _appointmentService.GetSameWeekSuggestionAsync(clientId, serviceDate));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentResponse>> Update(Guid id, UpdateAppointmentRequest request)
    {
        AppointmentResponse? appointment;
        if (User.IsInRole(nameof(Role.Admin)))
        {
            appointment = await _appointmentService.UpdateAsAdminAsync(id, request);
        }
        else
        {
            if (!TryGetCurrentUserId(out var clientId))
            {
                return Unauthorized();
            }

            appointment = await _appointmentService.UpdateAsClientAsync(clientId, id, request);
        }

        return appointment is null ? NotFound() : Ok(appointment);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid id)
    {
        if (User.IsInRole(nameof(Role.Admin)))
        {
            await _appointmentService.CancelAsAdminAsync(id);
        }
        else
        {
            if (!TryGetCurrentUserId(out var clientId))
            {
                return Unauthorized();
            }

            await _appointmentService.CancelAsClientAsync(clientId, id);
        }

        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("all")]
    [ProducesResponseType(typeof(IEnumerable<AppointmentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AppointmentResponse>>> GetAllForAdmin(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] AppointmentStatus? status = null)
    {
        return Ok(await _appointmentService.GetAllForAdminAsync(startDate, endDate, status));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentResponse>> Confirm(Guid id)
    {
        var appointment = await _appointmentService.ConfirmAsync(id);
        return appointment is null ? NotFound() : Ok(appointment);
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("items/{itemId:guid}/status")]
    [ProducesResponseType(typeof(AppointmentItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentItemResponse>> UpdateItemStatus(
        Guid itemId,
        UpdateAppointmentItemStatusRequest request)
    {
        var item = await _appointmentService.UpdateItemStatusAsync(itemId, request);
        return item is null ? NotFound() : Ok(item);
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userIdClaim, out userId);
    }
}
