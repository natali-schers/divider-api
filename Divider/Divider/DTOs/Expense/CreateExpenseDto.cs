using System.ComponentModel.DataAnnotations;
using Divider.Models;
using Divider.Validation;

namespace Divider.DTOs.Expense;

public record CreateExpenseDto
{
    [Required(ErrorMessage = "Informe a descrição da despesa.")]
    [MaxLength(ValidationLimits.ExpenseDescriptionMaxLength, ErrorMessage = "A descrição deve ter no máximo {1} caracteres.")]
    public string Description { get; init; } = string.Empty;

    [Range(
        typeof(decimal),
        ValidationLimits.ExpenseAmountMin,
        ValidationLimits.ExpenseAmountMax,
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "O valor deve ser maior que zero e de no máximo 1.000.000.")]
    [MaxDecimalPlaces(ValidationLimits.AmountDecimalPlaces, ErrorMessage = "O valor deve ter no máximo 2 casas decimais.")]
    public decimal Amount { get; init; }

    /// <summary>
    /// Quando ausente, chega como <see cref="Guid.Empty"/> e é recusado por não pertencer ao grupo.
    /// </summary>
    public Guid PaidByMemberId { get; init; }

    [EnumDataType(typeof(SplitType), ErrorMessage = "Tipo de divisão inválido.")]
    public SplitType SplitType { get; init; } = SplitType.Equal;
}
