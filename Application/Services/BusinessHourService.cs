using Teste_Pratico.Application.DTOs.BusinessHours;
using Teste_Pratico.Application.Interfaces.IServices;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.IRepositories;

namespace Teste_Pratico.Application.Services;

public sealed class BusinessHourService : IBusinessHourService
{
    private readonly IBusinessHourRepository _businessHours;

    public BusinessHourService(IBusinessHourRepository businessHours)
    {
        _businessHours = businessHours;
    }

    public async Task<IEnumerable<BusinessHourResponse>> GetAllAsync()
    {
        var slots = await _businessHours.GetAllOrderedAsync();
        return slots.Select(ToResponse).ToList();
    }

    public async Task<BusinessHourResponse> CreateAsync(CreateBusinessHourRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.IsDefined(request.DayOfWeek))
        {
            throw new ArgumentOutOfRangeException(nameof(request), "O dia da semana informado não é válido.");
        }

        if (request.StartTime >= request.EndTime)
        {
            throw new ArgumentException("O horário de início deve ser anterior ao horário de término.", nameof(request));
        }

        var existingSlots = await _businessHours.GetByDayOfWeekAsync(request.DayOfWeek);
        if (existingSlots.Any(slot => request.StartTime < slot.EndTime && request.EndTime > slot.StartTime))
        {
            throw new InvalidOperationException("Este turno sobrepõe outro horário já cadastrado para o mesmo dia.");
        }

        var businessHour = new BusinessHour
        {
            Id = Guid.NewGuid(),
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime
        };

        await _businessHours.CreateAsync(businessHour);
        await _businessHours.SaveChangesAsync();

        return ToResponse(businessHour);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var existing = await _businessHours.GetByIdAsync(id);
        if (existing is null)
        {
            return false;
        }

        await _businessHours.DeleteAsync(existing);
        await _businessHours.SaveChangesAsync();
        return true;
    }

    private static BusinessHourResponse ToResponse(BusinessHour slot) => new(
        slot.Id,
        slot.DayOfWeek,
        slot.StartTime,
        slot.EndTime);
}
