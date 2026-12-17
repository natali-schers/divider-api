using System.Linq.Expressions;
using Divider.DTOs.Auth;
using Divider.DTOs.Group;
using Divider.DTOs.Member;
using Divider.Models;

namespace Divider.Mappings;

public static class GroupMappings
{
    /// <summary>
    /// Projeção usada dentro de consultas do EF.
    /// </summary>
    /// <remarks>
    /// Em memória, os membros precisam estar carregados com o <see cref="Member.User"/>;
    /// caso contrário, o membro aparece como convidado (User nulo).
    /// </remarks>
    public static readonly Expression<Func<Group, GroupDto>> Projection = g => new GroupDto
    {
        Id = g.Id,
        Name = g.Name,
        Members = g.Members
            .Select(m => new MemberDto
            {
                Id = m.Id,
                InviteEmail = m.InviteEmail,
                User = m.User == null ? null : new UserDto
                {
                    Id = m.User.Id,
                    Name = m.User.Name,
                    Email = m.User.Email,
                },
            })
            .ToList(),
    };

    private static readonly Func<Group, GroupDto> Compiled = Projection.Compile();

    /// <summary>
    /// Mapeamento para objetos já carregados em memória.
    /// </summary>
    public static GroupDto ToDto(this Group group) => Compiled(group);
}
