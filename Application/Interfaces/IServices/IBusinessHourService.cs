using Teste_Pratico.Application.DTOs.BusinessHours;

namespace Teste_Pratico.Application.Interfaces.IServices
{
    public interface IBusinessHourService
    {
        Task<IEnumerable<BusinessHourResponse>> GetAllAsync();
        Task<BusinessHourResponse> CreateAsync(CreateBusinessHourRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}
