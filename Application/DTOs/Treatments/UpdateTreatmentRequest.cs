using System.ComponentModel.DataAnnotations;

namespace Teste_Pratico.Application.DTOs.Treatments;

public record UpdateTreatmentRequest(
    [Required, MinLength(2)] string BeautyTreatment,
    string? Description,
    [Range(typeof(decimal), "0.01", "99999999.99", ParseLimitsInInvariantCulture = true)] decimal Price,
    [Range(1, int.MaxValue)] int Duration,
    bool IsActive);
