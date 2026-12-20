using Divider.DTOs.Common;
using Divider.DTOs.Expense;

namespace Divider.Services.Interfaces;

public interface IExpenseService
{
    /// <summary>
    /// Lista as despesas do grupo em ordem de data. Sem paginação, traz todas.
    /// </summary>
    Task<PagedResult<ExpenseDto>> GetAllAsync(
        Guid groupId,
        PaginationQuery? pagination = null,
        CancellationToken cancellationToken = default);

    Task<ExpenseDto> CreateAsync(Guid groupId, CreateExpenseDto request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Exclui a despesa. Só o membro que pagou pode excluí-la.
    /// </summary>
    Task DeleteAsync(Guid groupId, Guid expenseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcula as transferências que quitam os saldos do grupo.
    /// </summary>
    Task<List<SettlementDto>> GetSettlementsAsync(Guid groupId, CancellationToken cancellationToken = default);
}
