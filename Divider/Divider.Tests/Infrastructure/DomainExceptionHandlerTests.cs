using System.Text.Json;
using Divider.Exceptions;
using Divider.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Divider.Tests.Infrastructure;

public class DomainExceptionHandlerTests
{
    public static TheoryData<DomainException, int> DomainExceptions => new()
    {
        { new NotFoundException("Grupo não encontrado."), StatusCodes.Status404NotFound },
        { new ForbiddenException("Você não participa deste grupo."), StatusCodes.Status403Forbidden },
        { new ConflictException("Já existe uma conta com esse email."), StatusCodes.Status409Conflict },
        { new BusinessRuleException("Informe um nome de grupo."), StatusCodes.Status400BadRequest },
        { new UnauthorizedException("Email ou senha inválidos."), StatusCodes.Status401Unauthorized },
    };

    [Theory]
    [MemberData(nameof(DomainExceptions))]
    public async Task TryHandleAsync_DomainException_EscreveProblemDetailsComStatusEMensagem(
        DomainException exception,
        int expectedStatus)
    {
        var (handler, httpContext) = CreateHandler();

        var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(expectedStatus, httpContext.Response.StatusCode);
        Assert.StartsWith("application/problem+json", httpContext.Response.ContentType);

        var body = await ReadJsonAsync(httpContext);
        Assert.Equal(expectedStatus, body.GetProperty("status").GetInt32());
        Assert.Equal(exception.Message, body.GetProperty("detail").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("title").GetString()));
    }

    [Fact]
    public async Task TryHandleAsync_OutraExcecao_NaoTrata()
    {
        var (handler, httpContext) = CreateHandler();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new InvalidOperationException("Erro inesperado"),
            CancellationToken.None);

        Assert.False(handled);
        Assert.Equal(0, httpContext.Response.Body.Length);
    }

    #region Helpers

    private static (DomainExceptionHandler Handler, HttpContext HttpContext) CreateHandler()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails()
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.Response.Body = new MemoryStream();

        var handler = new DomainExceptionHandler(services.GetRequiredService<IProblemDetailsService>());

        return (handler, httpContext);
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpContext httpContext)
    {
        httpContext.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(httpContext.Response.Body);
        return document.RootElement.Clone();
    }

    #endregion
}
