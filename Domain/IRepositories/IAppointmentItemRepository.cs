using Teste_Pratico.Domain.Entities;

namespace Teste_Pratico.Domain.IRepositories
{
    public interface IAppointmentItemRepository : IRepository<AppointmentItem>
    {
        Task<AppointmentItem?> GetDetailsByIdAsync(Guid id);

        Task<IEnumerable<AppointmentItem>> GetByAppointmentIdAsync(Guid appointmentId);
    }
}
