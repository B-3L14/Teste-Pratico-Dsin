using Moq;
using Teste_Pratico.Application.Services;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.Enums;
using Teste_Pratico.Domain.IRepositories;
using Teste_Pratico.Application.DTOs.Appointments;

namespace Teste_Pratico.Tests;

public class AppointmentServiceTests
{
    private readonly Mock<IAppointmentRepository> _appointmentsMock = new();
    private readonly Mock<IAppointmentItemRepository> _appointmentItemsMock = new();
    private readonly Mock<ITreatmentRepository> _treatmentsMock = new();
    private readonly Mock<IUserRepository> _usersMock = new();
    private readonly Mock<IBusinessHourRepository> _businessHoursMock = new();
    private readonly AppointmentService _sut;

    public AppointmentServiceTests()
    {
        // Por padrão, libera expediente amplo para os cenários existentes focados em outras regras
        _businessHoursMock
            .Setup(r => r.GetByDayOfWeekAsync(It.IsAny<DayOfWeek>()))
            .ReturnsAsync((DayOfWeek day) =>
            [
                new BusinessHour
                {
                    Id = Guid.NewGuid(),
                    DayOfWeek = day,
                    StartTime = new TimeOnly(0, 0),
                    EndTime = new TimeOnly(23, 59)
                }
            ]);

        _sut = new AppointmentService(
            _appointmentsMock.Object,
            _appointmentItemsMock.Object,
            _treatmentsMock.Object,
            _usersMock.Object,
            _businessHoursMock.Object);
    }

