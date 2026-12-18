using Teste_Pratico.Domain.Entities;

namespace Teste_Pratico.Domain.IRepositories
{
    public interface IUserRepository : IRepository<User>
    {
        Task<User?> GetByEmailAsync(string email);
        Task<bool> EmailAlreadyExistsAsync(string email);
    }
}
