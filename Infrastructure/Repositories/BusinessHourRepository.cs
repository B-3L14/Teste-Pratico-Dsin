using Microsoft.EntityFrameworkCore;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.IRepositories;
using Teste_Pratico.Infrastructure.Data;

namespace Teste_Pratico.Infrastructure.Repositories
{
    public class BusinessHourRepository : Repository<BusinessHour>, IBusinessHourRepository
    {
        public BusinessHourRepository(Context context) : base(context)
        {
        }

        public async Task<IEnumerable<BusinessHour>> GetAllOrderedAsync()
        {
            return await _context.BusinessHours
                .OrderBy(bh => bh.DayOfWeek)
                .ThenBy(bh => bh.StartTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<BusinessHour>> GetByDayOfWeekAsync(DayOfWeek dayOfWeek)
        {
            return await _context.BusinessHours
                .Where(bh => bh.DayOfWeek == dayOfWeek)
                .OrderBy(bh => bh.StartTime)
                .ToListAsync();
        }
    }
}
