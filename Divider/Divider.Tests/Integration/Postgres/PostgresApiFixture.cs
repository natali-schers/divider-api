using Divider.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Divider.Tests.Integration.Postgres;

/// <summary>
/// Sobe um Postgres de verdade num container, aplica as migrations e liga a API nele.
/// É compartilhado por todos os testes da coleção "Postgres"; cada teste usa
/// e-mails próprios para não depender dos dados dos outros.
/// Precisa de Docker: roda no GitHub Actions.
/// </summary>
public sealed class PostgresApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public DividerApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        Factory = DividerApiFactory.Create("Testing", settings =>
            settings["ConnectionStrings:DefaultConnection"] = _container.GetConnectionString());

        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DividerDbContext>();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _container.DisposeAsync();
    }

    /// <summary>
    /// Cria um contexto ligado ao banco do container, para preparar ou conferir dados.
    /// </summary>
    public AsyncServiceScope CreateScope(out DividerDbContext context)
    {
        var scope = Factory.Services.CreateAsyncScope();
        context = scope.ServiceProvider.GetRequiredService<DividerDbContext>();
        return scope;
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresApiFixture>
{
    public const string Name = "Postgres";
}
