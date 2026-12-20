using Divider.Data;
using Divider.DTOs.Group;
using Divider.Exceptions;
using Divider.Mappings;
using Divider.Models;
using Divider.Services.Helpers;
using Divider.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Divider.Services;

public class GroupService : IGroupService
{
    private readonly DividerDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GroupService(DividerDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<List<GroupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUser.UserId;

        return await _context.Groups
            .Where(g => g.Members.Any(m => m.UserId == currentUserId))
            .Select(GroupMappings.Projection)
            .ToListAsync(cancellationToken);
    }

    public async Task<GroupDto> GetByIdAsync(Guid groupId, CancellationToken cancellationToken = default)
    {
        var group = await _context.Groups
            .Include(g => g.Members)
            .ThenInclude(m => m.User)
            .GetForMemberAsync(groupId, _currentUser.UserId, cancellationToken);

        return group.ToDto();
    }

    public async Task<GroupDto> CreateAsync(CreateGroupDto request, CancellationToken cancellationToken = default)
    {
        var currentUser = await _context.Users.GetCurrentUserAsync(_currentUser.UserId, cancellationToken);

        var members = new List<Member>
        {
            // O criador do grupo já entra como membro vinculado à própria conta.
            new()
            {
                Id = Guid.NewGuid(),
                UserId = currentUser.Id,
                User = currentUser,
            },
        };

        // Convidados entram sem conta vinculada; o usuário reivindica o membro via /claim.
        // E-mails repetidos ou iguais ao do criador são ignorados.
        var inviteEmails = request.Members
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
            Name = request.Name.Trim(),
            Members = members,
        };

        _context.Groups.Add(group);
        await _context.SaveChangesAsync(cancellationToken);

        return group.ToDto();
    }

    public async Task DeleteAsync(Guid groupId, CancellationToken cancellationToken = default)
    {
        var group = await _context.Groups.GetForMemberAsync(groupId, _currentUser.UserId, cancellationToken);

        var hasExpenses = await _context.Expenses.AnyAsync(e => e.GroupId == group.Id, cancellationToken);

        if (hasExpenses)
        {
            throw new BusinessRuleException("Não é possível excluir um grupo que possui despesas pendentes.");
        }

        _context.Groups.Remove(group);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
