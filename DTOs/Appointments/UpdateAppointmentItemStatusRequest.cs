using System.ComponentModel.DataAnnotations;
using Teste_Pratico.Enums;

namespace Teste_Pratico.DTOs.Appointments;

public record UpdateAppointmentItemStatusRequest(
    [EnumDataType(typeof(ItemStatus))] ItemStatus Status);
