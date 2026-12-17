using System.ComponentModel.DataAnnotations;

namespace Divider.Validation;

/// <summary>
/// Garante que um valor decimal não tem mais casas decimais que o permitido.
/// Valores nulos são considerados válidos (use [Required] para exigir o campo).
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class MaxDecimalPlacesAttribute(int decimalPlaces) : ValidationAttribute
{
    public int DecimalPlaces { get; } = decimalPlaces;

    public override bool IsValid(object? value)
    {
        return value is not decimal amount || decimal.Round(amount, DecimalPlaces) == amount;
    }
}
