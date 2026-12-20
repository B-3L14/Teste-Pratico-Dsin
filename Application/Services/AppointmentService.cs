using Teste_Pratico.Application.DTOs.Appointments;
using Teste_Pratico.Application.Interfaces.IServices;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.Enums;
using Teste_Pratico.Domain.IRepositories;

namespace Teste_Pratico.Application.Services;

public sealed class AppointmentService : IAppointmentService
{
    private static readonly TimeSpan ClientChangeCutoff = TimeSpan.FromDays(2);
    private static readonly TimeZoneInfo SalonTimeZone = ResolveSalonTimeZone();
    private readonly IAppointmentRepository _appointments;
    private readonly IAppointmentItemRepository _appointmentItems;
    private readonly ITreatmentRepository _treatments;
    private readonly IUserRepository _users;
    private readonly IBusinessHourRepository _businessHours;

    public AppointmentService(
        IAppointmentRepository appointments,
        IAppointmentItemRepository appointmentItems,
        ITreatmentRepository treatments,
        IUserRepository users,
        IBusinessHourRepository businessHours)
    {
        _appointments = appointments;
        _appointmentItems = appointmentItems;
        _treatments = treatments;
        _users = users;
        _businessHours = businessHours;
    }

    public async Task<AppointmentResponse?> GetByIdAsync(Guid appointmentId)
    {
        var appointment = await _appointments.GetDetailsByIdAsync(appointmentId);
        return appointment is null ? null : ToResponse(appointment, DateTime.UtcNow);
    }

    public async Task<AppointmentResponse> CreateAsync(Guid clientId, CreateAppointmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await _users.GetByIdAsync(clientId)
            ?? throw new KeyNotFoundException("O cliente autenticado não foi encontrado.");
        var serviceDate = NormalizeUtc(request.ServiceDate);
        EnsureFuture(serviceDate);
        var items = await CreateItemsFromTreatmentsAsync(request.TreatmentIds);
        await EnsureWithinBusinessHoursAsync(serviceDate, items);
        await EnsureNoScheduleConflictAsync(serviceDate, items);

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            ServiceDate = serviceDate,
            CreatedAt = DateTime.UtcNow,
            Status = AppointmentStatus.Pending,
            AppointmentItems = items
        };

