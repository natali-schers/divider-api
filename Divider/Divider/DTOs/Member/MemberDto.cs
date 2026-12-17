using Divider.DTOs.User;

namespace Divider.DTOs.Member;

public record MemberDto
{
    public Guid Id { get; init; }

    public string? InviteEmail { get; init; }

    /// <summary>
    /// Conta vinculada ao membro. Nulo para convidados que ainda não reivindicaram o convite.
    /// </summary>
    public UserDto? User { get; init; }
}
