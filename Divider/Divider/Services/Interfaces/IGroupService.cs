using Divider.DTOs.Group;

namespace Divider.Services.Interfaces;

public interface IGroupService
{
    /// <summary>
    /// Lista os grupos de que o usuário atual participa.
    /// </summary>
    Task<List<GroupDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<GroupDto> GetByIdAsync(Guid groupId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cria o grupo com o usuário atual como membro e os e-mails informados como convidados.
    /// </summary>
    Task<GroupDto> CreateAsync(CreateGroupDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Exclui o grupo. Só é permitido quando ele não tem despesas.
    /// </summary>
    Task DeleteAsync(Guid groupId, CancellationToken cancellationToken = default);
}
