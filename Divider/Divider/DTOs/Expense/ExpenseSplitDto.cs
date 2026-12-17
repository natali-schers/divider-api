namespace Divider.DTOs.Expense;

public record ExpenseSplitDto
{
    public Guid MemberId { get; init; }

    public decimal Amount { get; init; }
}
