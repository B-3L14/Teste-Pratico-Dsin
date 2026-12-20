using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Domain.IRepositories
{
    public interface IAppointmentRepository : IRepository<Appointment>
    {
        Task<Appointment?> GetDetailsByIdAsync(Guid id);

        Task<IEnumerable<Appointment>> GetByClientAndDateRangeAsync(
            Guid clientId,
            DateTime startDate,
            DateTime endDate);

        Task<IEnumerable<Appointment>> GetActiveByClientInWeekAsync(
            Guid clientId,
            DateTime weekStart,
            DateTime weekEnd);

        Task<IEnumerable<Appointment>> GetAllForAdminAsync(
            DateTime? startDate = null,
            DateTime? endDate = null,
            AppointmentStatus? status = null);

        Task<IEnumerable<Appointment>> GetByWeekAsync(
            DateTime weekStart,
            DateTime weekEnd);

        Task<bool> HasScheduleConflictAsync(
            DateTime startDate,
            DateTime endDate,
            Guid? excludedAppointmentId = null);
    }
}
