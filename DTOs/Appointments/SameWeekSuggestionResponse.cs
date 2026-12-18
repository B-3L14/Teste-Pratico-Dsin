namespace Teste_Pratico.DTOs.Appointments;

public record SameWeekSuggestionResponse(
    bool HasAppointmentInWeek,
    Guid? FirstAppointmentId,
    DateTime? SuggestedServiceDate,
    string Message);
