namespace Divider.Validation;

/// <summary>
/// Limites de tamanho e valor das entradas. Usados nas DataAnnotations dos DTOs
/// e devem ser os mesmos das colunas do banco e das validações do app.
/// </summary>
public static class ValidationLimits
{
    public const int UserNameMaxLength = 100;

    /// <summary>
    /// Tamanho máximo de um endereço de e-mail (RFC 5321).
    /// </summary>
    public const int EmailMaxLength = 254;

    public const int PasswordMinLength = 6;

    /// <summary>
    /// O BCrypt só considera os primeiros 72 bytes da senha. Com 64 caracteres,
    /// sobra margem para letras acentuadas, que ocupam mais de um byte.
    /// </summary>
    public const int PasswordMaxLength = 64;

    public const int GroupNameMaxLength = 100;

    public const int ExpenseDescriptionMaxLength = 200;

    public const string ExpenseAmountMin = "0.01";

    public const string ExpenseAmountMax = "1000000";

    /// <summary>
    /// Casas decimais aceitas nos valores (centavos), iguais à precisão da coluna no banco.
    /// </summary>
    public const int AmountDecimalPlaces = 2;

    /// <summary>
    /// Itens por página quando só a página é informada.
    /// </summary>
    public const int PageSizeDefault = 20;

    public const int PageSizeMax = 100;
}
