using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Teste_Pratico.Application.DTOs.BusinessHours;
using Teste_Pratico.Application.Interfaces.IServices;

namespace Teste_Pratico.API.Controllers;

[ApiController]
[Route("api/business-hours")]
public sealed class BusinessHoursController : ControllerBase
{
    private readonly IBusinessHourService _businessHourService;

    public BusinessHoursController(IBusinessHourService businessHourService)
    {
        _businessHourService = businessHourService;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<BusinessHourResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<BusinessHourResponse>>> GetAll()
    {
        return Ok(await _businessHourService.GetAllAsync());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ProducesResponseType(typeof(BusinessHourResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BusinessHourResponse>> Create(CreateBusinessHourRequest request)
    {
        var created = await _businessHourService.CreateAsync(request);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await _businessHourService.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
