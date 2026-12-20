using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;
using Teste_Pratico.Application.Services;
using Teste_Pratico.Domain.Entities;
using Teste_Pratico.Domain.Enums;
using Teste_Pratico.Domain.IRepositories;
using Teste_Pratico.Application.DTOs.Auth;

namespace Teste_Pratico.Tests;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _usersMock = new();
    private readonly PasswordHasher<User> _passwordHasher = new();
    private readonly IConfiguration _configuration;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "ChaveSecretaSuperSeguraParaTestesUnitariosComMaisDe32Bytes!",
                ["Jwt:Issuer"] = "Teste_Pratico",
                ["Jwt:Audience"] = "Teste_Pratico.Client",
                ["Jwt:ExpirationMinutes"] = "60"
            })
            .Build();

        _sut = new AuthService(_usersMock.Object, _passwordHasher, _configuration);
    }

    [Fact]
    public async Task RegisterAsync_WithValidData_HashesPasswordAssignsCustomerRoleAndReturnsJwt()
    {
        var request = new RegisterRequest("Ana Paula", "ana@example.com", "14999991111", "Senha@123");
        User? savedUser = null;

        _usersMock.Setup(r => r.EmailAlreadyExistsAsync("ana@example.com")).ReturnsAsync(false);
        _usersMock
            .Setup(r => r.CreateAsync(It.IsAny<User>()))
            .Callback<User>(u => savedUser = u)
            .ReturnsAsync((User u) => u);

        var response = await _sut.RegisterAsync(request);

        Assert.NotNull(savedUser);
        Assert.NotEqual(request.Password, savedUser!.HashedPassword);
        Assert.Equal(
            PasswordVerificationResult.Success,
            _passwordHasher.VerifyHashedPassword(savedUser, savedUser.HashedPassword, request.Password));
        Assert.Equal(Role.Customer, savedUser.Role);

        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        Assert.True(new JwtSecurityTokenHandler().CanReadToken(response.Token));
        Assert.Equal(Role.Customer, response.User.Role);
        Assert.Equal("ana@example.com", response.User.Email);
        _usersMock.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Once);
        _usersMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyExists_ThrowsInvalidOperationException()
    {
        var request = new RegisterRequest("Ana Paula", "existente@example.com", "14999991111", "Senha@123");

        _usersMock.Setup(r => r.EmailAlreadyExistsAsync("existente@example.com")).ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.RegisterAsync(request));
        _usersMock.Verify(r => r.CreateAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsAuthResponseWithTokenAndUserData()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = "Carla Souza",
            Email = "carla@example.com",
            Phone = "14988887777",
            HashedPassword = string.Empty,
            CreatedAt = DateTime.UtcNow,
            Role = Role.Customer
        };
        user.HashedPassword = _passwordHasher.HashPassword(user, "SenhaForte@123");

        _usersMock.Setup(r => r.GetByEmailAsync("carla@example.com")).ReturnsAsync(user);

        var response = await _sut.LoginAsync(new LoginRequest("carla@example.com", "SenhaForte@123"));

        Assert.False(string.IsNullOrWhiteSpace(response.Token));
        Assert.True(new JwtSecurityTokenHandler().CanReadToken(response.Token));
        Assert.Equal(user.Id, response.User.Id);
        Assert.Equal(user.Name, response.User.Name);
        Assert.Equal(user.Email, response.User.Email);
        Assert.Equal(user.Role, response.User.Role);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ThrowsUnauthorizedAccessException()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = "Carla Souza",
            Email = "carla@example.com",
            Phone = "14988887777",
            HashedPassword = string.Empty,
            CreatedAt = DateTime.UtcNow,
            Role = Role.Customer
        };
        user.HashedPassword = _passwordHasher.HashPassword(user, "SenhaCorreta@123");

        _usersMock.Setup(r => r.GetByEmailAsync("carla@example.com")).ReturnsAsync(user);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.LoginAsync(new LoginRequest("carla@example.com", "SenhaErrada")));
    }

    [Fact]
    public async Task LoginAsync_WhenEmailDoesNotExist_ThrowsUnauthorizedAccessException()
    {
        _usersMock.Setup(r => r.GetByEmailAsync("naoexiste@example.com")).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.LoginAsync(new LoginRequest("naoexiste@example.com", "QualquerSenha")));
    }
}