    [Fact]
    public async Task CreateAsync_WithValidMultipleTreatments_CreatesPendingAppointmentWithSnapshotsAndTotals()
    {
        var client = CreateUser();
        var corte = CreateTreatment("Corte", 80m, 60);
        var escova = CreateTreatment("Escova", 60m, 45);
        var serviceDate = DateTime.UtcNow.Date.AddDays(4).AddHours(13);
        var request = new CreateAppointmentRequest(serviceDate, [corte.Id, escova.Id]);

        Appointment? createdAppointment = null;

        _usersMock.Setup(r => r.GetByIdAsync(client.Id)).ReturnsAsync(client);
        _treatmentsMock
            .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync([corte, escova]);
        _appointmentsMock
            .Setup(r => r.HasScheduleConflictAsync(
                serviceDate,
                serviceDate.AddMinutes(105),
                null))
            .ReturnsAsync(false);
        _appointmentsMock
            .Setup(r => r.CreateAsync(It.IsAny<Appointment>()))
            .Callback<Appointment>(a => createdAppointment = a)
            .ReturnsAsync((Appointment a) => a);

        var response = await _sut.CreateAsync(client.Id, request);

        Assert.NotNull(createdAppointment);
        Assert.Equal(AppointmentStatus.Pending, createdAppointment!.Status);
        Assert.Equal(2, createdAppointment.AppointmentItems.Count);

        var corteItem = Assert.Single(createdAppointment.AppointmentItems, i => i.TreatmentId == corte.Id);
        Assert.Equal(80m, corteItem.PriceSnapshot);
        Assert.Equal(60, corteItem.DurationSnapshot);
        Assert.Equal(ItemStatus.Scheduled, corteItem.Status);

        var escovaItem = Assert.Single(createdAppointment.AppointmentItems, i => i.TreatmentId == escova.Id);
        Assert.Equal(60m, escovaItem.PriceSnapshot);
        Assert.Equal(45, escovaItem.DurationSnapshot);
        Assert.Equal(ItemStatus.Scheduled, escovaItem.Status);

        Assert.Equal(AppointmentStatus.Pending, response.Status);
        Assert.Equal(140m, response.TotalPrice);
        Assert.Equal(105, response.TotalDuration);
        Assert.Equal(2, response.Items.Count);
        _appointmentsMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Once);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithPastServiceDate_ThrowsArgumentException()
    {
        var client = CreateUser();
        var treatment = CreateTreatment("Corte", 80m, 60);
        var request = new CreateAppointmentRequest(DateTime.UtcNow.AddHours(-2), [treatment.Id]);

        _usersMock.Setup(r => r.GetByIdAsync(client.Id)).ReturnsAsync(client);

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(client.Id, request));
        _appointmentsMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenScheduleConflicts_ThrowsInvalidOperationException()
    {
        var client = CreateUser();
        var treatment = CreateTreatment("Coloração", 250m, 150);
        var serviceDate = DateTime.UtcNow.Date.AddDays(3).AddHours(13);
        var request = new CreateAppointmentRequest(serviceDate, [treatment.Id]);

        _usersMock.Setup(r => r.GetByIdAsync(client.Id)).ReturnsAsync(client);
        _treatmentsMock
            .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync([treatment]);
        _appointmentsMock
            .Setup(r => r.HasScheduleConflictAsync(
                serviceDate,
                serviceDate.AddMinutes(150),
                null))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(client.Id, request));
        _appointmentsMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WithInactiveTreatment_ThrowsInvalidOperationException()
    {
        var client = CreateUser();
        var activeTreatment = CreateTreatment("Corte", 80m, 60, isActive: true);
        var inactiveTreatment = CreateTreatment("Permanente", 180m, 120, isActive: false);
        var request = new CreateAppointmentRequest(
            DateTime.UtcNow.AddDays(3),
            [activeTreatment.Id, inactiveTreatment.Id]);

        _usersMock.Setup(r => r.GetByIdAsync(client.Id)).ReturnsAsync(client);
        _treatmentsMock
            .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync([activeTreatment, inactiveTreatment]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(client.Id, request));
        _appointmentsMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    [Fact]
    public async Task GetSameWeekSuggestionAsync_WhenActiveAppointmentsExistInSameWeek_ReturnsFirstAppointmentSuggestion()
    {
        var client = CreateUser();
        var firstDate = new DateTime(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
        var secondDate = new DateTime(2026, 12, 24, 15, 0, 0, DateTimeKind.Utc);
        var requestedDate = new DateTime(2026, 12, 25, 14, 0, 0, DateTimeKind.Utc);

        var firstAppointment = CreateAppointment(client, firstDate, AppointmentStatus.Confirmed);
        var secondAppointment = CreateAppointment(client, secondDate, AppointmentStatus.Pending);

        _appointmentsMock
            .Setup(r => r.GetActiveByClientInWeekAsync(
                client.Id,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>()))
            .ReturnsAsync([secondAppointment, firstAppointment]);

        var suggestion = await _sut.GetSameWeekSuggestionAsync(client.Id, requestedDate);

        Assert.True(suggestion.HasAppointmentInWeek);
        Assert.Equal(firstAppointment.Id, suggestion.FirstAppointmentId);
        Assert.Equal(firstDate, suggestion.SuggestedServiceDate);
    }

    [Fact]
    public async Task GetSameWeekSuggestionAsync_WhenNoActiveAppointmentInWeek_ReturnsNoSuggestion()
    {
        var clientId = Guid.NewGuid();
        var requestedDate = new DateTime(2026, 12, 25, 14, 0, 0, DateTimeKind.Utc);

        _appointmentsMock
            .Setup(r => r.GetActiveByClientInWeekAsync(
                clientId,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>()))
            .ReturnsAsync([]);

        var suggestion = await _sut.GetSameWeekSuggestionAsync(clientId, requestedDate);

        Assert.False(suggestion.HasAppointmentInWeek);
        Assert.Null(suggestion.FirstAppointmentId);
        Assert.Null(suggestion.SuggestedServiceDate);
    }

    [Fact]
    public async Task UpdateAsClientAsync_WithLessThanTwoDaysNotice_ThrowsInvalidOperationExceptionGuidingPhoneContact()
    {
        var client = CreateUser();
        var treatment = CreateTreatment("Corte", 80m, 60);
        var appointment = CreateAppointment(client, DateTime.UtcNow.AddHours(36), AppointmentStatus.Confirmed, treatment);
        var request = new UpdateAppointmentRequest(DateTime.UtcNow.AddDays(5), [treatment.Id]);

        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.UpdateAsClientAsync(client.Id, appointment.Id, request));

        Assert.Contains("telefone", exception.Message, StringComparison.OrdinalIgnoreCase);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task UpdateAsClientAsync_WithTwoOrMoreDaysNotice_UpdatesDateAndServices()
    {
        var client = CreateUser();
        var oldTreatment = CreateTreatment("Corte", 80m, 60);
        var newTreatment = CreateTreatment("Hidratação", 120m, 90);
        var appointment = CreateAppointment(client, DateTime.UtcNow.AddDays(3), AppointmentStatus.Pending, oldTreatment);
        var newDate = DateTime.UtcNow.Date.AddDays(6).AddHours(13);
        var request = new UpdateAppointmentRequest(newDate, [newTreatment.Id]);

        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);
        _treatmentsMock
            .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync([newTreatment]);
        _appointmentsMock
            .Setup(r => r.HasScheduleConflictAsync(newDate, newDate.AddMinutes(90), appointment.Id))
            .ReturnsAsync(false);
        _appointmentItemsMock
            .Setup(r => r.CreateAsync(It.IsAny<AppointmentItem>()))
            .ReturnsAsync((AppointmentItem item) => item);

        var response = await _sut.UpdateAsClientAsync(client.Id, appointment.Id, request);

        Assert.NotNull(response);
        Assert.Equal(newDate, response!.ServiceDate);
        Assert.Equal(120m, response.TotalPrice);
        Assert.Equal(90, response.TotalDuration);
        var item = Assert.Single(response.Items);
        Assert.Equal(newTreatment.Id, item.TreatmentId);
        _appointmentItemsMock.Verify(r => r.DeleteAsync(It.IsAny<AppointmentItem>()), Times.Once);
        _appointmentItemsMock.Verify(r => r.CreateAsync(It.IsAny<AppointmentItem>()), Times.Once);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateAsClientAsync_WhenClientDoesNotOwnAppointment_ThrowsUnauthorizedAccessException()
    {
        var owner = CreateUser();
        var anotherClientId = Guid.NewGuid();
        var treatment = CreateTreatment("Corte", 80m, 60);
        var appointment = CreateAppointment(owner, DateTime.UtcNow.AddDays(5), AppointmentStatus.Pending, treatment);
        var request = new UpdateAppointmentRequest(DateTime.UtcNow.AddDays(6), [treatment.Id]);

        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.UpdateAsClientAsync(anotherClientId, appointment.Id, request));
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task UpdateAsAdminAsync_WithLessThanTwoDaysNotice_UpdatesNormally()
    {
        var client = CreateUser();
        var oldTreatment = CreateTreatment("Escova", 60m, 45);
        var newTreatment = CreateTreatment("Manicure", 40m, 45);
        var appointment = CreateAppointment(client, DateTime.UtcNow.AddHours(12), AppointmentStatus.Confirmed, oldTreatment);
        var newDate = DateTime.UtcNow.AddHours(30);
        var request = new UpdateAppointmentRequest(newDate, [newTreatment.Id]);

        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);
        _treatmentsMock
            .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync([newTreatment]);
        _appointmentsMock
            .Setup(r => r.HasScheduleConflictAsync(newDate, newDate.AddMinutes(45), appointment.Id))
            .ReturnsAsync(false);
        _appointmentItemsMock
            .Setup(r => r.CreateAsync(It.IsAny<AppointmentItem>()))
            .ReturnsAsync((AppointmentItem item) => item);

        var response = await _sut.UpdateAsAdminAsync(appointment.Id, request);

        Assert.NotNull(response);
        Assert.Equal(newDate, response!.ServiceDate);
        Assert.Equal(40m, response.TotalPrice);
        Assert.Single(response.Items, i => i.TreatmentId == newTreatment.Id);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CancelAsClientAsync_WithLessThanTwoDaysNotice_ThrowsInvalidOperationException()
    {
        var client = CreateUser();
        var treatment = CreateTreatment("Corte", 80m, 60);
        var appointment = CreateAppointment(client, DateTime.UtcNow.AddHours(24), AppointmentStatus.Pending, treatment);

        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.CancelAsClientAsync(client.Id, appointment.Id));

        Assert.Contains("telefone", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ConfirmAsync_WhenAppointmentIsPending_ChangesStatusToConfirmed()
    {
        var client = CreateUser();
        var treatment = CreateTreatment("Corte", 80m, 60);
        var serviceDate = DateTime.UtcNow.Date.AddDays(3).AddHours(13);
        var appointment = CreateAppointment(client, serviceDate, AppointmentStatus.Pending, treatment);

        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);
        _appointmentsMock
            .Setup(r => r.HasScheduleConflictAsync(serviceDate, serviceDate.AddMinutes(60), appointment.Id))
            .ReturnsAsync(false);

        var response = await _sut.ConfirmAsync(appointment.Id);

        Assert.NotNull(response);
        Assert.Equal(AppointmentStatus.Confirmed, response!.Status);
        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
        _appointmentsMock.Verify(r => r.UpdateAsync(appointment), Times.Once);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateItemStatusAsync_WhenLastItemBecomesCompleted_MarksAppointmentAsCompleted()
    {
        var client = CreateUser();
        var corte = CreateTreatment("Corte", 80m, 60);
        var escova = CreateTreatment("Escova", 60m, 45);
        var appointment = CreateAppointment(client, DateTime.UtcNow.AddDays(1), AppointmentStatus.Confirmed, corte, escova);
        var items = appointment.AppointmentItems.ToList();
        items[0].Status = ItemStatus.Completed;
        items[1].Status = ItemStatus.InProgress;

        _appointmentItemsMock.Setup(r => r.GetDetailsByIdAsync(items[1].Id)).ReturnsAsync(items[1]);
        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);

        var response = await _sut.UpdateItemStatusAsync(
            items[1].Id,
            new UpdateAppointmentItemStatusRequest(ItemStatus.Completed));

        Assert.NotNull(response);
        Assert.Equal(ItemStatus.Completed, response!.Status);
        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateItemStatusAsync_WhenAllItemsBecomeCancelled_MarksAppointmentAsCancelled()
    {
        var client = CreateUser();
        var corte = CreateTreatment("Corte", 80m, 60);
        var escova = CreateTreatment("Escova", 60m, 45);
        var appointment = CreateAppointment(client, DateTime.UtcNow.AddDays(1), AppointmentStatus.Confirmed, corte, escova);
        var items = appointment.AppointmentItems.ToList();
        items[0].Status = ItemStatus.Cancelled;
        items[1].Status = ItemStatus.Scheduled;

        _appointmentItemsMock.Setup(r => r.GetDetailsByIdAsync(items[1].Id)).ReturnsAsync(items[1]);
        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);

        var response = await _sut.UpdateItemStatusAsync(
            items[1].Id,
            new UpdateAppointmentItemStatusRequest(ItemStatus.Cancelled));

        Assert.NotNull(response);
        Assert.Equal(ItemStatus.Cancelled, response!.Status);
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_OnClosedDay_ThrowsInvalidOperationException()
    {
        var client = CreateUser();
        var treatment = CreateTreatment("Corte", 80m, 60);
        // 13:00 UTC = 10:00 horário de Brasília (UTC-3) em uma data futura
        var serviceDateUtc = NextDayOfWeekUtc(DayOfWeek.Sunday, 13, 0);
        var request = new CreateAppointmentRequest(serviceDateUtc, [treatment.Id]);

        _usersMock.Setup(r => r.GetByIdAsync(client.Id)).ReturnsAsync(client);
        _treatmentsMock
            .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync([treatment]);
        _businessHoursMock
            .Setup(r => r.GetByDayOfWeekAsync(DayOfWeek.Sunday))
            .ReturnsAsync([]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(client.Id, request));
        _appointmentsMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenServiceExceedsShiftEndTime_ThrowsInvalidOperationException()
    {
        var client = CreateUser();
        var treatment = CreateTreatment("Corte", 80m, 60);
        // 14:30 UTC = 11:30 horário de Brasília (UTC-3); duração de 60min terminaria às 12:30, após o turno 08:00-12:00
        var serviceDateUtc = NextDayOfWeekUtc(DayOfWeek.Tuesday, 14, 30);
        var request = new CreateAppointmentRequest(serviceDateUtc, [treatment.Id]);

        _usersMock.Setup(r => r.GetByIdAsync(client.Id)).ReturnsAsync(client);
        _treatmentsMock
            .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync([treatment]);
        _businessHoursMock
            .Setup(r => r.GetByDayOfWeekAsync(DayOfWeek.Tuesday))
            .ReturnsAsync(
            [
                new BusinessHour
                {
                    Id = Guid.NewGuid(),
                    DayOfWeek = DayOfWeek.Tuesday,
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(12, 0)
                },
                new BusinessHour
                {
                    Id = Guid.NewGuid(),
                    DayOfWeek = DayOfWeek.Tuesday,
                    StartTime = new TimeOnly(13, 30),
                    EndTime = new TimeOnly(19, 0)
                }
            ]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(client.Id, request));
        _appointmentsMock.Verify(r => r.CreateAsync(It.IsAny<Appointment>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsAdminAsync_OutsideBusinessHours_AllowsSchedulingByPhone()
    {
        var client = CreateUser();
        var treatment = CreateTreatment("Escova", 60m, 45);
        var appointment = CreateAppointment(client, DateTime.UtcNow.AddDays(1), AppointmentStatus.Confirmed, treatment);
        var sundayDateUtc = NextDayOfWeekUtc(DayOfWeek.Sunday, 13, 0);
        var request = new UpdateAppointmentRequest(sundayDateUtc, [treatment.Id]);

        _appointmentsMock.Setup(r => r.GetDetailsByIdAsync(appointment.Id)).ReturnsAsync(appointment);
        _treatmentsMock
            .Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync([treatment]);
        _businessHoursMock
            .Setup(r => r.GetByDayOfWeekAsync(DayOfWeek.Sunday))
            .ReturnsAsync([]);
        _appointmentsMock
            .Setup(r => r.HasScheduleConflictAsync(sundayDateUtc, sundayDateUtc.AddMinutes(45), appointment.Id))
            .ReturnsAsync(false);
        _appointmentItemsMock
            .Setup(r => r.CreateAsync(It.IsAny<AppointmentItem>()))
            .ReturnsAsync((AppointmentItem item) => item);

        var response = await _sut.UpdateAsAdminAsync(appointment.Id, request);

        Assert.NotNull(response);
        Assert.Equal(sundayDateUtc, response!.ServiceDate);
        _appointmentsMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    private static DateTime NextDayOfWeekUtc(DayOfWeek targetDay, int hourUtc, int minuteUtc)
    {
        var date = DateTime.UtcNow.Date.AddDays(7);
        while (date.DayOfWeek != targetDay)
        {
            date = date.AddDays(1);
        }

        return new DateTime(date.Year, date.Month, date.Day, hourUtc, minuteUtc, 0, DateTimeKind.Utc);
    }

    private static User CreateUser() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Maria Silva",
        Email = "maria@example.com",
        Phone = "14999990000",
        HashedPassword = "hashed-password",
        CreatedAt = DateTime.UtcNow,
        Role = Role.Customer
    };

    private static Treatment CreateTreatment(string name, decimal price, int duration, bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        BeautyTreatment = name,
        Description = $"Descrição de {name}",
        Price = price,
        Duration = duration,
        IsActive = isActive
    };

    private static Appointment CreateAppointment(
        User user,
        DateTime serviceDate,
        AppointmentStatus status,
        params Treatment[] treatments)
    {
        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            ServiceDate = serviceDate,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            Status = status,
            AppointmentItems = new List<AppointmentItem>()
        };

        foreach (var treatment in treatments)
        {
            appointment.AppointmentItems.Add(new AppointmentItem
            {
                Id = Guid.NewGuid(),
                AppointmentId = appointment.Id,
                Appointment = appointment,
                TreatmentId = treatment.Id,
                Treatment = treatment,
                Status = ItemStatus.Scheduled,
                PriceSnapshot = treatment.Price,
                DurationSnapshot = treatment.Duration
            });
        }

        return appointment;
    }
}
