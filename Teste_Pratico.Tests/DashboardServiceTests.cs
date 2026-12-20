using Moq;
using Teste_Pratico.Application.Services;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.Enums;
using Teste_Pratico.Domain.IRepositories;

namespace Teste_Pratico.Tests;

public class DashboardServiceTests
{
    private readonly Mock<IAppointmentRepository> _appointmentsMock = new();
    private readonly DashboardService _sut;

    public DashboardServiceTests()
    {
        _sut = new DashboardService(_appointmentsMock.Object);
    }

    [Fact]
    public async Task GetWeeklyMetricsAsync_WithVariedAppointmentsAndItems_CalculatesStatusCountsRevenuesRateAndTopTreatments()
    {
        var referenceDate = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        var corte = CreateTreatment("Corte", 80m, 60);
        var escova = CreateTreatment("Escova", 60m, 45);
        var manicure = CreateTreatment("Manicure", 40m, 45);
        var pedicure = CreateTreatment("Pedicure", 45m, 50);
        var coloracao = CreateTreatment("Coloração", 250m, 150);

        var completedAppointment = CreateAppointment(
            AppointmentStatus.Completed,
            (corte, ItemStatus.Completed, 100m), // snapshot difere do preço atual para validar uso de PriceSnapshot
            (escova, ItemStatus.Completed, 60m));

        var confirmedAppointment = CreateAppointment(
            AppointmentStatus.Confirmed,
            (corte, ItemStatus.InProgress, 80m),
            (manicure, ItemStatus.Scheduled, 40m));

        var pendingAppointment = CreateAppointment(
            AppointmentStatus.Pending,
            (corte, ItemStatus.Scheduled, 90m),
            (pedicure, ItemStatus.Cancelled, 45m));

        var cancelledAppointment = CreateAppointment(
            AppointmentStatus.Cancelled,
            (coloracao, ItemStatus.Cancelled, 250m));

        _appointmentsMock
            .Setup(r => r.GetByWeekAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([completedAppointment, confirmedAppointment, pendingAppointment, cancelledAppointment]);

        var metrics = await _sut.GetWeeklyMetricsAsync(referenceDate);

        Assert.Equal(4, metrics.TotalAppointments);
        Assert.Equal(1, metrics.PendingAppointments);
        Assert.Equal(1, metrics.ConfirmedAppointments);
        Assert.Equal(1, metrics.CompletedAppointments);
        Assert.Equal(1, metrics.CancelledAppointments);

        // 1 concluído de 3 não cancelados = 33.33%
        Assert.Equal(33.33m, metrics.CompletionRate);

        // RealizedRevenue: apenas itens Completed (100 + 60)
        Assert.Equal(160m, metrics.RealizedRevenue);

        // ExpectedRevenue: itens Scheduled e InProgress de agendamentos ativos (80 + 40 + 90)
        Assert.Equal(210m, metrics.ExpectedRevenue);

        var topList = metrics.TopTreatments.ToList();
        Assert.Equal(3, topList.Count);

        Assert.Equal(corte.Id, topList[0].TreatmentId);
        Assert.Equal("Corte", topList[0].TreatmentName);
        Assert.Equal(3, topList[0].RequestedCount);
        Assert.Equal(100m, topList[0].Revenue);

        Assert.Equal(escova.Id, topList[1].TreatmentId);
        Assert.Equal(1, topList[1].RequestedCount);
        Assert.Equal(60m, topList[1].Revenue);

        Assert.Equal(manicure.Id, topList[2].TreatmentId);
        Assert.Equal(1, topList[2].RequestedCount);
        Assert.Equal(0m, topList[2].Revenue);
    }

    [Fact]
    public async Task GetWeeklyMetricsAsync_WhenWeekHasNoAppointments_ReturnsZeroesWithoutDivisionByZero()
    {
        var referenceDate = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

        _appointmentsMock
            .Setup(r => r.GetByWeekAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([]);

        var metrics = await _sut.GetWeeklyMetricsAsync(referenceDate);

        Assert.Equal(0, metrics.TotalAppointments);
        Assert.Equal(0, metrics.PendingAppointments);
        Assert.Equal(0, metrics.ConfirmedAppointments);
        Assert.Equal(0, metrics.CompletedAppointments);
        Assert.Equal(0, metrics.CancelledAppointments);
        Assert.Equal(0m, metrics.CompletionRate);
        Assert.Equal(0m, metrics.RealizedRevenue);
        Assert.Equal(0m, metrics.ExpectedRevenue);
        Assert.Empty(metrics.TopTreatments);
    }

    private static Treatment CreateTreatment(string name, decimal price, int duration) => new()
    {
        Id = Guid.NewGuid(),
        BeautyTreatment = name,
        Price = price,
        Duration = duration,
        IsActive = true
    };

    private static Appointment CreateAppointment(
        AppointmentStatus status,
        params (Treatment Treatment, ItemStatus Status, decimal PriceSnapshot)[] items)
    {
        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            ServiceDate = new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc),
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            Status = status,
            AppointmentItems = new List<AppointmentItem>()
        };

        foreach (var (treatment, itemStatus, priceSnapshot) in items)
        {
            appointment.AppointmentItems.Add(new AppointmentItem
            {
                Id = Guid.NewGuid(),
                AppointmentId = appointment.Id,
                Appointment = appointment,
                TreatmentId = treatment.Id,
                Treatment = treatment,
                Status = itemStatus,
                PriceSnapshot = priceSnapshot,
                DurationSnapshot = treatment.Duration
            });
        }

        return appointment;
    }
}
