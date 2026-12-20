using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Domain.Entities
{
    public class User
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string Email { get; set; }
        public required string Phone { get; set; }
        public required string HashedPassword { get; set; }
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public DateTime CreatedAt { get; set; }
        public Role Role { get; set; }
    } 
}
