using System.ComponentModel.DataAnnotations;

namespace Teste_Pratico.Application.DTOs.BusinessHours;

public record CreateBusinessHourRequest(
    [EnumDataType(typeof(DayOfWeek))] DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime);
