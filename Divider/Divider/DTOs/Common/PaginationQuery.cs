using System.ComponentModel.DataAnnotations;
using Divider.Validation;

namespace Divider.DTOs.Common;

/// <summary>
/// Paginação opcional, lida da query string (<c>?page=&amp;pageSize=</c>).
/// Sem nenhum dos dois, a lista vem completa.
/// </summary>
public record PaginationQuery
{
    [Range(1, int.MaxValue, ErrorMessage = "A página deve ser maior que zero.")]
    public int? Page { get; init; }

    [Range(1, ValidationLimits.PageSizeMax, ErrorMessage = "O tamanho da página deve estar entre {1} e {2}.")]
    public int? PageSize { get; init; }

    public bool IsPaged => Page is not null || PageSize is not null;

    /// <summary>
    /// Quantos itens pular e quantos trazer. Só faz sentido quando <see cref="IsPaged"/>.
    /// </summary>
    public (int Skip, int Take) ToSkipTake()
    {
        var pageSize = PageSize ?? ValidationLimits.PageSizeDefault;
        var page = Page ?? 1;
        var skip = Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        return ((int)skip, pageSize);
    }
}
