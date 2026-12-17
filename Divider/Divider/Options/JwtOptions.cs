using System.ComponentModel.DataAnnotations;

namespace Divider.Options;

/// <summary>
/// Configuração da emissão e validação dos tokens JWT (seção "Jwt").
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>
    /// O HS256 exige uma chave de ao menos 256 bits (32 bytes em UTF-8).
    /// </summary>
    public const int MinKeyBytes = 32;

    [Required(ErrorMessage = "Jwt:Key não configurada.")]
    public string Key { get; init; } = string.Empty;

    [Required(ErrorMessage = "Jwt:Issuer não configurado.")]
    public string Issuer { get; init; } = string.Empty;

    [Required(ErrorMessage = "Jwt:Audience não configurada.")]
    public string Audience { get; init; } = string.Empty;

    [Range(1, 525_600, ErrorMessage = "Jwt:ExpiresInMinutes deve estar entre 1 minuto e 1 ano.")]
    public int ExpiresInMinutes { get; init; }
}
