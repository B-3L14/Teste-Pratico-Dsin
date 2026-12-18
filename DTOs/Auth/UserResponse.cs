using Teste_Pratico.Enums;

namespace Teste_Pratico.DTOs.Auth;

public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    string Phone,
    Role Role);
