using Divider.DTOs.Member;

namespace Divider.Services.Interfaces;

public interface IMemberService
{
    /// <summary>
    /// Lista os convites ainda não reivindicados para o e-mail do usuário atual.
    /// </summary>
    Task<List<PendingInviteDto>> GetPendingInvitesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Vincula o membro convidado à conta do usuário atual.
    /// </summary>
    /// <exception cref="Exceptions.ConflictException">O usuário já participa do grupo do convite.</exception>
    Task ClaimAsync(Guid memberId, CancellationToken cancellationToken = default);
}
