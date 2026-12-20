using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Domain.Entities

{
    public class Appointment
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; } 
        public User User { get; set; } = null!;
        public ICollection<AppointmentItem> AppointmentItems { get; set; } = new List<AppointmentItem>();
        public DateTime ServiceDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public AppointmentStatus Status { get; set; }


    }
}
