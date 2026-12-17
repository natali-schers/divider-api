namespace Divider.DTOs.Expense;

public record SettlementDto
{
    public Guid FromMemberId { get; init; }

    public Guid ToMemberId { get; init; }

    public decimal Amount { get; init; }
}
