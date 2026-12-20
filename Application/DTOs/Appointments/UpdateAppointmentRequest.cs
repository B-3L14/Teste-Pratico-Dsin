using System.ComponentModel.DataAnnotations;

namespace Teste_Pratico.Application.DTOs.Appointments;

public record UpdateAppointmentRequest(
    DateTime ServiceDate,
    [Required, MinLength(1)] IReadOnlyCollection<Guid> TreatmentIds);
