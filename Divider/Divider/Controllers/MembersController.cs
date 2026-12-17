using Divider.Data;
using Divider.DTOs.Member;
using Divider.Exceptions;
using Divider.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Divider.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class MembersController : ControllerBase
{
    private readonly DividerDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public MembersController(DividerDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    // GET /api/members/pending-invites
    [HttpGet("members/pending-invites")]
    public async Task<ActionResult<List<PendingInviteDto>>> GetPendingInvites()
    {
        var currentUser = await _context.Users.FindAsync(_currentUser.UserId)
            ?? throw new UnauthorizedException("Usuário não encontrado. Faça login novamente.");

        var invites = await _context.Members
            .Where(m => m.UserId == null && m.InviteEmail == currentUser.Email)
            .Include(m => m.Group)
            .Select(m => new PendingInviteDto
            {
                MemberId = m.Id,
                GroupId = m.GroupId,
                GroupName = m.Group!.Name,
            })
            .ToListAsync();

        return Ok(invites);
    }

    // POST /api/members/{memberId}/claim
    [HttpPost("members/{memberId:guid}/claim")]
    public async Task<IActionResult> ClaimMember(Guid memberId)
    {
        var currentUser = await _context.Users.FindAsync(_currentUser.UserId)
            ?? throw new UnauthorizedException("Usuário não encontrado. Faça login novamente.");

        var member = await _context.Members.FindAsync(memberId)
            ?? throw new NotFoundException("Membro não encontrado.");

        if (member.InviteEmail != currentUser.Email)
        {
            throw new ForbiddenException("Este convite não pertence a você.");
        }

        member.UserId = currentUser.Id;
        member.InviteEmail = null;
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
