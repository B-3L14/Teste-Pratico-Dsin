using Teste_Pratico.Application.DTOs.Treatments;

namespace Teste_Pratico.Application.Interfaces.IServices;

public interface ITreatmentService
{
    Task<IEnumerable<TreatmentResponse>> GetActiveAsync();
    Task<IEnumerable<TreatmentResponse>> GetAllAsync();
    Task<TreatmentResponse?> GetByIdAsync(Guid id);
    Task<TreatmentResponse> CreateAsync(CreateTreatmentRequest request);
    Task<TreatmentResponse?> UpdateAsync(Guid id, UpdateTreatmentRequest request);
}
