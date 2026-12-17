namespace Divider.Options;

/// <summary>
/// Origens que podem chamar a API pelo navegador (seção "Cors").
/// </summary>
/// <remarks>
/// Cada origem é esquema + domínio (+ porta), sem barra no final, ex.: "https://divider.vercel.app".
/// Na Render, configure com as variáveis Cors__AllowedOrigins__0, Cors__AllowedOrigins__1 etc.
/// </remarks>
public sealed class CorsPolicyOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; init; } = [];
}
