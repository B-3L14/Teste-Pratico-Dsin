namespace Teste_Pratico.DTOs.Treatments;

public record TreatmentResponse(
    Guid Id,
    string BeautyTreatment,
    string? Description,
    decimal Price,
    int Duration,
    bool IsActive);
