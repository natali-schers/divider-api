using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace Divider.Tests.Integration;

/// <summary>
/// Confere o que o app recebe quando a entrada é inválida. A validação acontece
/// antes do controller, então nenhuma destas requisições chega ao banco.
/// </summary>
public class ValidationResponseTests(DividerApiFactory factory) : IClassFixture<DividerApiFactory>
{
    [Fact]
    public async Task Register_CamposInvalidos_Retorna400ComMensagensEmPortugues()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new
        {
            name = "",
            email = "ana",
            password = "123",
        });

        var messages = await AssertValidationErrorAsync(response);
        Assert.Contains("Informe o seu nome.", messages);
        Assert.Contains("Informe um e-mail válido.", messages);
        Assert.Contains("A senha deve ter ao menos 6 caracteres.", messages);
    }

    [Fact]
    public async Task Register_CorpoSemCampos_Retorna400ComMensagensEmPortugues()
    {
        var response = await PostJsonAsync(factory.CreateClient(), "/api/auth/register", "{}");

        var messages = await AssertValidationErrorAsync(response);
        Assert.Contains("Informe o seu nome.", messages);
        Assert.Contains("Informe o e-mail.", messages);
        Assert.Contains("Informe a senha.", messages);
        Assert.DoesNotContain(messages, m => m.Contains("JSON", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CreateGroup_EmailDeConvidadoInvalido_Retorna400ComAMensagemDoConvidado()
    {
        var client = CreateAuthenticatedClient();

        var response = await client.PostAsJsonAsync("/api/groups", new
        {
            name = "Viagem",
            members = new[] { new { inviteEmail = "bruno" } },
        });

        var messages = await AssertValidationErrorAsync(response);
        Assert.Contains("Informe um e-mail válido para o convidado.", messages);
    }

    [Fact]
    public async Task CreateExpense_ValorETipoInvalidos_Retorna400ComMensagensEmPortugues()
    {
        var client = CreateAuthenticatedClient();

        var response = await PostJsonAsync(client, $"/api/groups/{Guid.NewGuid()}/expenses", """
            { "description": "Mercado", "amount": 10.005, "paidByMemberId": "00000000-0000-0000-0000-000000000001", "splitType": 99 }
            """);

        var messages = await AssertValidationErrorAsync(response);
        Assert.Contains("O valor deve ter no máximo 2 casas decimais.", messages);
        Assert.Contains("Tipo de divisão inválido.", messages);
    }

    [Fact]
    public async Task CreateExpense_SplitTypeComoTexto_EhAceitoSemDiferenciarMaiusculas()
    {
        // O app envia "equal". Com o corpo válido, a requisição passa da validação
        // e só falha ao acessar o banco de teste, que não existe (500).
        var client = CreateAuthenticatedClient();

        var response = await PostJsonAsync(client, $"/api/groups/{Guid.NewGuid()}/expenses", """
            { "description": "Mercado", "amount": 10, "paidByMemberId": "00000000-0000-0000-0000-000000000001", "splitType": "equal" }
            """);

        Assert.NotEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetExpenses_PaginacaoInvalida_Retorna400ComMensagensEmPortugues()
    {
        var client = CreateAuthenticatedClient();

        var response = await client.GetAsync($"/api/groups/{Guid.NewGuid()}/expenses?page=0&pageSize=500");

        var messages = await AssertValidationErrorAsync(response);
        Assert.Contains("A página deve ser maior que zero.", messages);
        Assert.Contains("O tamanho da página deve estar entre 1 e 100.", messages);
    }

    #region Helpers

    private HttpClient CreateAuthenticatedClient()
    {
        var client = factory.CreateClient();
        var token = DividerApiFactory.CreateToken(new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string url, string json) =>
        client.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));

    /// <summary>
    /// Confere que a resposta é um 400 ProblemDetails e devolve todas as mensagens de <c>errors</c>.
    /// </summary>
    private static async Task<List<string>> AssertValidationErrorAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("errors")
            .EnumerateObject()
            .SelectMany(field => field.Value.EnumerateArray().Select(message => message.GetString()!))
            .ToList();
    }

    #endregion
}
