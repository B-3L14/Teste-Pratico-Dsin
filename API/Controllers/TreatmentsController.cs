using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Teste_Pratico.Application.DTOs.Treatments;
using Teste_Pratico.Application.Interfaces.IServices;

namespace Teste_Pratico.API.Controllers;

[ApiController]
[Route("api/treatments")]
public sealed class TreatmentsController : ControllerBase
{
    private readonly ITreatmentService _treatmentService;

    public TreatmentsController(ITreatmentService treatmentService)
    {
        _treatmentService = treatmentService;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TreatmentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TreatmentResponse>>> GetActive()
    {
        return Ok(await _treatmentService.GetActiveAsync());
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("all")]
    [ProducesResponseType(typeof(IEnumerable<TreatmentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TreatmentResponse>>> GetAll()
    {
        return Ok(await _treatmentService.GetAllAsync());
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TreatmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TreatmentResponse>> GetById(Guid id)
    {
        var treatment = await _treatmentService.GetByIdAsync(id);
        if (treatment is null || (!User.IsInRole("Admin") && !treatment.IsActive))
        {
            return NotFound();
        }

        return Ok(treatment);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ProducesResponseType(typeof(TreatmentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TreatmentResponse>> Create(CreateTreatmentRequest request)
    {
        var treatment = await _treatmentService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = treatment.Id }, treatment);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TreatmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TreatmentResponse>> Update(Guid id, UpdateTreatmentRequest request)
    {
        var treatment = await _treatmentService.UpdateAsync(id, request);
        return treatment is null ? NotFound() : Ok(treatment);
    }
}
