namespace Divider.Tests.Integration;

/// <summary>
/// Confere que a API não sobe com configuração faltando ou inválida,
/// em vez de falhar só na primeira requisição.
/// </summary>
public class StartupConfigurationTests
{
    [Theory]
    [InlineData("Jwt:Key", "Jwt:Key não configurada.")]
    [InlineData("Jwt:Issuer", "Jwt:Issuer não configurado.")]
    [InlineData("Jwt:Audience", "Jwt:Audience não configurada.")]
    [InlineData("Jwt:ExpiresInMinutes", "Jwt:ExpiresInMinutes deve estar entre 1 minuto e 1 ano.")]
    [InlineData("ConnectionStrings:DefaultConnection", "ConnectionStrings:DefaultConnection não configurada.")]
    [InlineData("Cors:AllowedOrigins:0", "Cors:AllowedOrigins não configurado.")]
    public void ConfiguracaoAusente_ApiNaoSobe(string key, string expectedMessage)
    {
        AssertStartupFails(settings => settings.Remove(key), expectedMessage);
    }

    [Fact]
    public void ChaveJwtCurtaDemais_ApiNaoSobe()
    {
        AssertStartupFails(
            settings => settings["Jwt:Key"] = "chave-curta",
            "Jwt:Key deve ter ao menos 32 bytes.");
    }

    [Theory]
    [InlineData("https://app.divider.test/")]
    [InlineData("https://app.divider.test/login")]
    [InlineData("app.divider.test")]
    [InlineData("ftp://app.divider.test")]
    public void OrigemCorsInvalida_ApiNaoSobe(string origin)
    {
        AssertStartupFails(
            settings => settings["Cors:AllowedOrigins:0"] = origin,
            "Cors:AllowedOrigins tem uma origem inválida.");
    }

    [Fact]
    public async Task EmDevelopment_SemOrigensCors_ApiSobe()
    {
        using var factory = DividerApiFactory.Create("Development", settings => settings.Remove("Cors:AllowedOrigins:0"));

        var response = await factory.CreateClient().GetAsync("/swagger/v1/swagger.json");

        Assert.True(response.IsSuccessStatusCode);
    }

    private static void AssertStartupFails(Action<Dictionary<string, string>> customizeSettings, string expectedMessage)
    {
        using var factory = DividerApiFactory.Create("Testing", customizeSettings);

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        var messages = AllMessages(exception);
        Assert.Contains(messages, message => message.Contains(expectedMessage));
    }

    private static List<string> AllMessages(Exception exception)
    {
        var messages = new List<string>();

        for (var current = exception; current is not null; current = current.InnerException)
        {
            messages.Add(current.Message);

            if (current is AggregateException aggregate)
            {
                messages.AddRange(aggregate.InnerExceptions.SelectMany(AllMessages));
            }
        }

        return messages;
    }
}
