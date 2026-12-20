using Teste_Pratico.Application.DTOs.Dashboard;
using Teste_Pratico.Application.Interfaces.IServices;
using Teste_Pratico.Domain.Enums;
using Teste_Pratico.Domain.IRepositories;

namespace Teste_Pratico.Application.Services;

public sealed class DashboardService : IDashboardService
{
    private readonly IAppointmentRepository _appointments;

    public DashboardService(IAppointmentRepository appointments)
    {
        _appointments = appointments;
    }

    public async Task<WeeklyDashboardResponse> GetWeeklyMetricsAsync(DateTime referenceDate)
    {
        var (weekStart, weekEnd) = WeekDateRange.From(referenceDate);
        var appointments = (await _appointments.GetByWeekAsync(weekStart, weekEnd)).ToList();
        var total = appointments.Count;
        var pending = appointments.Count(a => a.Status == AppointmentStatus.Pending);
        var confirmed = appointments.Count(a => a.Status == AppointmentStatus.Confirmed);
        var completed = appointments.Count(a => a.Status == AppointmentStatus.Completed);
        var cancelled = appointments.Count(a => a.Status == AppointmentStatus.Cancelled);
        var eligibleForCompletion = total - cancelled;
        var completionRate = eligibleForCompletion == 0
            ? 0m
            : Math.Round(completed * 100m / eligibleForCompletion, 2);

        var items = appointments
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .SelectMany(a => a.AppointmentItems)
            .Where(item => item.Status != ItemStatus.Cancelled)
            .ToList();
        var realizedRevenue = items
            .Where(item => item.Status == ItemStatus.Completed)
            .Sum(item => item.PriceSnapshot);
        var expectedRevenue = items
            .Where(item => item.Status is ItemStatus.Scheduled or ItemStatus.InProgress)
            .Sum(item => item.PriceSnapshot);

        var topTreatments = items
            .GroupBy(item => new { item.TreatmentId, item.Treatment.BeautyTreatment })
            .Select(group => new TopTreatmentResponse(
                group.Key.TreatmentId,
                group.Key.BeautyTreatment,
                group.Count(),
                group.Where(item => item.Status == ItemStatus.Completed).Sum(item => item.PriceSnapshot)))
            .OrderByDescending(treatment => treatment.RequestedCount)
            .ThenByDescending(treatment => treatment.Revenue)
            .ThenBy(treatment => treatment.TreatmentName)
            .Take(5)
            .ToList();

        return new WeeklyDashboardResponse(
            weekStart,
            weekEnd,
            total,
            pending,
            confirmed,
            completed,
            cancelled,
            completionRate,
            realizedRevenue,
            expectedRevenue,
            topTreatments);
    }
}
