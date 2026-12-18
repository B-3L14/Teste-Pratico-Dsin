namespace Teste_Pratico.DTOs.Auth;

public record AuthResponse(
    string Token,
    DateTime ExpiresAt,
    UserResponse User);
