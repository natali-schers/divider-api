namespace Divider.DTOs.Common;

/// <param name="Items">Os itens da página (ou todos, sem paginação).</param>
/// <param name="TotalCount">O total de itens, sem considerar a paginação.</param>
public record PagedResult<T>(List<T> Items, int TotalCount);
