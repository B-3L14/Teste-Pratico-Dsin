using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Application.DTOs.Auth;

public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    string Phone,
    Role Role);
