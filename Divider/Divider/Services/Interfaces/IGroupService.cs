using Divider.DTOs.Group;

namespace Divider.Services.Interfaces;

public interface IGroupService
{
    /// <summary>
    /// Lista os grupos de que o usuário atual participa.
    /// </summary>
    Task<List<GroupDto>> GetAllAsync();

    Task<GroupDto> GetByIdAsync(Guid groupId);

    /// <summary>
    /// Cria o grupo com o usuário atual como membro e os e-mails informados como convidados.
    /// </summary>
    Task<GroupDto> CreateAsync(CreateGroupDto request);

    /// <summary>
    /// Exclui o grupo. Só é permitido quando ele não tem despesas.
    /// </summary>
    Task DeleteAsync(Guid groupId);
}
