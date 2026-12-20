using Divider.DTOs.Auth;
using Divider.Exceptions;
using Divider.Models;
using Divider.Services;
using Divider.Services.Interfaces;
using Divider.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Divider.Tests.Services;

public class AuthServiceTests : DatabaseTestBase
{
    private AuthService CreateService() => new(CreateContext(), new FakeJwtService(), Time);

    [Fact]
    public async Task RegisterAsync_NovaConta_SalvaComEmailNormalizadoESenhaComHash()
    {
        var response = await CreateService().RegisterAsync(new RegisterUserDto
        {
            Name = " Ana ",
            Email = " Ana@Email.com ",
            Password = "senha123",
        });

        Assert.Equal("token-de-teste", response.Token);
        Assert.Equal("Ana", response.User.Name);
        Assert.Equal("ana@email.com", response.User.Email);

        using var context = CreateContext();
        var user = await context.Users.SingleAsync();
        Assert.NotEqual("senha123", user.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("senha123", user.PasswordHash));
        Assert.Equal(Time.GetUtcNow().UtcDateTime, user.CreatedAt);
    }

    [Fact]
    public async Task RegisterAsync_EmailJaCadastrado_LancaConflict()
    {
        AddUser("Ana", "ana@email.com");

        await Assert.ThrowsAsync<ConflictException>(() => CreateService().RegisterAsync(new RegisterUserDto
        {
            Name = "Outra Ana",
            Email = "ANA@email.com",
            Password = "senha123",
        }));
    }

    [Fact]
    public async Task LoginAsync_CredenciaisCorretas_RetornaTokenEUsuario()
    {
        var ana = AddUser("Ana", "ana@email.com");

        var response = await CreateService().LoginAsync(new LoginDto { Email = "Ana@Email.com", Password = "senha123" });

        Assert.Equal("token-de-teste", response.Token);
        Assert.Equal(ana.Id, response.User.Id);
    }

    [Theory]
    [InlineData("ana@email.com", "senha-errada")]
    [InlineData("naoexiste@email.com", "senha123")]
    public async Task LoginAsync_CredenciaisInvalidas_LancaUnauthorized(string email, string password)
    {
        AddUser("Ana", "ana@email.com");

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => CreateService().LoginAsync(new LoginDto { Email = email, Password = password }));
    }

    private sealed class FakeJwtService : IJwtService
    {
        public string GenerateToken(User user) => "token-de-teste";
    }
}
