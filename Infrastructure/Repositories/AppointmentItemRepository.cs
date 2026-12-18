using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.IRepositories;
using Teste_Pratico.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Teste_Pratico.Infrastructure.Repositories
{
    public class AppointmentItemRepository : Repository<AppointmentItem>, IAppointmentItemRepository
    {
        public AppointmentItemRepository(Context context) : base(context)
        { 
        }

        public async Task<AppointmentItem?> GetDetailsByIdAsync(Guid id)
        {
            return await _context.AppointmentItems
                .Include(ai => ai.Appointment)
                .Include(ai => ai.Treatment)
                .FirstOrDefaultAsync(ai => ai.Id == id);
        }

        public async Task<IEnumerable<AppointmentItem>> GetByAppointmentIdAsync(Guid appointmentId)
        {
            return await _context.AppointmentItems
                .Where(ai => ai.AppointmentId == appointmentId)
                .Include(ai => ai.Treatment)
                .ToListAsync();
        }


    }
}
