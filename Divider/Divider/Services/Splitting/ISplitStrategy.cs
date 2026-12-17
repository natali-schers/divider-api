using Divider.Models;

namespace Divider.Services.Splitting;

/// <summary>
/// Regra de divisão de uma despesa entre os membros. Cada <see cref="Models.SplitType"/>
/// tem uma implementação registrada no container de DI.
/// </summary>
public interface ISplitStrategy
{
    SplitType SplitType { get; }

    /// <summary>
    /// Divide o valor entre os membros. A soma das partes é sempre igual a <paramref name="amount"/>.
    /// </summary>
    IReadOnlyList<ExpenseSplit> Split(decimal amount, IReadOnlyList<Guid> memberIds);
}
