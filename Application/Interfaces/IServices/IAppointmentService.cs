using Teste_Pratico.Application.DTOs.Appointments;
using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Application.Interfaces.IServices;

public interface IAppointmentService
{
    Task<AppointmentResponse?> GetByIdAsync(Guid appointmentId);
    Task<AppointmentResponse> CreateAsync(Guid clientId, CreateAppointmentRequest request);
    Task<SameWeekSuggestionResponse> GetSameWeekSuggestionAsync(Guid clientId, DateTime serviceDate);
    Task<AppointmentResponse?> UpdateAsClientAsync(Guid clientId, Guid appointmentId, UpdateAppointmentRequest request);
    Task<AppointmentResponse?> UpdateAsAdminAsync(Guid appointmentId, UpdateAppointmentRequest request);
    Task CancelAsClientAsync(Guid clientId, Guid appointmentId);
    Task CancelAsAdminAsync(Guid appointmentId);
    Task<IEnumerable<AppointmentResponse>> GetClientHistoryAsync(Guid clientId, DateTime startDate, DateTime endDate);
    Task<IEnumerable<AppointmentResponse>> GetAllForAdminAsync(
        DateTime? startDate = null,
        DateTime? endDate = null,
        AppointmentStatus? status = null);
    Task<AppointmentResponse?> ConfirmAsync(Guid appointmentId);
    Task<AppointmentItemResponse?> UpdateItemStatusAsync(Guid appointmentItemId, UpdateAppointmentItemStatusRequest request);
}
