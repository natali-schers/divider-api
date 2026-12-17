using Divider.Services.Splitting;

namespace Divider.Tests.Services.Splitting;

public class EqualSplitStrategyTests
{
    private readonly EqualSplitStrategy _strategy = new();

    [Fact]
    public void Split_DivisaoExata_TodosPagamOMesmoValor()
    {
        var members = CreateMembers(3);

        var splits = _strategy.Split(90m, members);

        Assert.Equal(members, splits.Select(s => s.MemberId));
        Assert.All(splits, s => Assert.Equal(30m, s.Amount));
    }

    [Fact]
    public void Split_SobraDeCentavo_PrimeiroMembroPagaADiferenca()
    {
        // 10 / 3 = 3,33 cada, sobra 0,01
        var splits = _strategy.Split(10m, CreateMembers(3));

        Assert.Equal([3.34m, 3.33m, 3.33m], splits.Select(s => s.Amount));
    }

    [Fact]
    public void Split_ArredondamentoParaCima_PrimeiroMembroPagaMenos()
    {
        // 20 / 3 = 6,67 cada (arredondado), passa 0,01
        var splits = _strategy.Split(20m, CreateMembers(3));

        Assert.Equal([6.66m, 6.67m, 6.67m], splits.Select(s => s.Amount));
    }

    [Theory]
    [InlineData(100, 3)]
    [InlineData(0.01, 2)]
    [InlineData(1234.56, 7)]
    [InlineData(50, 1)]
    public void Split_QualquerValor_SomaDasPartesIgualAoTotal(decimal amount, int memberCount)
    {
        var splits = _strategy.Split(amount, CreateMembers(memberCount));

        Assert.Equal(memberCount, splits.Count);
        Assert.Equal(amount, splits.Sum(s => s.Amount));
    }

    [Fact]
    public void Split_SemMembros_LancaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _strategy.Split(10m, []));
    }

    private static List<Guid> CreateMembers(int count) =>
        Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToList();
}
