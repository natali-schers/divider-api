using Divider.DTOs.Auth;

namespace Divider.DTOs.Member;

public class MemberDto
{
    public Guid Id { get; set; }

    public string? InviteEmail { get; set; }

    /// <summary>
    /// Conta vinculada ao membro. Nulo para convidados que ainda não reivindicaram o convite.
    /// </summary>
    public UserDto? User { get; set; }
}
