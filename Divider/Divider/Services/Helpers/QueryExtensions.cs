using Divider.Exceptions;
using Divider.Models;
using Microsoft.EntityFrameworkCore;

namespace Divider.Services.Helpers;

/// <summary>
/// Consultas com as checagens de acesso que se repetem entre os services.
/// </summary>
public static class QueryExtensions
{
    /// <summary>
    /// Carrega o grupo com os membros e garante que o usuário participa dele.
    /// Includes adicionais (ex.: <c>ThenInclude(m => m.User)</c>) podem ser aplicados antes.
    /// </summary>
    /// <exception cref="NotFoundException">O grupo não existe.</exception>
    /// <exception cref="ForbiddenException">O usuário não participa do grupo.</exception>
    public static async Task<Group> GetForMemberAsync(
        this IQueryable<Group> groups,
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var group = await groups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.Id == groupId, cancellationToken)
            ?? throw new NotFoundException("Grupo não encontrado.");

        if (!group.Members.Any(m => m.UserId == userId))
        {
            throw new ForbiddenException("Você não participa deste grupo.");
        }

        return group;
    }

    /// <summary>
    /// Carrega o usuário autenticado. Se a conta não existir mais, a sessão é inválida.
    /// </summary>
    /// <exception cref="UnauthorizedException">O usuário não existe.</exception>
    public static async Task<User> GetCurrentUserAsync(
        this DbSet<User> users,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await users.FindAsync([userId], cancellationToken)
            ?? throw new UnauthorizedException("Usuário não encontrado. Faça login novamente.");
    }
}
