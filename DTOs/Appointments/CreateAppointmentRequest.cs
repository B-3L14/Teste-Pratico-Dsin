using System.ComponentModel.DataAnnotations;

namespace Teste_Pratico.DTOs.Appointments;

public record CreateAppointmentRequest(
    DateTime ServiceDate,
    [Required, MinLength(1)] IReadOnlyCollection<Guid> TreatmentIds);