        await _appointments.CreateAsync(appointment);
        await _appointments.SaveChangesAsync();
        return ToResponse(appointment, DateTime.UtcNow);
    }

    public async Task<SameWeekSuggestionResponse> GetSameWeekSuggestionAsync(Guid clientId, DateTime serviceDate)
    {
        var (weekStart, weekEnd) = WeekDateRange.From(NormalizeUtc(serviceDate));
        var existing = (await _appointments.GetActiveByClientInWeekAsync(clientId, weekStart, weekEnd))
            .OrderBy(appointment => appointment.ServiceDate)
            .FirstOrDefault();

        return existing is null
            ? new SameWeekSuggestionResponse(
                false,
                null,
                null,
                "Não há outro agendamento ativo nesta semana.")
            : new SameWeekSuggestionResponse(
                true,
                existing.Id,
                existing.ServiceDate,
                $"Você já tem um agendamento nesta semana. Deseja unificar os serviços na data de {existing.ServiceDate:dd/MM/yyyy HH:mm}?");
    }

    public async Task<AppointmentResponse?> UpdateAsClientAsync(
        Guid clientId,
        Guid appointmentId,
        UpdateAppointmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var appointment = await _appointments.GetDetailsByIdAsync(appointmentId);
        if (appointment is null)
        {
            return null;
        }

        EnsureClientOwnsAppointment(appointment, clientId);
        EnsureClientCanChange(appointment);
        EnsureAppointmentCanChange(appointment);
        await ReplaceAppointmentAsync(appointment, request, enforceBusinessHours: true);
        return ToResponse(appointment, DateTime.UtcNow);
    }

    public async Task<AppointmentResponse?> UpdateAsAdminAsync(Guid appointmentId, UpdateAppointmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var appointment = await _appointments.GetDetailsByIdAsync(appointmentId);
        if (appointment is null)
        {
            return null;
        }

        EnsureAppointmentCanChange(appointment);
        await ReplaceAppointmentAsync(appointment, request, enforceBusinessHours: false);
        return ToResponse(appointment, DateTime.UtcNow);
    }

    public async Task CancelAsClientAsync(Guid clientId, Guid appointmentId)
    {
        var appointment = await _appointments.GetDetailsByIdAsync(appointmentId)
            ?? throw new KeyNotFoundException("Agendamento não encontrado.");

        EnsureClientOwnsAppointment(appointment, clientId);
        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            return;
        }

        EnsureClientCanChange(appointment);
        EnsureAppointmentCanCancel(appointment);
        CancelAppointment(appointment);
        await _appointments.UpdateAsync(appointment);
        await _appointments.SaveChangesAsync();
    }

    public async Task CancelAsAdminAsync(Guid appointmentId)
    {
        var appointment = await _appointments.GetDetailsByIdAsync(appointmentId)
            ?? throw new KeyNotFoundException("Agendamento não encontrado.");

        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            return;
        }

        EnsureAppointmentCanCancel(appointment);
        CancelAppointment(appointment);
        await _appointments.UpdateAsync(appointment);
        await _appointments.SaveChangesAsync();
    }

    public async Task<IEnumerable<AppointmentResponse>> GetClientHistoryAsync(
        Guid clientId,
        DateTime startDate,
        DateTime endDate)
    {
        var start = NormalizeUtc(startDate);
        var end = NormalizeUtc(endDate);
        if (end < start)
        {
            throw new ArgumentException("A data final deve ser igual ou posterior à data inicial.", nameof(endDate));
        }

        var appointments = await _appointments.GetByClientAndDateRangeAsync(clientId, start, end);
        var now = DateTime.UtcNow;
        return appointments.Select(appointment => ToResponse(appointment, now)).ToList();
    }

    public async Task<IEnumerable<AppointmentResponse>> GetAllForAdminAsync(
        DateTime? startDate = null,
        DateTime? endDate = null,
        AppointmentStatus? status = null)
    {
        if (startDate.HasValue && endDate.HasValue && endDate.Value < startDate.Value)
        {
            throw new ArgumentException("A data final deve ser igual ou posterior à data inicial.", nameof(endDate));
        }

        var appointments = await _appointments.GetAllForAdminAsync(
            startDate.HasValue ? NormalizeUtc(startDate.Value) : null,
            endDate.HasValue ? NormalizeUtc(endDate.Value) : null,
            status);
        var now = DateTime.UtcNow;
        return appointments.Select(appointment => ToResponse(appointment, now)).ToList();
    }

    public async Task<AppointmentResponse?> ConfirmAsync(Guid appointmentId)
    {
        var appointment = await _appointments.GetDetailsByIdAsync(appointmentId);
        if (appointment is null)
        {
            return null;
        }

        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            throw new InvalidOperationException("Não é possível confirmar um agendamento cancelado.");
        }

        if (appointment.Status == AppointmentStatus.Completed)
        {
            throw new InvalidOperationException("Um agendamento concluído não pode ser confirmado novamente.");
        }

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            var duration = GetActiveDuration(appointment.AppointmentItems);
            if (duration <= 0)
            {
                throw new InvalidOperationException("O agendamento não possui serviços ativos para confirmar.");
            }

            var endDate = NormalizeUtc(appointment.ServiceDate).AddMinutes(duration);
            if (await _appointments.HasScheduleConflictAsync(
                NormalizeUtc(appointment.ServiceDate), endDate, appointment.Id))
            {
                throw new InvalidOperationException("Este horário conflita com outro agendamento ativo.");
            }

            appointment.Status = AppointmentStatus.Confirmed;
            await _appointments.UpdateAsync(appointment);
            await _appointments.SaveChangesAsync();
        }

        return ToResponse(appointment, DateTime.UtcNow);
    }

    public async Task<AppointmentItemResponse?> UpdateItemStatusAsync(
        Guid appointmentItemId,
        UpdateAppointmentItemStatusRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!Enum.IsDefined(request.Status))
        {
            throw new ArgumentOutOfRangeException(nameof(request), "O status informado não é válido.");
        }

        var item = await _appointmentItems.GetDetailsByIdAsync(appointmentItemId);
        if (item is null)
        {
            return null;
        }

        var appointment = await _appointments.GetDetailsByIdAsync(item.AppointmentId)
            ?? throw new InvalidOperationException("O agendamento associado ao serviço não foi encontrado.");
        var trackedItem = appointment.AppointmentItems.FirstOrDefault(existing => existing.Id == item.Id)
            ?? throw new InvalidOperationException("O serviço não pertence à coleção do agendamento associado.");
        if (appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.Completed)
        {
            throw new InvalidOperationException("Não é possível alterar serviços de um agendamento concluído ou cancelado.");
        }

        trackedItem.Status = request.Status;
        UpdateOverallStatusWhenItemsAreFinal(appointment);
        await _appointments.SaveChangesAsync();

        return ToItemResponse(trackedItem);
    }

    private async Task ReplaceAppointmentAsync(
        Appointment appointment,
        UpdateAppointmentRequest request,
        bool enforceBusinessHours)
    {
        var serviceDate = NormalizeUtc(request.ServiceDate);
        EnsureFuture(serviceDate);
        var newItems = await CreateItemsFromTreatmentsAsync(request.TreatmentIds);
        if (enforceBusinessHours)
        {
            await EnsureWithinBusinessHoursAsync(serviceDate, newItems);
        }

        await EnsureNoScheduleConflictAsync(serviceDate, newItems, appointment.Id);

        foreach (var existingItem in appointment.AppointmentItems.ToList())
        {
            await _appointmentItems.DeleteAsync(existingItem);
        }

        appointment.AppointmentItems.Clear();
        appointment.ServiceDate = serviceDate;

        foreach (var item in newItems)
        {
            item.AppointmentId = appointment.Id;
            await _appointmentItems.CreateAsync(item);
            appointment.AppointmentItems.Add(item);
        }

        await _appointments.SaveChangesAsync();
    }

    private async Task<List<AppointmentItem>> CreateItemsFromTreatmentsAsync(IReadOnlyCollection<Guid>? treatmentIds)
    {
        if (treatmentIds is null || treatmentIds.Count == 0)
        {
            throw new ArgumentException("Selecione ao menos um tratamento.", nameof(treatmentIds));
        }

        var distinctIds = treatmentIds.Distinct().ToArray();
        if (distinctIds.Length != treatmentIds.Count)
        {
            throw new ArgumentException("A lista não pode conter tratamentos duplicados.", nameof(treatmentIds));
        }

        var treatments = (await _treatments.GetByIdsAsync(distinctIds)).ToList();
        if (treatments.Count != distinctIds.Length)
        {
            throw new ArgumentException("Um ou mais tratamentos não foram encontrados.", nameof(treatmentIds));
        }

        if (treatments.Any(treatment => !treatment.IsActive))
        {
            throw new InvalidOperationException("Não é possível agendar tratamentos inativos.");
        }

        return treatments.Select(treatment => new AppointmentItem
        {
            Id = Guid.NewGuid(),
            TreatmentId = treatment.Id,
            Treatment = treatment,
            Status = ItemStatus.Scheduled,
            PriceSnapshot = treatment.Price,
            DurationSnapshot = treatment.Duration
        }).ToList();
    }

    private async Task EnsureNoScheduleConflictAsync(
        DateTime serviceDate,
        IReadOnlyCollection<AppointmentItem> items,
        Guid? excludedAppointmentId = null)
    {
        var duration = GetActiveDuration(items);
        if (duration <= 0)
        {
            throw new InvalidOperationException("A duração total do agendamento deve ser maior que zero.");
        }

        DateTime endDate;
        try
        {
            endDate = serviceDate.AddMinutes(duration);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidOperationException("A data e a duração ultrapassam o limite suportado.", exception);
        }

        if (await _appointments.HasScheduleConflictAsync(serviceDate, endDate, excludedAppointmentId))
        {
            throw new InvalidOperationException("O horário solicitado conflita com outro agendamento ativo.");
        }
    }

    private async Task EnsureWithinBusinessHoursAsync(
        DateTime serviceDateUtc,
        IReadOnlyCollection<AppointmentItem> items)
    {
        var duration = GetActiveDuration(items);
        if (duration <= 0)
        {
            throw new InvalidOperationException("A duração total do agendamento deve ser maior que zero.");
        }

        DateTime endDateUtc;
        try
        {
            endDateUtc = serviceDateUtc.AddMinutes(duration);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidOperationException("A data e a duração ultrapassam o limite suportado.", exception);
        }

        var localStart = TimeZoneInfo.ConvertTimeFromUtc(serviceDateUtc, SalonTimeZone);
        var localEnd = TimeZoneInfo.ConvertTimeFromUtc(endDateUtc, SalonTimeZone);

        if (localStart.Date != localEnd.Date)
        {
            throw new InvalidOperationException("O agendamento deve começar e terminar no mesmo dia, dentro do horário de funcionamento do salão.");
        }

        var slots = (await _businessHours.GetByDayOfWeekAsync(localStart.DayOfWeek)).ToList();
        if (slots.Count == 0)
        {
            throw new InvalidOperationException("O salão não funciona no dia da semana selecionado.");
        }

        var startTime = TimeOnly.FromDateTime(localStart);
        var endTime = TimeOnly.FromDateTime(localEnd);
        var fitsInSlot = slots.Any(slot => slot.StartTime <= startTime && endTime <= slot.EndTime);

        if (!fitsInSlot)
        {
            var formattedSlots = string.Join(", ", slots.Select(slot => $"{slot.StartTime:HH:mm}–{slot.EndTime:HH:mm}"));
            throw new InvalidOperationException(
                $"O horário escolhido (duração total de {duration} min) está fora do expediente do salão neste dia ({formattedSlots}).");
        }
    }

    private static TimeZoneInfo ResolveSalonTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
        }
    }

    private static int GetActiveDuration(IEnumerable<AppointmentItem> items)
    {
        var duration = items
            .Where(item => item.Status != ItemStatus.Cancelled)
            .Sum(item => (long)item.DurationSnapshot);
        if (duration > int.MaxValue)
        {
            throw new InvalidOperationException("A duração total dos serviços excede o limite suportado.");
        }

        return (int)duration;
    }

    private static void EnsureFuture(DateTime serviceDate)
    {
        if (serviceDate <= DateTime.UtcNow)
        {
            throw new ArgumentException("A data do agendamento deve estar no futuro.", nameof(serviceDate));
        }
    }

    private static void EnsureClientOwnsAppointment(Appointment appointment, Guid clientId)
    {
        if (appointment.UserId != clientId)
        {
            throw new UnauthorizedAccessException("Você não tem permissão para alterar este agendamento.");
        }
    }

    private static void EnsureClientCanChange(Appointment appointment)
    {
        if (NormalizeUtc(appointment.ServiceDate) - DateTime.UtcNow < ClientChangeCutoff)
        {
            throw new InvalidOperationException("Alterações e cancelamentos devem ser feitos com pelo menos 2 dias de antecedência. Entre em contato por telefone para solicitar uma mudança.");
        }
    }

    private static void EnsureAppointmentCanChange(Appointment appointment)
    {
        if (appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.Completed)
        {
            throw new InvalidOperationException("Agendamentos cancelados ou concluídos não podem ser alterados.");
        }
    }

    private static void EnsureAppointmentCanCancel(Appointment appointment)
    {
        if (appointment.Status == AppointmentStatus.Completed)
        {
            throw new InvalidOperationException("Um agendamento concluído não pode ser cancelado.");
        }
    }

    private static void CancelAppointment(Appointment appointment)
    {
        appointment.Status = AppointmentStatus.Cancelled;
        foreach (var item in appointment.AppointmentItems.Where(item => item.Status != ItemStatus.Completed))
        {
            item.Status = ItemStatus.Cancelled;
        }
    }

    private static void UpdateOverallStatusWhenItemsAreFinal(Appointment appointment)
    {
        if (appointment.AppointmentItems.Count == 0 || appointment.AppointmentItems.Any(item =>
            item.Status is not (ItemStatus.Completed or ItemStatus.Cancelled)))
        {
            return;
        }

        appointment.Status = appointment.AppointmentItems.All(item => item.Status == ItemStatus.Cancelled)
            ? AppointmentStatus.Cancelled
            : AppointmentStatus.Completed;
    }

    private static AppointmentResponse ToResponse(Appointment appointment, DateTime now)
    {
        var items = appointment.AppointmentItems.Select(ToItemResponse).ToList();
        var activeItems = appointment.AppointmentItems
            .Where(item => item.Status != ItemStatus.Cancelled)
            .ToList();
        var duration = activeItems.Sum(item => (long)item.DurationSnapshot);

        return new AppointmentResponse(
            appointment.Id,
            NormalizeUtc(appointment.ServiceDate),
            NormalizeUtc(appointment.CreatedAt),
            appointment.Status,
            appointment.UserId,
            appointment.User.Name,
            appointment.User.Phone,
            items,
            activeItems.Sum(item => item.PriceSnapshot),
            duration > int.MaxValue ? int.MaxValue : (int)duration,
            appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed
                && NormalizeUtc(appointment.ServiceDate) - now >= ClientChangeCutoff);
    }

    private static AppointmentItemResponse ToItemResponse(AppointmentItem item) => new(
        item.Id,
        item.TreatmentId,
        item.Treatment.BeautyTreatment,
        item.Status,
        item.PriceSnapshot,
        item.DurationSnapshot);

    private static DateTime NormalizeUtc(DateTime dateTime) => dateTime.Kind switch
    {
        DateTimeKind.Utc => dateTime,
        DateTimeKind.Local => dateTime.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
    };
}
