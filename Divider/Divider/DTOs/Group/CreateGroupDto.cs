using System.ComponentModel.DataAnnotations;
using Divider.DTOs.Member;
using Divider.Validation;

namespace Divider.DTOs.Group;

public record CreateGroupDto
{
    [Required(ErrorMessage = "Informe um nome de grupo.")]
    [MaxLength(ValidationLimits.GroupNameMaxLength, ErrorMessage = "O nome do grupo deve ter no máximo {1} caracteres.")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe ao menos 1 membro convidado.")]
    [MinLength(1, ErrorMessage = "Informe ao menos 1 membro convidado.")]
    public List<CreateMemberDto> Members { get; init; } = [];
}
