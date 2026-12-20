using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Application.DTOs.Appointments;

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
