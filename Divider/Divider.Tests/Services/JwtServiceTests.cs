using System.IdentityModel.Tokens.Jwt;
using Divider.Models;
using Divider.Options;
using Divider.Services;
using Divider.Tests.Support;

namespace Divider.Tests.Services;

public class JwtServiceTests
{
    [Fact]
    public void GenerateToken_UsaAsConfiguracoesDoJwtOptionsEAHoraDoTimeProvider()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Key = "chave-de-teste-para-o-jwt-service-32-bytes",
            Issuer = "DividerApi",
            Audience = "DividerApp",
            ExpiresInMinutes = 30,
        });
        var time = new FakeTimeProvider();
        var user = new User { Id = Guid.NewGuid(), Name = "Ana", Email = "ana@email.com", PasswordHash = "hash" };

        var token = new JwtSecurityTokenHandler().ReadJwtToken(new JwtService(options, time).GenerateToken(user));

        Assert.Equal("DividerApi", token.Issuer);
        Assert.Equal(["DividerApp"], token.Audiences);
        Assert.Equal(user.Id.ToString(), token.Subject);
        Assert.Equal(time.GetUtcNow().UtcDateTime.AddMinutes(30), token.ValidTo);
    }
}
