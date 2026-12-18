using Teste_Pratico.DTOs.Dashboard;

namespace Teste_Pratico.Interfaces.IServices;

public interface IDashboardService
{
    Task<WeeklyDashboardResponse> GetWeeklyMetricsAsync(DateTime referenceDate);
}
