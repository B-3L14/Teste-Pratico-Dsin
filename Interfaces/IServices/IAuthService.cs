using Teste_Pratico.DTOs.Auth;

namespace Teste_Pratico.Interfaces.IServices;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}
