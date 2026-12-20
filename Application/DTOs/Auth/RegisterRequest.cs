using System.ComponentModel.DataAnnotations;

namespace Teste_Pratico.Application.DTOs.Auth;

public record RegisterRequest(
    [Required, MinLength(2)] string Name,
    [Required, EmailAddress] string Email,
    [Required] string Phone,
    [Required, MinLength(6)] string Password);
