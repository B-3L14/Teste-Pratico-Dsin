using Teste_Pratico.DTOs.BusinessHours;

namespace Teste_Pratico.Interfaces.IServices
{
    public interface IBusinessHourService
    {
        Task<IEnumerable<BusinessHourResponse>> GetAllAsync();
        Task<BusinessHourResponse> CreateAsync(CreateBusinessHourRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}
