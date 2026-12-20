using Microsoft.EntityFrameworkCore;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.Enums;
using Teste_Pratico.Domain.IRepositories;
using Teste_Pratico.Infrastructure.Data;

namespace Teste_Pratico.Infrastructure.Repositories
{
    public class AppointmentRepository : Repository<Appointment>, IAppointmentRepository
    {
        public AppointmentRepository(Context context) : base(context)
        {
        }

        public async Task<Appointment?> GetDetailsByIdAsync(Guid id)
        {
            return await _context.Appointments
                .Include(a => a.User)
                .Include(a => a.AppointmentItems)
                .ThenInclude(ai => ai.Treatment)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<IEnumerable<Appointment>> GetByClientAndDateRangeAsync(
            Guid clientId,
            DateTime startDate,
            DateTime endDate)
        {
            return await _context.Appointments
                .Include(a => a.User)
                .Include(a => a.AppointmentItems)
                .ThenInclude(ai => ai.Treatment)
                .Where(a => a.UserId == clientId && a.ServiceDate >= startDate && a.ServiceDate <= endDate)
                .OrderBy(a => a.ServiceDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetActiveByClientInWeekAsync(
            Guid clientId,
            DateTime weekStart,
            DateTime weekEnd)
        {
            return await _context.Appointments
                .Include(a => a.User)
                .Include(a => a.AppointmentItems)
                    .ThenInclude(ai => ai.Treatment)
                .Where(a => a.UserId == clientId
                    && a.ServiceDate >= weekStart
                    && a.ServiceDate <= weekEnd
                    && a.Status != AppointmentStatus.Cancelled)
                .OrderBy(a => a.ServiceDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetAllForAdminAsync(
            DateTime? startDate = null,
            DateTime? endDate = null,
            AppointmentStatus? status = null)
        {
            var query = _context.Appointments
                .Include(a => a.User)
                .Include(a => a.AppointmentItems)
                    .ThenInclude(ai => ai.Treatment)
                .AsQueryable();

            if (startDate.HasValue)
            {
                query = query.Where(a => a.ServiceDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(a => a.ServiceDate <= endDate.Value);
            }

            if (status.HasValue)
            {
                query = query.Where(a => a.Status == status.Value);
            }

            return await query
                .OrderBy(a => a.ServiceDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Appointment>> GetByWeekAsync(
            DateTime weekStart,
            DateTime weekEnd)
        {
            return await _context.Appointments
                .Include(a => a.User)
                .Include(a => a.AppointmentItems)
                .ThenInclude(ai => ai.Treatment)
                .Where(a => a.ServiceDate >= weekStart && a.ServiceDate <= weekEnd)
                .OrderBy(a => a.ServiceDate)
                .ToListAsync();
        }

        public async Task<bool> HasScheduleConflictAsync(
            DateTime startDate,
            DateTime endDate,
            Guid? excludedAppointmentId = null)
        {
            var candidates = await _context.Appointments
                .Include(a => a.AppointmentItems)
                .Where(a => a.Status != AppointmentStatus.Cancelled
                    && a.ServiceDate <= endDate)
                .ToListAsync();

            return candidates
                .Where(a => !excludedAppointmentId.HasValue || a.Id != excludedAppointmentId.Value)
                .Any(a =>
                {
                    var duration = a.AppointmentItems
                        .Where(ai => ai.Status != ItemStatus.Cancelled)
                        .Sum(ai => ai.DurationSnapshot);
                    var candidateEnd = duration > 0
                        ? a.ServiceDate.AddMinutes(duration)
                        : a.ServiceDate;

                    return a.ServiceDate < endDate && candidateEnd > startDate;
                });
        }
    }
}
