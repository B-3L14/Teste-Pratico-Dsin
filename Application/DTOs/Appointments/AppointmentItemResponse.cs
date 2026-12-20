using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Application.DTOs.Appointments;

public record AppointmentItemResponse(
    Guid Id,
    Guid TreatmentId,
    string TreatmentName,
    ItemStatus Status,
    decimal PriceSnapshot,
    int DurationSnapshot);
