using Divider.Models;

namespace Divider.Services.Splitting;

/// <summary>
/// Divide o valor igualmente, em centavos. A diferença do arredondamento
/// (positiva ou negativa) fica com o primeiro membro da lista.
/// </summary>
public sealed class EqualSplitStrategy : ISplitStrategy
{
    public SplitType SplitType => SplitType.Equal;

    public IReadOnlyList<ExpenseSplit> Split(decimal amount, IReadOnlyList<Guid> memberIds)
    {
        if (memberIds.Count == 0)
        {
            throw new ArgumentException("É preciso ao menos um membro para dividir a despesa.", nameof(memberIds));
        }

        var splitAmount = Math.Round(amount / memberIds.Count, 2);
        var remainder = amount - (splitAmount * memberIds.Count);

        return memberIds
            .Select((memberId, index) => new ExpenseSplit
            {
                Id = Guid.NewGuid(),
                MemberId = memberId,
                Amount = index == 0 ? splitAmount + remainder : splitAmount,
            })
            .ToList();
    }
}
