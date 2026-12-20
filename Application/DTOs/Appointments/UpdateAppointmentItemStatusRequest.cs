using System.ComponentModel.DataAnnotations;
using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Application.DTOs.Appointments;

public record UpdateAppointmentItemStatusRequest(
    [EnumDataType(typeof(ItemStatus))] ItemStatus Status);
