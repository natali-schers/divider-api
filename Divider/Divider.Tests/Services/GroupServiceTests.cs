using Divider.DTOs.Group;
using Divider.DTOs.Member;
using Divider.Exceptions;
using Divider.Services;
using Divider.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Divider.Tests.Services;

public class GroupServiceTests : DatabaseTestBase
{
    private GroupService CreateService() => new(CreateContext(), CurrentUser);

    [Fact]
    public async Task GetAllAsync_RetornaSoOsGruposDoUsuarioComOsMembros()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var bruno = AddUser("Bruno", "bruno@email.com");
        var grupoDaAna = AddGroup("Viagem", [ana], "carla@email.com");
        AddGroup("Grupo do Bruno", [bruno], "outro@email.com");
        CurrentUser.UserId = ana.Id;

        var groups = await CreateService().GetAllAsync();

        var group = Assert.Single(groups);
        Assert.Equal(grupoDaAna.Id, group.Id);
        Assert.Equal(2, group.Members.Count);
        Assert.Contains(group.Members, m => m.User?.Email == "ana@email.com");
        Assert.Contains(group.Members, m => m.User is null && m.InviteEmail == "carla@email.com");
    }

    [Fact]
    public async Task GetByIdAsync_Membro_RetornaOGrupoComOsUsuarios()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var bruno = AddUser("Bruno", "bruno@email.com");
        var group = AddGroup("Viagem", [ana, bruno]);
        CurrentUser.UserId = bruno.Id;

        var dto = await CreateService().GetByIdAsync(group.Id);

        Assert.Equal("Viagem", dto.Name);
        Assert.Equal(["Ana", "Bruno"], dto.Members.Select(m => m.User!.Name).Order());
    }

    [Fact]
    public async Task GetByIdAsync_GrupoInexistente_LancaNotFound()
    {
        CurrentUser.UserId = AddUser("Ana", "ana@email.com").Id;

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByIdAsync_UsuarioNaoParticipa_LancaForbidden()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var group = AddGroup("Viagem", [ana], "carla@email.com");
        CurrentUser.UserId = AddUser("Bruno", "bruno@email.com").Id;

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().GetByIdAsync(group.Id));
    }

    [Fact]
    public async Task CreateAsync_NormalizaEIgnoraEmailsVaziosRepetidosEDoCriador()
    {
        var ana = AddUser("Ana", "ana@email.com");
        CurrentUser.UserId = ana.Id;

        var dto = await CreateService().CreateAsync(new CreateGroupDto
        {
            Name = "Viagem",
            Members =
            [
                new CreateMemberDto { InviteEmail = " Bruno@Email.com " },
                new CreateMemberDto { InviteEmail = "bruno@email.com" },
                new CreateMemberDto { InviteEmail = "" },
                new CreateMemberDto { InviteEmail = "ana@email.com" },
                new CreateMemberDto { InviteEmail = "carla@email.com" },
            ],
        });

        Assert.Equal(3, dto.Members.Count);

        var creator = Assert.Single(dto.Members, m => m.User is not null);
        Assert.Equal(ana.Id, creator.User!.Id);
        Assert.Equal(
            ["bruno@email.com", "carla@email.com"],
            dto.Members.Where(m => m.User is null).Select(m => m.InviteEmail).Order());

        using var context = CreateContext();
        Assert.Equal(3, await context.Members.CountAsync(m => m.GroupId == dto.Id));
    }

    [Fact]
    public async Task CreateAsync_SemConvidadosValidos_LancaBusinessRule()
    {
        CurrentUser.UserId = AddUser("Ana", "ana@email.com").Id;

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(new CreateGroupDto
        {
            Name = "Viagem",
            Members = [new CreateMemberDto { InviteEmail = "ana@email.com" }],
        }));
    }

    [Fact]
    public async Task CreateAsync_NomeVazio_LancaBusinessRule()
    {
        CurrentUser.UserId = AddUser("Ana", "ana@email.com").Id;

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(new CreateGroupDto
        {
            Name = "  ",
            Members = [new CreateMemberDto { InviteEmail = "bruno@email.com" }],
        }));
    }

    [Fact]
    public async Task DeleteAsync_SemDespesas_RemoveOGrupoEOsMembros()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var group = AddGroup("Viagem", [ana], "bruno@email.com");
        CurrentUser.UserId = ana.Id;

        await CreateService().DeleteAsync(group.Id);

        using var context = CreateContext();
        Assert.False(await context.Groups.AnyAsync(g => g.Id == group.Id));
        Assert.False(await context.Members.AnyAsync(m => m.GroupId == group.Id));
    }

    [Fact]
    public async Task DeleteAsync_ComDespesas_LancaBusinessRule()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var group = AddGroup("Viagem", [ana], "bruno@email.com");
        AddExpense(group, MemberOf(group, ana), 50m);
        CurrentUser.UserId = ana.Id;

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(group.Id));
    }

    [Fact]
    public async Task DeleteAsync_UsuarioNaoParticipa_LancaForbidden()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var group = AddGroup("Viagem", [ana], "carla@email.com");
        CurrentUser.UserId = AddUser("Bruno", "bruno@email.com").Id;

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().DeleteAsync(group.Id));
    }
}
