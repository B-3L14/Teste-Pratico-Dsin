using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Teste_Pratico.Application.DTOs.Auth;
using Teste_Pratico.Application.Interfaces.IServices;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.Enums;
using Teste_Pratico.Domain.IRepositories;

namespace Teste_Pratico.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly PasswordHasher<User> _passwordHasher;
    private readonly IConfiguration _configuration;

    public AuthService(
        IUserRepository users,
        PasswordHasher<User> passwordHasher,
        IConfiguration configuration)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var email = request.Email.Trim();
        if (await _users.EmailAlreadyExistsAsync(email))
        {
            throw new InvalidOperationException("Já existe uma conta cadastrada com este e-mail.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            HashedPassword = string.Empty,
            CreatedAt = DateTime.UtcNow,
            Role = Role.Customer
        };
        user.HashedPassword = _passwordHasher.HashPassword(user, request.Password);

        await _users.CreateAsync(user);
        await _users.SaveChangesAsync();
        return CreateAuthResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _users.GetByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.HashedPassword, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.HashedPassword = _passwordHasher.HashPassword(user, request.Password);
            await _users.UpdateAsync(user);
            await _users.SaveChangesAsync();
        }

        return CreateAuthResponse(user);
    }

    private AuthResponse CreateAuthResponse(User user)
    {
        var secret = _configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
        {
            throw new InvalidOperationException("Configure Jwt:Secret com pelo menos 32 bytes, preferencialmente pela variável de ambiente Jwt__Secret.");
        }

        var issuer = _configuration["Jwt:Issuer"];
        var audience = _configuration["Jwt:Audience"];
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException("Jwt:Issuer e Jwt:Audience devem estar configurados.");
        }

        var expirationMinutes = _configuration.GetValue<int?>("Jwt:ExpirationMinutes") ?? 60;
        if (expirationMinutes <= 0)
        {
            throw new InvalidOperationException("Jwt:ExpirationMinutes deve ser maior que zero.");
        }

        var expiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new AuthResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            expiresAt,
            new UserResponse(user.Id, user.Name, user.Email, user.Phone, user.Role));
    }
}
