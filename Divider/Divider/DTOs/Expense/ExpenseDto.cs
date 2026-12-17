using Divider.Models;

namespace Divider.DTOs.Expense;

public record ExpenseDto
{
    public Guid Id { get; init; }

    public required string Description { get; init; }

    public decimal Amount { get; init; }

    public DateTime Date { get; init; }

    public Guid PaidByMemberId { get; init; }

    public SplitType SplitType { get; init; }

    public List<ExpenseSplitDto> Splits { get; init; } = [];
}
