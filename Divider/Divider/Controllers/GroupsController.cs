using Divider.Data;
using Divider.DTOs.Auth;
using Divider.DTOs.Group;
using Divider.DTOs.Member;
using Divider.Exceptions;
using Divider.Models;
using Divider.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Divider.Controllers;

[ApiController]
[Route("api/groups")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly DividerDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GroupsController(DividerDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    // GET /api/groups
    [HttpGet]
    public async Task<ActionResult<List<GroupDto>>> GetGroups()
    {
        var currentUserId = _currentUser.UserId;

        var groups = await _context.Groups
            .Where(g => g.Members.Any(m => m.UserId == currentUserId))
            .Include(g => g.Members)
            .ThenInclude(m => m.User)
            .Select(g => new GroupDto
            {
                Id = g.Id,
                Name = g.Name,
                Members = g.Members.Select(m => new MemberDto
                {
                    Id = m.Id,
                    InviteEmail = m.InviteEmail,
                    User = m.User != null ? new UserDto
                    {
                        Id = m.User.Id,
                        Name = m.User.Name,
                        Email = m.User.Email,
                    } : null
                }).ToList()
            })
            .ToListAsync();

        return Ok(groups);
    }

    // GET /api/groups/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GroupDto>> GetGroupById(Guid id)
    {
        var currentUserId = _currentUser.UserId;

        var group = await _context.Groups
            .Include(g => g.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(g => g.Id == id)
            ?? throw new NotFoundException("Grupo não encontrado.");

        EnsureIsMember(group, currentUserId);

        var dto = new GroupDto
        {
            Id = group.Id,
            Name = group.Name,
            Members = group.Members.Select(m => new MemberDto
            {
                Id = m.Id,
                InviteEmail = m.InviteEmail,
                User = m.User is not null ? new UserDto
                {
                    Id = m.User.Id,
                    Name = m.User.Name,
                    Email = m.User.Email,
                } : null
            }).ToList()
        };

        return Ok(dto);
    }

    // POST /api/groups
    [HttpPost]
    public async Task<ActionResult<GroupDto>> CreateGroup(CreateGroupDto request)
    {
        var currentUser = await _context.Users.FindAsync(_currentUser.UserId)
            ?? throw new UnauthorizedException("Usuário não encontrado. Faça login novamente.");

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new BusinessRuleException("Informe um nome de grupo.");
        }

        var members = new List<Member>
        {
            // O criador do grupo já entra como membro vinculado à própria conta.
            new()
            {
                Id = Guid.NewGuid(),
                UserId = currentUser.Id,
            },
        };

        // Convidados entram sem conta vinculada; o usuário reivindica o membro via /claim.
        // E-mails vazios, repetidos ou iguais ao do criador são ignorados.
        var inviteEmails = request.Members
            .Where(m => !string.IsNullOrWhiteSpace(m.InviteEmail))
            .Select(m => m.InviteEmail.Trim().ToLowerInvariant())
            .Where(email => email != currentUser.Email)
            .Distinct();

        members.AddRange(inviteEmails.Select(email => new Member
        {
            Id = Guid.NewGuid(),
            InviteEmail = email,
        }));

        if (members.Count < 2)
        {
            throw new BusinessRuleException("Informe ao menos 1 membro convidado, além de você.");
        }

        var group = new Group
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Members = members,
        };

        _context.Groups.Add(group);

        await _context.SaveChangesAsync();

        var dto = new GroupDto
        {
            Id = group.Id,
            Name = group.Name,
            Members = group.Members.Select(m => new MemberDto
            {
                Id = m.Id,
                InviteEmail = m.InviteEmail,
                UserId = m.UserId
            }).ToList()
        };

        return CreatedAtAction(nameof(GetGroupById), new { id = group.Id }, dto);
    }

    // DELETE /api/groups/{id}
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteGroup(Guid id)
    {
        var currentUserId = _currentUser.UserId;

        var group = await _context.Groups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.Id == id)
            ?? throw new NotFoundException("Grupo não encontrado.");

        EnsureIsMember(group, currentUserId);

        var hasExpenses = await _context.Expenses.AnyAsync(e => e.GroupId == group.Id);

        if (hasExpenses)
        {
            throw new BusinessRuleException("Não é possível excluir um grupo que possui despesas pendentes.");
        }

        _context.Groups.Remove(group);

        await _context.SaveChangesAsync();

        return Ok("Grupo excluído com sucesso.");
    }

    #region Métodos privados
    private static void EnsureIsMember(Group group, Guid userId)
    {
        if (!group.Members.Any(m => m.UserId == userId))
        {
            throw new ForbiddenException("Você não participa deste grupo.");
        }
    }
    #endregion Métodos privados
}
