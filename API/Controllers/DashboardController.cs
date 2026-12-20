using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Teste_Pratico.Application.DTOs.Dashboard;
using Teste_Pratico.Application.Interfaces.IServices;

namespace Teste_Pratico.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Admin")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("weekly")]
    [ProducesResponseType(typeof(WeeklyDashboardResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<WeeklyDashboardResponse>> GetWeekly([FromQuery] DateTime? referenceDate = null)
    {
        return Ok(await _dashboardService.GetWeeklyMetricsAsync(referenceDate ?? DateTime.UtcNow));
    }
}
