using Divider.Infrastructure;
using Divider.Services;
using Divider.Services.Interfaces;
using Divider.Services.Splitting;

namespace Divider.Extensions;

public static class ApplicationServicesExtensions
{
    /// <summary>
    /// Registra os services da aplicação e o tratamento de erros em ProblemDetails.
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IExpenseService, ExpenseService>();
        services.AddScoped<IMemberService, MemberService>();

        services.AddSingleton<IBalanceCalculatorService, BalanceCalculatorService>();
        services.AddSingleton<ISplitStrategy, EqualSplitStrategy>();

        services.AddProblemDetails();
        services.AddExceptionHandler<DomainExceptionHandler>();

        return services;
    }
}
