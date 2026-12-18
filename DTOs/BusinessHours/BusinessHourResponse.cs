namespace Teste_Pratico.DTOs.BusinessHours;

public record BusinessHourResponse(
    Guid Id,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime);
