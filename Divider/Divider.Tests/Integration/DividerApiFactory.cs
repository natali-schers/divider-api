using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;

namespace Divider.Tests.Integration;

/// <summary>
/// Sobe a API em memória com configuração de teste. O ambiente "Testing" evita
/// carregar o appsettings.Development.json, e a connection string aponta para um
/// banco inexistente: estes testes só cobrem caminhos que não acessam o banco.
/// </summary>
public class DividerApiFactory : WebApplicationFactory<Program>
{
    public const string AllowedOrigin = "https://app.divider.test";

    private const string JwtKey = "chave-de-teste-para-integracao-com-32-bytes-ou-mais";
    private const string JwtIssuer = "DividerApi";
    private const string JwtAudience = "DividerApp";

    private readonly string _environment;
    private readonly Dictionary<string, string> _settings = new()
    {
        ["ConnectionStrings:DefaultConnection"] =
            "Host=127.0.0.1;Port=1;Database=divider_test;Username=test;Password=test;Timeout=1",
        ["Jwt:Key"] = JwtKey,
        ["Jwt:Issuer"] = JwtIssuer,
        ["Jwt:Audience"] = JwtAudience,
        ["Jwt:ExpiresInMinutes"] = "60",
        ["Cors:AllowedOrigins:0"] = AllowedOrigin,
    };

    /// <summary>
    /// Construtor usado pelo xUnit no <c>IClassFixture</c>, que exige um único construtor público.
    /// </summary>
    public DividerApiFactory() : this("Testing", customizeSettings: null)
    {
    }

    private DividerApiFactory(string environment, Action<Dictionary<string, string>>? customizeSettings)
    {
        _environment = environment;
        customizeSettings?.Invoke(_settings);
    }

    /// <summary>
    /// Cria uma API com outro ambiente ou outras configurações.
    /// </summary>
    /// <param name="environment">Ambiente da API (ex.: "Testing", "Development").</param>
    /// <param name="customizeSettings">Altera ou remove configurações antes de a API subir.</param>
    public static DividerApiFactory Create(string environment, Action<Dictionary<string, string>>? customizeSettings = null) =>
        new(environment, customizeSettings);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);

        foreach (var (key, value) in _settings)
        {
            builder.UseSetting(key, value);
        }
    }

    public static string CreateToken(params Claim[] claims)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: JwtIssuer,
            audience: JwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
