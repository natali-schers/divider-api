using Divider.Models;

namespace Divider.Services.Interfaces;

public interface IBalanceCalculatorService
{
    /// <summary>
    /// Calcula o saldo líquido de cada membro.
    /// Positivo = tem a receber. Negativo = deve.
    /// </summary>
    Dictionary<Guid, decimal> CalculateNetBalances(List<Guid> memberIds, List<Expense> expenses);

    /// <summary>
    /// Simplifica os saldos líquidos em uma lista mínima de transferências.
    /// </summary>
    List<(Guid FromMemberId, Guid ToMemberId, decimal Amount)> SimplifyDebts(Dictionary<Guid, decimal> netBalances);
}
