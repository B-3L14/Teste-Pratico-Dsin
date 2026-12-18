using Teste_Pratico.Domain.Entities;

namespace Teste_Pratico.Domain.IRepositories
{
    public interface IBusinessHourRepository : IRepository<BusinessHour>
    {
        Task<IEnumerable<BusinessHour>> GetAllOrderedAsync();
        Task<IEnumerable<BusinessHour>> GetByDayOfWeekAsync(DayOfWeek dayOfWeek);
    }
}
