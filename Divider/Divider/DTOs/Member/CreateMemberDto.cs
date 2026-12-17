using System.ComponentModel.DataAnnotations;
using Divider.Validation;

namespace Divider.DTOs.Member;

public record CreateMemberDto
{
    [Required(ErrorMessage = "Informe o e-mail do convidado.")]
    [EmailAddress(ErrorMessage = "Informe um e-mail válido para o convidado.")]
    [MaxLength(ValidationLimits.EmailMaxLength, ErrorMessage = "O e-mail do convidado deve ter no máximo {1} caracteres.")]
    public string InviteEmail { get; init; } = string.Empty;
}
