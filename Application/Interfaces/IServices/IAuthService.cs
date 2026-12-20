using Teste_Pratico.Application.DTOs.Auth;

namespace Teste_Pratico.Application.Interfaces.IServices;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}
