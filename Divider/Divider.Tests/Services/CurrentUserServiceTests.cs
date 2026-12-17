using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Divider.Exceptions;
using Divider.Services;
using Microsoft.AspNetCore.Http;

namespace Divider.Tests.Services;

public class CurrentUserServiceTests
{
    [Fact]
    public void UserId_ClaimSubValida_RetornaOId()
    {
        var userId = Guid.NewGuid();
        var service = CreateService(new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()));

        Assert.Equal(userId, service.UserId);
    }

    [Fact]
    public void UserId_SemClaimSub_LancaUnauthorized()
    {
        var service = CreateService(new Claim(JwtRegisteredClaimNames.Email, "ana@email.com"));

        Assert.Throws<UnauthorizedException>(() => service.UserId);
    }

    [Fact]
    public void UserId_ClaimSubQueNaoEhGuid_LancaUnauthorized()
    {
        var service = CreateService(new Claim(JwtRegisteredClaimNames.Sub, "nao-eh-guid"));

        Assert.Throws<UnauthorizedException>(() => service.UserId);
    }

    [Fact]
    public void UserId_SemHttpContext_LancaUnauthorized()
    {
        var service = new CurrentUserService(new HttpContextAccessor());

        Assert.Throws<UnauthorizedException>(() => service.UserId);
    }

    private static CurrentUserService CreateService(params Claim[] claims)
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")),
        };

        return new CurrentUserService(new HttpContextAccessor { HttpContext = httpContext });
    }
}
