using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.IRepositories;
using Teste_Pratico.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Teste_Pratico.Infrastructure.Repositories
{
    public class TreatmentRepository : Repository<Treatment>, ITreatmentRepository
    {
        public TreatmentRepository(Context context) : base(context)
        {
        }

        public async Task<IEnumerable<Treatment>> GetAllActiveAsync()
        {
            return await _context.Treatments.Where(t => t.IsActive).ToListAsync();
        }

        public async Task<IEnumerable<Treatment>> GetByIdsAsync(IEnumerable<Guid> ids)
        {
            return await _context.Treatments.Where(t => ids.Contains(t.Id)).ToListAsync();
        }
    }
}
