using Divider.Data;
using Divider.DTOs.Member;
using Divider.Exceptions;
using Divider.Services.Helpers;
using Divider.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Divider.Services;

public class MemberService : IMemberService
{
    private readonly DividerDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public MemberService(DividerDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<List<PendingInviteDto>> GetPendingInvitesAsync(CancellationToken cancellationToken = default)
    {
        var currentUser = await _context.Users.GetCurrentUserAsync(_currentUser.UserId, cancellationToken);

        // Convites de grupos em que o usuário já participa não podem ser reivindicados.
        return await _context.Members
            .Where(m => m.UserId == null && m.InviteEmail == currentUser.Email)
            .Where(m => !m.Group!.Members.Any(other => other.UserId == currentUser.Id))
            .Select(m => new PendingInviteDto
            {
                MemberId = m.Id,
                GroupId = m.GroupId,
                GroupName = m.Group!.Name,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task ClaimAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        var currentUser = await _context.Users.GetCurrentUserAsync(_currentUser.UserId, cancellationToken);

        var member = await _context.Members.FindAsync([memberId], cancellationToken)
            ?? throw new NotFoundException("Membro não encontrado.");

        if (member.InviteEmail != currentUser.Email)
        {
            throw new ForbiddenException("Este convite não pertence a você.");
        }

        var alreadyMember = await _context.Members
            .AnyAsync(m => m.GroupId == member.GroupId && m.UserId == currentUser.Id, cancellationToken);

        if (alreadyMember)
        {
            throw new ConflictException("Você já participa deste grupo.");
        }

        member.UserId = currentUser.Id;
        member.InviteEmail = null;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
