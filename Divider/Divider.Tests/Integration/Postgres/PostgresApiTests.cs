using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Divider.DTOs.Auth;
using Divider.DTOs.Expense;
using Divider.DTOs.Group;
using Divider.DTOs.Member;
using Divider.DTOs.User;
using Divider.Infrastructure;
using Divider.Models;
using Microsoft.EntityFrameworkCore;

namespace Divider.Tests.Integration.Postgres;

/// <summary>
/// Testes ponta a ponta contra um Postgres real: cobrem as migrations, as restrições
/// do banco (que o SQLite dos outros testes não aplica) e o fluxo usado pelo app.
/// </summary>
[Collection(PostgresCollection.Name)]
public class PostgresApiTests(PostgresApiFixture fixture)
{
    /// <summary>
    /// A API devolve enums como texto (ex.: "Equal").
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    [Fact]
    public async Task Migrations_AplicadasSemPendencias()
    {
        await using var scope = fixture.CreateScope(out var context);

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task HealthCheck_ComOBancoNoAr_RetornaHealthy()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task FluxoCompleto_CadastroGrupoConviteDespesaEAcerto()
    {
        var (ana, anaClient) = await RegisterAsync("Ana");
        var (bruno, brunoClient) = await RegisterAsync("Bruno");

        // Ana cria o grupo convidando o Bruno.
        var createGroup = await anaClient.PostAsJsonAsync("/api/groups", new
        {
            name = "Viagem",
            members = new[] { new { inviteEmail = bruno.Email } },
        });
        Assert.Equal(HttpStatusCode.Created, createGroup.StatusCode);
        var group = (await createGroup.Content.ReadFromJsonAsync<GroupDto>())!;

        // Bruno vê o convite e o reivindica.
        var invites = await brunoClient.GetFromJsonAsync<List<PendingInviteDto>>("/api/members/pending-invites");
        var invite = Assert.Single(invites!);
        Assert.Equal(group.Id, invite.GroupId);

        var claim = await brunoClient.PostAsync($"/api/members/{invite.MemberId}/claim", content: null);
        Assert.Equal(HttpStatusCode.NoContent, claim.StatusCode);
        Assert.Empty((await brunoClient.GetFromJsonAsync<List<PendingInviteDto>>("/api/members/pending-invites"))!);

        // Ana paga 90 e a divisão é igual entre os dois.
        var anaMemberId = group.Members.Single(m => m.User?.Id == ana.Id).Id;
        var brunoMemberId = invite.MemberId;

        var createExpense = await anaClient.PostAsJsonAsync($"/api/groups/{group.Id}/expenses", new
        {
            description = "Hotel",
            amount = 90m,
            paidByMemberId = anaMemberId,
            splitType = "equal",
        });
        Assert.Equal(HttpStatusCode.Created, createExpense.StatusCode);

        var expenses = await brunoClient.GetAsync($"/api/groups/{group.Id}/expenses");
        Assert.Equal("1", expenses.Headers.GetValues(CustomHeaders.TotalCount).Single());
        var expense = Assert.Single((await expenses.Content.ReadFromJsonAsync<List<ExpenseDto>>(JsonOptions))!);
        Assert.Equal(90m, expense.Amount);
        Assert.All(expense.Splits, s => Assert.Equal(45m, s.Amount));

        var settlements = await brunoClient.GetFromJsonAsync<List<SettlementDto>>(
            $"/api/groups/{group.Id}/expenses/settlements");
        var settlement = Assert.Single(settlements!);
        Assert.Equal(brunoMemberId, settlement.FromMemberId);
        Assert.Equal(anaMemberId, settlement.ToMemberId);
        Assert.Equal(45m, settlement.Amount);
    }

    [Fact]
    public async Task GetExpenses_ComPaginacao_RetornaAPaginaEOTotalNoHeader()
    {
        var (ana, anaClient) = await RegisterAsync("Ana");
        var group = await CreateGroupAsync(anaClient);
        var anaMemberId = group.Members.Single(m => m.User?.Id == ana.Id).Id;

        foreach (var description in new[] { "Primeira", "Segunda", "Terceira" })
        {
            var response = await anaClient.PostAsJsonAsync($"/api/groups/{group.Id}/expenses", new
            {
                description,
                amount = 10m,
                paidByMemberId = anaMemberId,
                splitType = "equal",
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var page = await anaClient.GetAsync($"/api/groups/{group.Id}/expenses?page=2&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("3", page.Headers.GetValues(CustomHeaders.TotalCount).Single());
        var expense = Assert.Single((await page.Content.ReadFromJsonAsync<List<ExpenseDto>>(JsonOptions))!);
        Assert.Equal("Terceira", expense.Description);
    }

    [Fact]
    public async Task Claim_UsuarioJaParticipaDoGrupo_Retorna409()
    {
        var (_, anaClient) = await RegisterAsync("Ana");
        var (bruno, brunoClient) = await RegisterAsync("Bruno");
        var group = await CreateGroupAsync(anaClient, bruno.Email);

        var invite = Assert.Single((await brunoClient.GetFromJsonAsync<List<PendingInviteDto>>("/api/members/pending-invites"))!);
        await brunoClient.PostAsync($"/api/members/{invite.MemberId}/claim", content: null);

        // Um segundo convite para o mesmo e-mail no mesmo grupo.
        var secondInviteId = Guid.NewGuid();
        await using (var scope = fixture.CreateScope(out var context))
        {
            context.Members.Add(new Member { Id = secondInviteId, GroupId = group.Id, InviteEmail = bruno.Email });
            await context.SaveChangesAsync();
        }

        var response = await brunoClient.PostAsync($"/api/members/{secondInviteId}/claim", content: null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Banco_RecusaOMesmoUsuarioDuasVezesNoGrupo()
    {
        var (ana, anaClient) = await RegisterAsync("Ana");
        var group = await CreateGroupAsync(anaClient);

        await using var scope = fixture.CreateScope(out var context);
        context.Members.Add(new Member { Id = Guid.NewGuid(), GroupId = group.Id, UserId = ana.Id });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Banco_RecusaTextoMaiorQueOLimiteDaColuna()
    {
        await using var scope = fixture.CreateScope(out var context);
        context.Groups.Add(new Group { Id = Guid.NewGuid(), Name = new string('a', 101) });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    #region Helpers

    /// <summary>
    /// Cadastra um usuário com e-mail único e devolve um cliente já autenticado.
    /// </summary>
    private async Task<(UserDto User, HttpClient Client)> RegisterAsync(string name)
    {
        var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name,
            email = $"{name.ToLowerInvariant()}-{Guid.NewGuid():N}@email.com",
            password = "senha123",
        });
        response.EnsureSuccessStatusCode();

        var auth = (await response.Content.ReadFromJsonAsync<AuthResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (auth.User, client);
    }

    private static async Task<GroupDto> CreateGroupAsync(HttpClient client, string? inviteEmail = null)
    {
        var response = await client.PostAsJsonAsync("/api/groups", new
        {
            name = "Grupo",
            members = new[] { new { inviteEmail = inviteEmail ?? $"convidado-{Guid.NewGuid():N}@email.com" } },
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<GroupDto>())!;
    }

    #endregion
}
