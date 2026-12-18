using Divider.Exceptions;
using Divider.Services;
using Divider.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Divider.Tests.Services;

public class MemberServiceTests : DatabaseTestBase
{
    private MemberService CreateService() => new(CreateContext(), CurrentUser);

    [Fact]
    public async Task GetPendingInvitesAsync_RetornaSoConvitesNaoReivindicadosDoEmailDoUsuario()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var bruno = AddUser("Bruno", "bruno@email.com");
        var viagem = AddGroup("Viagem", [ana], "bruno@email.com");
        AddGroup("Casa", [ana], "carla@email.com");
        AddGroup("Trabalho", [ana, bruno], "x@email.com");
        CurrentUser.UserId = bruno.Id;

        var invites = await CreateService().GetPendingInvitesAsync();

        var invite = Assert.Single(invites);
        Assert.Equal(viagem.Id, invite.GroupId);
        Assert.Equal("Viagem", invite.GroupName);
    }

    [Fact]
    public async Task ClaimAsync_ConviteDoUsuario_VinculaOMembroAConta()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var bruno = AddUser("Bruno", "bruno@email.com");
        var group = AddGroup("Viagem", [ana], "bruno@email.com");
        var invite = group.Members.Single(m => m.InviteEmail == "bruno@email.com");
        CurrentUser.UserId = bruno.Id;

        await CreateService().ClaimAsync(invite.Id);

        using var context = CreateContext();
        var member = await context.Members.SingleAsync(m => m.Id == invite.Id);
        Assert.Equal(bruno.Id, member.UserId);
        Assert.Null(member.InviteEmail);
    }

    [Fact]
    public async Task ClaimAsync_ConviteDeOutroEmail_LancaForbidden()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var group = AddGroup("Viagem", [ana], "carla@email.com");
        CurrentUser.UserId = AddUser("Bruno", "bruno@email.com").Id;

        await Assert.ThrowsAsync<ForbiddenException>(
            () => CreateService().ClaimAsync(group.Members.Single(m => m.UserId is null).Id));
    }

    [Fact]
    public async Task ClaimAsync_MembroInexistente_LancaNotFound()
    {
        CurrentUser.UserId = AddUser("Bruno", "bruno@email.com").Id;

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ClaimAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ClaimAsync_UsuarioQueNaoExisteMais_LancaUnauthorized()
    {
        CurrentUser.UserId = Guid.NewGuid();

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().ClaimAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ClaimAsync_UsuarioJaParticipaDoGrupo_LancaConflictENaoAlteraOConvite()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var bruno = AddUser("Bruno", "bruno@email.com");
        var group = AddGroup("Viagem", [ana, bruno], "bruno@email.com");
        var invite = group.Members.Single(m => m.UserId is null);
        CurrentUser.UserId = bruno.Id;

        await Assert.ThrowsAsync<ConflictException>(() => CreateService().ClaimAsync(invite.Id));

        using var context = CreateContext();
        var member = await context.Members.SingleAsync(m => m.Id == invite.Id);
        Assert.Null(member.UserId);
        Assert.Equal("bruno@email.com", member.InviteEmail);
    }

    [Fact]
    public async Task GetPendingInvitesAsync_IgnoraConvitesDeGruposEmQueOUsuarioJaParticipa()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var bruno = AddUser("Bruno", "bruno@email.com");
        AddGroup("Já participa", [ana, bruno], "bruno@email.com");
        var casa = AddGroup("Casa", [ana], "bruno@email.com");
        CurrentUser.UserId = bruno.Id;

        var invites = await CreateService().GetPendingInvitesAsync();

        var invite = Assert.Single(invites);
        Assert.Equal(casa.Id, invite.GroupId);
    }
}
