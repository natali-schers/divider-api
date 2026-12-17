using System.Net;

namespace Divider.Tests.Integration;

public class HealthCheckTests(DividerApiFactory factory) : IClassFixture<DividerApiFactory>
{
    [Fact]
    public async Task Health_BancoForaDoAr_Retorna503SemExigirLogin()
    {
        // O banco de teste não existe, então a checagem do banco falha.
        // O 503 (e não 401) mostra que o endpoint é público e que o banco é verificado.
        var response = await factory.CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_RotaNaoDiferenciaMaiusculas()
    {
        // A rota antiga vinha de [Route("api/[controller]")] e aparecia como /api/Health.
        var response = await factory.CreateClient().GetAsync("/api/Health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
