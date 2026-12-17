using System.Linq.Expressions;
using Divider.DTOs.Expense;
using Divider.Models;

namespace Divider.Mappings;

public static class ExpenseMappings
{
    /// <summary>
    /// Projeção usada dentro de consultas do EF.
    /// </summary>
    public static readonly Expression<Func<Expense, ExpenseDto>> Projection = e => new ExpenseDto
    {
        Id = e.Id,
        Description = e.Description,
        Amount = e.Amount,
        Date = e.Date,
        PaidByMemberId = e.PaidByMemberId,
        SplitType = e.SplitType.ToString(),
        Splits = e.Splits
            .Select(s => new ExpenseSplitDto
            {
                MemberId = s.MemberId,
                Amount = s.Amount,
            })
            .ToList(),
    };

    private static readonly Func<Expense, ExpenseDto> Compiled = Projection.Compile();

    /// <summary>
    /// Mapeamento para objetos já carregados em memória.
    /// </summary>
    public static ExpenseDto ToDto(this Expense expense) => Compiled(expense);
}
