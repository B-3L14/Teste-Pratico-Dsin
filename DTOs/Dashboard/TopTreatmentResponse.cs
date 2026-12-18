namespace Teste_Pratico.DTOs.Dashboard;

public record TopTreatmentResponse(
    Guid TreatmentId,
    string TreatmentName,
    int RequestedCount,
    decimal Revenue);
