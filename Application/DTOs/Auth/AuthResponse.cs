namespace Teste_Pratico.Application.DTOs.Auth;

public record AuthResponse(
    string Token,
    DateTime ExpiresAt,
    UserResponse User);
