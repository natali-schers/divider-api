using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace Divider.Tests.Integration;

public class ErrorResponseTests(DividerApiFactory factory) : IClassFixture<DividerApiFactory>
{
    [Fact]
    public async Task TokenSemSub_Retorna401ComProblemDetailsEMensagem()
    {
        var client = factory.CreateClient();
        var token = DividerApiFactory.CreateToken(new Claim(JwtRegisteredClaimNames.Email, "ana@email.com"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Accept.ParseAdd("*/*");

        var response = await client.GetAsync("/api/groups");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(401, problem.Status);
        Assert.Equal("Token inválido: ID de usuário não encontrado.", problem.Detail);
    }

    [Fact]
    public async Task ErroInesperado_Retorna500ComProblemDetailsSemDetalhesInternos()
    {
        // A connection string de teste aponta para um banco inexistente,
        // então a consulta falha com uma exceção que não é de domínio.
        var client = factory.CreateClient();
        var token = DividerApiFactory.CreateToken(
            new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/groups");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Npgsql", body);
        Assert.DoesNotContain("Exception", body);
    }

    [Fact]
    public async Task SemToken_Retorna401ComProblemDetails()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/groups");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Health_Retorna200()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
