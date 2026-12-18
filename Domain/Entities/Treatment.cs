using System.ComponentModel.DataAnnotations.Schema;

namespace Teste_Pratico.Domain.Entities
{
    public class Treatment
    {
        public Guid Id { get; set; }
        public required string BeautyTreatment { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Duration { get; set; }
        public bool IsActive { get; set; } = true;

        [NotMapped]
        public TimeSpan NotMappedDuration
        {
            get => TimeSpan.FromMinutes(Duration);
            set => Duration = (int)value.TotalMinutes;
        }



    }

    
}
