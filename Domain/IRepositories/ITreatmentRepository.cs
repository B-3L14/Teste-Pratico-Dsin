using Teste_Pratico.Domain.Entities;

namespace Teste_Pratico.Domain.IRepositories
{
    public interface ITreatmentRepository : IRepository<Treatment>
    {
        Task<IEnumerable<Treatment>> GetAllActiveAsync();
        Task<IEnumerable<Treatment>> GetByIdsAsync(IEnumerable<Guid> ids);
    }
}
