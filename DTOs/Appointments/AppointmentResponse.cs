using Teste_Pratico.Enums;

namespace Teste_Pratico.DTOs.Appointments;

public record AppointmentResponse(
    Guid Id,
    DateTime ServiceDate,
    DateTime CreatedAt,
    AppointmentStatus Status,
    Guid ClientId,
    string ClientName,
    string ClientPhone,
    IReadOnlyCollection<AppointmentItemResponse> Items,
    decimal TotalPrice,
    int TotalDuration,
    bool CanClientEdit);
