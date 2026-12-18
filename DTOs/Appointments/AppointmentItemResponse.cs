using Teste_Pratico.Enums;

namespace Teste_Pratico.DTOs.Appointments;

public record AppointmentItemResponse(
    Guid Id,
    Guid TreatmentId,
    string TreatmentName,
    ItemStatus Status,
    decimal PriceSnapshot,
    int DurationSnapshot);
