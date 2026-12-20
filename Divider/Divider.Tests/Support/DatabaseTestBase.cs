using Divider.Data;
using Divider.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Divider.Tests.Support;

/// <summary>
/// Base para testes de services com um banco SQLite em memória, recriado a cada teste.
/// </summary>
public abstract class DatabaseTestBase : IDisposable
{
    private readonly SqliteConnection _connection;

    protected FakeCurrentUserService CurrentUser { get; } = new();

    protected FakeTimeProvider Time { get; } = new();

    protected DatabaseTestBase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    /// <summary>
    /// Cria um contexto novo sobre o mesmo banco. Use um contexto separado para
    /// preparar os dados e outro para conferir o resultado, como acontece entre requisições.
    /// </summary>
    protected DividerDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<DividerDbContext>()
            .UseSqlite(_connection)
            .Options;

        return new DividerDbContext(options);
    }

    protected User AddUser(string name, string email)
    {
        using var context = CreateContext();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("senha123"),
        };

        context.Users.Add(user);
        context.SaveChanges();
        return user;
    }

    /// <summary>
    /// Cria um grupo com membros vinculados às contas e convidados pelos e-mails.
    /// </summary>
    protected Group AddGroup(string name, IEnumerable<User> users, params string[] inviteEmails)
    {
        using var context = CreateContext();

        var group = new Group
        {
            Id = Guid.NewGuid(),
            Name = name,
            Members = users
                .Select(u => new Member { Id = Guid.NewGuid(), UserId = u.Id })
                .Concat(inviteEmails.Select(e => new Member { Id = Guid.NewGuid(), InviteEmail = e }))
                .ToList(),
        };

        context.Groups.Add(group);
        context.SaveChanges();
        return group;
    }

    protected Expense AddExpense(Group group, Member paidBy, decimal amount, DateTime? date = null)
    {
        using var context = CreateContext();

        var share = amount / group.Members.Count;

        var expense = new Expense
        {
            Id = Guid.NewGuid(),
            GroupId = group.Id,
            Description = "Despesa",
            Amount = amount,
            Date = date ?? Time.GetUtcNow().UtcDateTime,
            PaidByMemberId = paidBy.Id,
            SplitType = SplitType.Equal,
            Splits = group.Members
                .Select(m => new ExpenseSplit { Id = Guid.NewGuid(), MemberId = m.Id, Amount = share })
                .ToList(),
        };

        context.Expenses.Add(expense);
        context.SaveChanges();
        return expense;
    }

    protected static Member MemberOf(Group group, User user) => group.Members.Single(m => m.UserId == user.Id);

    public void Dispose()
    {
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }
}
