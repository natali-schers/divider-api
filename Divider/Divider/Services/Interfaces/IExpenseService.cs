using Divider.DTOs.Expense;

namespace Divider.Services.Interfaces;

public interface IExpenseService
{
    Task<List<ExpenseDto>> GetAllAsync(Guid groupId);

    Task<ExpenseDto> CreateAsync(Guid groupId, CreateExpenseDto request);

    /// <summary>
    /// Exclui a despesa. Só o membro que pagou pode excluí-la.
    /// </summary>
    Task DeleteAsync(Guid groupId, Guid expenseId);

    /// <summary>
    /// Calcula as transferências que quitam os saldos do grupo.
    /// </summary>
    Task<List<SettlementDto>> GetSettlementsAsync(Guid groupId);
}
