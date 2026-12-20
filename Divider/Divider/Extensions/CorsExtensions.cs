using Divider.Infrastructure;
using Divider.Options;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace Divider.Extensions;

public static class CorsExtensions
{
    public const string PolicyName = "DividerApp";

    /// <summary>
    /// Libera o acesso pelo navegador só para as origens da seção "Cors".
    /// Em Development, qualquer porta do localhost também é aceita (o Flutter web usa portas aleatórias).
    /// Fora de Development, a API não sobe sem ao menos uma origem configurada.
    /// </summary>
    public static IServiceCollection AddCorsPolicy(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddOptions<CorsPolicyOptions>()
            .BindConfiguration(CorsPolicyOptions.SectionName)
            .Validate(
                options => environment.IsDevelopment() || options.AllowedOrigins.Length > 0,
                "Cors:AllowedOrigins não configurado. Informe ao menos a origem do app web.")
            .Validate(
                options => options.AllowedOrigins.All(IsValidOrigin),
                "Cors:AllowedOrigins tem uma origem inválida. Use esquema + domínio, sem caminho e sem barra no final (ex.: https://divider.vercel.app).")
            .ValidateOnStart();

        services.AddCors();

        services.AddOptions<CorsOptions>()
            .Configure<IOptions<CorsPolicyOptions>>((cors, corsPolicyOptions) =>
            {
                var allowedOrigins = new HashSet<string>(
                    corsPolicyOptions.Value.AllowedOrigins,
                    StringComparer.OrdinalIgnoreCase);

                var allowLocalhost = environment.IsDevelopment();

                cors.AddPolicy(PolicyName, policy => policy
                    .SetIsOriginAllowed(origin => allowedOrigins.Contains(origin) || (allowLocalhost && IsLocalhost(origin)))
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders(CustomHeaders.TotalCount));
            });

        return services;
    }

    private static bool IsValidOrigin(string origin)
    {
        return Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            && uri.PathAndQuery == "/"
            && !origin.EndsWith('/');
    }

    private static bool IsLocalhost(string origin)
    {
        return Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback;
    }
}
