using Divider.Controllers;
using Microsoft.Extensions.DependencyInjection;

namespace Divider.Tests.Integration;

public class DependencyInjectionTests(DividerApiFactory factory) : IClassFixture<DividerApiFactory>
{
    public static TheoryData<Type> Controllers => new()
    {
        typeof(AuthController),
        typeof(GroupsController),
        typeof(ExpensesController),
        typeof(MembersController),
        typeof(HealthController),
    };

    [Theory]
    [MemberData(nameof(Controllers))]
    public void Controller_TodasAsDependenciasEstaoRegistradas(Type controllerType)
    {
        using var scope = factory.Services.CreateScope();

        var controller = ActivatorUtilities.CreateInstance(scope.ServiceProvider, controllerType);

        Assert.NotNull(controller);
    }
}
