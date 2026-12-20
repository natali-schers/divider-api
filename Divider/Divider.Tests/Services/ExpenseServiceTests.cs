using Divider.DTOs.Common;
using Divider.DTOs.Expense;
using Divider.Exceptions;
using Divider.Models;
using Divider.Services;
using Divider.Services.Splitting;
using Divider.Tests.Support;
using Divider.Validation;
using Microsoft.EntityFrameworkCore;

namespace Divider.Tests.Services;

public class ExpenseServiceTests : DatabaseTestBase
{
    private readonly User _ana;
    private readonly User _bruno;
    private readonly Group _group;

    public ExpenseServiceTests()
    {
        _ana = AddUser("Ana", "ana@email.com");
        _bruno = AddUser("Bruno", "bruno@email.com");
        _group = AddGroup("Viagem", [_ana, _bruno], "carla@email.com");
        CurrentUser.UserId = _ana.Id;
    }

    private ExpenseService CreateService() =>
        new(CreateContext(), CurrentUser, new BalanceCalculatorService(), [new EqualSplitStrategy()], Time);

    [Fact]
    public async Task CreateAsync_DivideIgualmenteEntreTodosOsMembrosInclusiveConvidados()
    {
        var dto = await CreateService().CreateAsync(_group.Id, new CreateExpenseDto
        {
            Description = " Mercado ",
            Amount = 90m,
            PaidByMemberId = MemberOf(_group, _ana).Id,
            SplitType = SplitType.Equal,
        });

        Assert.Equal("Mercado", dto.Description);
        Assert.Equal(SplitType.Equal, dto.SplitType);
        Assert.Equal(3, dto.Splits.Count);
        Assert.All(dto.Splits, s => Assert.Equal(30m, s.Amount));
        Assert.Equal(_group.Members.Select(m => m.Id).Order(), dto.Splits.Select(s => s.MemberId).Order());

        using var context = CreateContext();
        var saved = await context.Expenses.Include(e => e.Splits).SingleAsync(e => e.Id == dto.Id);
        Assert.Equal(90m, saved.Splits.Sum(s => s.Amount));
    }

