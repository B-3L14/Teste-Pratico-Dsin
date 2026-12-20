using Teste_Pratico.Application.DTOs.Dashboard;

namespace Teste_Pratico.Application.Interfaces.IServices;

public interface IDashboardService
{
    Task<WeeklyDashboardResponse> GetWeeklyMetricsAsync(DateTime referenceDate);
}
