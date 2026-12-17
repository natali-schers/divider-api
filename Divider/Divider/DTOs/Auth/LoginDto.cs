using System.ComponentModel.DataAnnotations;

namespace Divider.DTOs.Auth;

public record LoginDto
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    public string Password { get; init; } = string.Empty;
}
