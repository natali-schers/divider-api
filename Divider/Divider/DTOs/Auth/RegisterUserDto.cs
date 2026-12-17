using System.ComponentModel.DataAnnotations;
using Divider.Validation;

namespace Divider.DTOs.Auth;

public record RegisterUserDto
{
    [Required(ErrorMessage = "Informe o seu nome.")]
    [MaxLength(ValidationLimits.UserNameMaxLength, ErrorMessage = "O nome deve ter no máximo {1} caracteres.")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    [MaxLength(ValidationLimits.EmailMaxLength, ErrorMessage = "O e-mail deve ter no máximo {1} caracteres.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    [MinLength(ValidationLimits.PasswordMinLength, ErrorMessage = "A senha deve ter ao menos {1} caracteres.")]
    [MaxLength(ValidationLimits.PasswordMaxLength, ErrorMessage = "A senha deve ter no máximo {1} caracteres.")]
    public string Password { get; init; } = string.Empty;
}
