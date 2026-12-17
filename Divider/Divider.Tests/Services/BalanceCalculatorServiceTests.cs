using Divider.Models;
using Divider.Services;

namespace Divider.Tests.Services;

public class BalanceCalculatorServiceTests
{
    private readonly BalanceCalculatorService _calculator = new();

    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bruno = Guid.NewGuid();
    private static readonly Guid Carla = Guid.NewGuid();

    #region CalculateNetBalances

    [Fact]
    public void CalculateNetBalances_SemDespesas_RetornaSaldoZeroParaTodos()
    {
        var balances = _calculator.CalculateNetBalances([Ana, Bruno, Carla], []);

        Assert.Equal(3, balances.Count);
        Assert.All(balances.Values, balance => Assert.Equal(0m, balance));
    }

    [Fact]
    public void CalculateNetBalances_UmPagadorDivisaoIgual_PagadorTemAReceberEDemaisDevem()
    {
        var expense = CreateExpense(paidBy: Ana, (Ana, 30m), (Bruno, 30m), (Carla, 30m));

        var balances = _calculator.CalculateNetBalances([Ana, Bruno, Carla], [expense]);

        Assert.Equal(60m, balances[Ana]);
        Assert.Equal(-30m, balances[Bruno]);
        Assert.Equal(-30m, balances[Carla]);
    }

    [Fact]
    public void CalculateNetBalances_VariasDespesas_SomaDosSaldosEhZero()
    {
        var expenses = new List<Expense>
        {
            CreateExpense(paidBy: Ana, (Ana, 33.34m), (Bruno, 33.33m), (Carla, 33.33m)),
            CreateExpense(paidBy: Bruno, (Ana, 15m), (Bruno, 15m), (Carla, 15m)),
            CreateExpense(paidBy: Carla, (Ana, 4.01m), (Bruno, 4m), (Carla, 4m)),
        };

        var balances = _calculator.CalculateNetBalances([Ana, Bruno, Carla], expenses);

        Assert.Equal(0m, balances.Values.Sum());
    }

    [Fact]
    public void CalculateNetBalances_MembroForaDaLista_EhIgnorado()
    {
        var outsider = Guid.NewGuid();
        var expense = CreateExpense(paidBy: outsider, (Ana, 50m), (outsider, 50m));

        var balances = _calculator.CalculateNetBalances([Ana, Bruno], [expense]);

        Assert.Equal(2, balances.Count);
        Assert.False(balances.ContainsKey(outsider));
        Assert.Equal(-50m, balances[Ana]);
        Assert.Equal(0m, balances[Bruno]);
    }

    #endregion

    #region SimplifyDebts

    [Fact]
    public void SimplifyDebts_SaldosZerados_NaoGeraTransferencias()
    {
        var balances = new Dictionary<Guid, decimal> { [Ana] = 0m, [Bruno] = 0m };

        var settlements = _calculator.SimplifyDebts(balances);

        Assert.Empty(settlements);
    }

    [Fact]
    public void SimplifyDebts_UmPagador_CadaDevedorPagaOPagador()
    {
        var balances = new Dictionary<Guid, decimal>
        {
            [Ana] = 60m,
            [Bruno] = -30m,
            [Carla] = -30m,
        };

        var settlements = _calculator.SimplifyDebts(balances);

        Assert.Equal(2, settlements.Count);
        Assert.Contains((Bruno, Ana, 30m), settlements);
        Assert.Contains((Carla, Ana, 30m), settlements);
    }

    [Fact]
    public void SimplifyDebts_DividaEmCadeia_GeraApenasUmaTransferencia()
    {
        // Bruno pagou 10 só para Ana; Carla pagou 10 só para Bruno.
        // Sem simplificar: Ana -> Bruno e Bruno -> Carla (2 transferências).
        // Simplificado: Ana -> Carla (1 transferência).
        var expenses = new List<Expense>
        {
            CreateExpense(paidBy: Bruno, (Ana, 10m)),
            CreateExpense(paidBy: Carla, (Bruno, 10m)),
        };

        var balances = _calculator.CalculateNetBalances([Ana, Bruno, Carla], expenses);
        var settlements = _calculator.SimplifyDebts(balances);

        var settlement = Assert.Single(settlements);
        Assert.Equal((Ana, Carla, 10m), settlement);
    }

    [Fact]
    public void SimplifyDebts_VariosPagadores_TransferenciasQuitamTodosOsSaldos()
    {
        var expenses = new List<Expense>
        {
            CreateExpense(paidBy: Ana, (Ana, 30m), (Bruno, 30m), (Carla, 30m)),
            CreateExpense(paidBy: Bruno, (Ana, 10m), (Bruno, 10m), (Carla, 10m)),
        };

        var balances = _calculator.CalculateNetBalances([Ana, Bruno, Carla], expenses);
        var settlements = _calculator.SimplifyDebts(balances);

        // Ana: +50, Bruno: -10, Carla: -40
        Assert.Equal(2, settlements.Count);
        Assert.Contains((Carla, Ana, 40m), settlements);
        Assert.Contains((Bruno, Ana, 10m), settlements);
        AssertSettlementsClearBalances(balances, settlements);
    }

    [Fact]
    public void SimplifyDebts_ResiduoAbaixoDaTolerancia_EhIgnorado()
    {
        var balances = new Dictionary<Guid, decimal>
        {
            [Ana] = 0.005m,
            [Bruno] = -0.005m,
        };

        var settlements = _calculator.SimplifyDebts(balances);

        Assert.Empty(settlements);
    }

    [Fact]
    public void SimplifyDebts_ResiduoAbaixoDaToleranciaJuntoComDivida_GeraSoATransferenciaRelevante()
    {
        var balances = new Dictionary<Guid, decimal>
        {
            [Ana] = 10m,
            [Bruno] = -9.995m,
            [Carla] = -0.005m,
        };

        var settlements = _calculator.SimplifyDebts(balances);

        var settlement = Assert.Single(settlements);
        Assert.Equal((Bruno, Ana, 9.995m), settlement);
    }

    #endregion

    #region Helpers

    private static Expense CreateExpense(Guid paidBy, params (Guid MemberId, decimal Amount)[] splits)
    {
        return new Expense
        {
            Id = Guid.NewGuid(),
            Description = "Despesa de teste",
            Amount = splits.Sum(s => s.Amount),
            Date = DateTime.UtcNow,
            PaidByMemberId = paidBy,
            SplitType = SplitType.Equal,
            Splits = splits
                .Select(s => new ExpenseSplit
                {
                    Id = Guid.NewGuid(),
                    MemberId = s.MemberId,
                    Amount = s.Amount,
                })
                .ToList(),
        };
    }

    /// <summary>
    /// Aplica as transferências sobre os saldos e confere que todos ficam zerados.
    /// </summary>
    private static void AssertSettlementsClearBalances(
        Dictionary<Guid, decimal> balances,
        List<(Guid FromMemberId, Guid ToMemberId, decimal Amount)> settlements)
    {
        var remaining = new Dictionary<Guid, decimal>(balances);

        foreach (var (from, to, amount) in settlements)
        {
            remaining[from] += amount;
            remaining[to] -= amount;
        }

        Assert.All(remaining.Values, balance => Assert.Equal(0m, balance));
    }

    #endregion
}
