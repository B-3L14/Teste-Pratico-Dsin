using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Domain.Entities
{
    public class AppointmentItem
    {
        public Guid Id { get; set; }
        public Guid AppointmentId { get; set; }
        public Appointment Appointment { get; set; } = null!;
        public Guid TreatmentId { get; set; }
        public Treatment Treatment { get; set; } = null!;
        public ItemStatus Status { get; set; }
        public decimal PriceSnapshot { get; set; }
        public int DurationSnapshot { get; set; }
    }
}
