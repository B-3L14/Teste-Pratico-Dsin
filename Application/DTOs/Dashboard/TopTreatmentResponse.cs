namespace Teste_Pratico.Application.DTOs.Dashboard;

public record TopTreatmentResponse(
    Guid TreatmentId,
    string TreatmentName,
    int RequestedCount,
    decimal Revenue);
