namespace Teste_Pratico.Application.DTOs.BusinessHours;

public record BusinessHourResponse(
    Guid Id,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime);
