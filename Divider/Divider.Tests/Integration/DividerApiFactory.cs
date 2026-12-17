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
    private const string JwtKey = "chave-de-teste-para-integracao-com-32-bytes-ou-mais";
    private const string JwtIssuer = "DividerApi";
    private const string JwtAudience = "DividerApp";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection",
            "Host=127.0.0.1;Port=1;Database=divider_test;Username=test;Password=test;Timeout=1");
        builder.UseSetting("Jwt:Key", JwtKey);
        builder.UseSetting("Jwt:Issuer", JwtIssuer);
        builder.UseSetting("Jwt:Audience", JwtAudience);
        builder.UseSetting("Jwt:ExpiresInMinutes", "60");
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
