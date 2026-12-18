using System.ComponentModel.DataAnnotations;

namespace Teste_Pratico.DTOs.Auth;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);