    [Fact]
    public async Task CreateAsync_PagadorDeOutroGrupo_LancaBusinessRule()
    {
        var otherGroup = AddGroup("Outro", [_bruno], "x@email.com");

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(_group.Id, new CreateExpenseDto
        {
            Description = "Mercado",
            Amount = 90m,
            PaidByMemberId = MemberOf(otherGroup, _bruno).Id,
        }));
    }

    [Fact]
    public async Task CreateAsync_SemPagadorInformado_LancaBusinessRule()
    {
        // Sem o campo no JSON, o PaidByMemberId chega como Guid.Empty.
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(_group.Id, new CreateExpenseDto
        {
            Description = "Mercado",
            Amount = 90m,
        }));
    }

    [Fact]
    public async Task CreateAsync_TipoDeDivisaoSemEstrategiaRegistrada_LancaBusinessRule()
    {
        var service = new ExpenseService(CreateContext(), CurrentUser, new BalanceCalculatorService(), [], Time);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(_group.Id, new CreateExpenseDto
        {
            Description = "Mercado",
            Amount = 90m,
            PaidByMemberId = MemberOf(_group, _ana).Id,
            SplitType = SplitType.Equal,
        }));
    }

    [Fact]
    public async Task GetAllAsync_RetornaSoAsDespesasDoGrupo()
    {
        var expense = AddExpense(_group, MemberOf(_group, _ana), 30m);
        var otherGroup = AddGroup("Outro", [_ana], "x@email.com");
        AddExpense(otherGroup, MemberOf(otherGroup, _ana), 10m);

        var expenses = await CreateService().GetAllAsync(_group.Id);

        Assert.Equal(1, expenses.TotalCount);
        var dto = Assert.Single(expenses.Items);
        Assert.Equal(expense.Id, dto.Id);
        Assert.Equal(3, dto.Splits.Count);
    }

    [Fact]
    public async Task GetAllAsync_SemPaginacao_RetornaTodasEmOrdemDeData()
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var third = AddExpense(_group, MemberOf(_group, _ana), 30m, start.AddDays(2));
        var first = AddExpense(_group, MemberOf(_group, _ana), 10m, start);
        var second = AddExpense(_group, MemberOf(_group, _ana), 20m, start.AddDays(1));

        var result = await CreateService().GetAllAsync(_group.Id);

        Assert.Equal(3, result.TotalCount);
        Assert.Equal([first.Id, second.Id, third.Id], result.Items.Select(e => e.Id));
    }

    [Fact]
    public async Task GetAllAsync_ComPaginacao_RetornaSoAPaginaPedidaEOTotal()
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var expenses = Enumerable.Range(0, 5)
            .Select(i => AddExpense(_group, MemberOf(_group, _ana), 10m + i, start.AddDays(i)))
            .ToList();

        var result = await CreateService().GetAllAsync(_group.Id, new PaginationQuery { Page = 2, PageSize = 2 });

        Assert.Equal(5, result.TotalCount);
        Assert.Equal([expenses[2].Id, expenses[3].Id], result.Items.Select(e => e.Id));
    }

    [Fact]
    public async Task GetAllAsync_SoComAPagina_UsaOTamanhoPadrao()
    {
        for (var i = 0; i < ValidationLimits.PageSizeDefault + 1; i++)
        {
            AddExpense(_group, MemberOf(_group, _ana), 10m);
        }

        var result = await CreateService().GetAllAsync(_group.Id, new PaginationQuery { Page = 1 });

        Assert.Equal(ValidationLimits.PageSizeDefault + 1, result.TotalCount);
        Assert.Equal(ValidationLimits.PageSizeDefault, result.Items.Count);
    }

    [Fact]
    public async Task GetAllAsync_PaginaAlemDoFim_RetornaListaVazia()
    {
        AddExpense(_group, MemberOf(_group, _ana), 10m);

        var result = await CreateService().GetAllAsync(_group.Id, new PaginationQuery { Page = 3, PageSize = 10 });

        Assert.Equal(1, result.TotalCount);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task GetAllAsync_RequisicaoCancelada_LancaOperationCanceled()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateService().GetAllAsync(_group.Id, cancellationToken: cancellation.Token));
    }

    [Fact]
    public async Task CreateAsync_UsaAHoraDoTimeProvider()
    {
        Time.UtcNow = new DateTimeOffset(2026, 7, 4, 18, 30, 0, TimeSpan.Zero);

        var dto = await CreateService().CreateAsync(_group.Id, new CreateExpenseDto
        {
            Description = "Mercado",
            Amount = 90m,
            PaidByMemberId = MemberOf(_group, _ana).Id,
            SplitType = SplitType.Equal,
        });

        Assert.Equal(new DateTime(2026, 7, 4, 18, 30, 0, DateTimeKind.Utc), dto.Date);
    }

    [Fact]
    public async Task GetAllAsync_UsuarioNaoParticipa_LancaForbidden()
    {
        CurrentUser.UserId = AddUser("Daniel", "daniel@email.com").Id;

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().GetAllAsync(_group.Id));
    }

    [Fact]
    public async Task DeleteAsync_QuemPagou_RemoveADespesaEAsDivisoes()
    {
        var expense = AddExpense(_group, MemberOf(_group, _ana), 30m);

        await CreateService().DeleteAsync(_group.Id, expense.Id);

        using var context = CreateContext();
        Assert.False(await context.Expenses.AnyAsync(e => e.Id == expense.Id));
        Assert.False(await context.ExpenseSplits.AnyAsync(s => s.ExpenseId == expense.Id));
    }

    [Fact]
    public async Task DeleteAsync_QuemNaoPagou_LancaForbidden()
    {
        var expense = AddExpense(_group, MemberOf(_group, _bruno), 30m);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().DeleteAsync(_group.Id, expense.Id));
    }

    [Fact]
    public async Task DeleteAsync_DespesaDeOutroGrupo_LancaNotFound()
    {
        var otherGroup = AddGroup("Outro", [_ana], "x@email.com");
        var expense = AddExpense(otherGroup, MemberOf(otherGroup, _ana), 10m);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().DeleteAsync(_group.Id, expense.Id));
    }

    [Fact]
    public async Task GetSettlementsAsync_RetornaQuemDeveParaQuem()
    {
        AddExpense(_group, MemberOf(_group, _ana), 90m);

        var settlements = await CreateService().GetSettlementsAsync(_group.Id);

        Assert.Equal(2, settlements.Count);
        Assert.All(settlements, s =>
        {
            Assert.Equal(MemberOf(_group, _ana).Id, s.ToMemberId);
            Assert.Equal(30m, s.Amount);
        });
    }
}
