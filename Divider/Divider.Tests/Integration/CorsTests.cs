using System.Net;

namespace Divider.Tests.Integration;

public class CorsTests(DividerApiFactory factory) : IClassFixture<DividerApiFactory>
{
    [Fact]
    public async Task Preflight_OrigemConfigurada_EhLiberada()
    {
        var response = await SendPreflightAsync(factory.CreateClient(), DividerApiFactory.AllowedOrigin);

        Assert.Equal(DividerApiFactory.AllowedOrigin, AllowedOriginHeader(response));
    }

    [Fact]
    public async Task Preflight_OrigemConfiguradaComOutraCaixa_EhLiberada()
    {
        var origin = DividerApiFactory.AllowedOrigin.ToUpperInvariant();

        var response = await SendPreflightAsync(factory.CreateClient(), origin);

        Assert.Equal(origin, AllowedOriginHeader(response));
    }

    [Theory]
    [InlineData("https://site-qualquer.com")]
    [InlineData("http://localhost:5173")]
    public async Task Preflight_OrigemNaoConfigurada_NaoEhLiberada(string origin)
    {
        var response = await SendPreflightAsync(factory.CreateClient(), origin);

        Assert.Null(AllowedOriginHeader(response));
    }

    [Fact]
    public async Task Preflight_EmDevelopment_QualquerPortaDoLocalhostEhLiberada()
    {
        using var developmentFactory = DividerApiFactory.Create("Development");

        var response = await SendPreflightAsync(developmentFactory.CreateClient(), "http://localhost:53123");

        Assert.Equal("http://localhost:53123", AllowedOriginHeader(response));
    }

    private static Task<HttpResponseMessage> SendPreflightAsync(HttpClient client, string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/groups");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        return client.SendAsync(request);
    }

    private static string? AllowedOriginHeader(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values) ? values.Single() : null;
}
