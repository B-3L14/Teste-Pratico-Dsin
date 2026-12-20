using Teste_Pratico.Application.DTOs.Treatments;
using Teste_Pratico.Application.Interfaces.IServices;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.IRepositories;

namespace Teste_Pratico.Application.Services;

public sealed class TreatmentService : ITreatmentService
{
    private readonly ITreatmentRepository _treatments;

    public TreatmentService(ITreatmentRepository treatments)
    {
        _treatments = treatments;
    }

    public async Task<IEnumerable<TreatmentResponse>> GetActiveAsync()
    {
        var treatments = await _treatments.GetAllActiveAsync();
        return treatments.Select(ToResponse).ToList();
    }

    public async Task<IEnumerable<TreatmentResponse>> GetAllAsync()
    {
        var treatments = await _treatments.GetAllAsync();
        return treatments.Select(ToResponse).ToList();
    }

    public async Task<TreatmentResponse?> GetByIdAsync(Guid id)
    {
        var treatment = await _treatments.GetByIdAsync(id);
        return treatment is null ? null : ToResponse(treatment);
    }

    public async Task<TreatmentResponse> CreateAsync(CreateTreatmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateTreatment(request.BeautyTreatment, request.Price, request.Duration);

        var treatment = new Treatment
        {
            BeautyTreatment = request.BeautyTreatment.Trim(),
            Description = NormalizeDescription(request.Description),
            Price = request.Price,
            Duration = request.Duration,
            IsActive = true
        };

        await _treatments.CreateAsync(treatment);
        await _treatments.SaveChangesAsync();
        return ToResponse(treatment);
    }

    public async Task<TreatmentResponse?> UpdateAsync(Guid id, UpdateTreatmentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateTreatment(request.BeautyTreatment, request.Price, request.Duration);

        var treatment = await _treatments.GetByIdAsync(id);
        if (treatment is null)
        {
            return null;
        }

        treatment.BeautyTreatment = request.BeautyTreatment.Trim();
        treatment.Description = NormalizeDescription(request.Description);
        treatment.Price = request.Price;
        treatment.Duration = request.Duration;
        treatment.IsActive = request.IsActive;

        await _treatments.UpdateAsync(treatment);
        await _treatments.SaveChangesAsync();
        return ToResponse(treatment);
    }

    private static void ValidateTreatment(string name, decimal price, int duration)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("O nome do tratamento é obrigatório.", nameof(name));
        }

        if (price <= 0 || price >= 100_000_000m)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "O preço deve ser maior que zero e compatível com a precisão decimal configurada.");
        }

        if (duration <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "A duração deve ser maior que zero minuto.");
        }
    }

    private static string? NormalizeDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    private static TreatmentResponse ToResponse(Treatment treatment) => new(
        treatment.Id,
        treatment.BeautyTreatment,
        treatment.Description,
        treatment.Price,
        treatment.Duration,
        treatment.IsActive);
}
