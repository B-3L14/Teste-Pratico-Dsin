using System.ComponentModel.DataAnnotations;

namespace Teste_Pratico.Application.DTOs.Auth;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);
