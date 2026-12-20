namespace Teste_Pratico.Application.DTOs.Treatments;

public record TreatmentResponse(
    Guid Id,
    string BeautyTreatment,
    string? Description,
    decimal Price,
    int Duration,
    bool IsActive);
