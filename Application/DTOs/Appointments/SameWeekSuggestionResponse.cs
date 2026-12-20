namespace Teste_Pratico.Application.DTOs.Appointments;

public record SameWeekSuggestionResponse(
    bool HasAppointmentInWeek,
    Guid? FirstAppointmentId,
    DateTime? SuggestedServiceDate,
    string Message);
