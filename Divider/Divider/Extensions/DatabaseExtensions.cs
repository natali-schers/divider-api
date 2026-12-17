using Divider.Data;
using Divider.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Divider.Extensions;

public static class DatabaseExtensions
{
    /// <summary>
    /// Registra o DbContext do PostgreSQL e o health check do banco.
    /// A API não sobe se a connection string não estiver configurada.
    /// </summary>
    public static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                options.ConnectionString = configuration.GetConnectionString(DatabaseOptions.ConnectionStringName) ?? string.Empty)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                $"ConnectionStrings:{DatabaseOptions.ConnectionStringName} não configurada.")
            .ValidateOnStart();

        services.AddDbContext<DividerDbContext>((serviceProvider, options) =>
            options.UseNpgsql(serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));

        services.AddHealthChecks()
            .AddDbContextCheck<DividerDbContext>();

        return services;
    }
}
