using Divider.Data;
using Divider.Models;
using Divider.Tests.Support;
using Divider.Validation;
using Microsoft.EntityFrameworkCore;

namespace Divider.Tests.Data;

public class DatabaseModelTests : DatabaseTestBase
{
    [Fact]
    public void Migrations_EstaoEmDiaComOModelo()
    {
        // Falha se o modelo mudou e ninguém gerou a migration correspondente.
        // Não conecta ao banco: só compara o modelo com o snapshot das migrations.
        var options = new DbContextOptionsBuilder<DividerDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=divider_model_check")
            .Options;

        using var context = new DividerDbContext(options);

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Theory]
    [InlineData(typeof(User), nameof(User.Name), ValidationLimits.UserNameMaxLength)]
    [InlineData(typeof(User), nameof(User.Email), ValidationLimits.EmailMaxLength)]
    [InlineData(typeof(Member), nameof(Member.InviteEmail), ValidationLimits.EmailMaxLength)]
    [InlineData(typeof(Group), nameof(Group.Name), ValidationLimits.GroupNameMaxLength)]
    [InlineData(typeof(Expense), nameof(Expense.Description), ValidationLimits.ExpenseDescriptionMaxLength)]
    public void ColunasDeTexto_TemOMesmoLimiteDaValidacao(Type entity, string property, int expectedMaxLength)
    {
        using var context = CreateContext();

        var column = context.Model.FindEntityType(entity)!.FindProperty(property)!;

        Assert.Equal(expectedMaxLength, column.GetMaxLength());
    }

    [Fact]
    public void MesmaContaDuasVezesNoGrupo_EhRecusadaPeloBanco()
    {
        var ana = AddUser("Ana", "ana@email.com");
        var group = AddGroup("Viagem", [ana], "bruno@email.com");

        using var context = CreateContext();
        context.Members.Add(new Member { Id = Guid.NewGuid(), GroupId = group.Id, UserId = ana.Id });

        Assert.Throws<DbUpdateException>(() => context.SaveChanges());
    }

    [Fact]
    public void VariosConvidadosNoMesmoGrupo_SaoAceitos()
    {
        // Convidados têm UserId nulo e não entram no índice único.
        var ana = AddUser("Ana", "ana@email.com");

        var group = AddGroup("Viagem", [ana], "bruno@email.com", "carla@email.com", "daniel@email.com");

        using var context = CreateContext();
        Assert.Equal(3, context.Members.Count(m => m.GroupId == group.Id && m.UserId == null));
    }
}
