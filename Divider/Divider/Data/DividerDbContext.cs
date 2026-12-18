using Divider.Models;
using Microsoft.EntityFrameworkCore;

namespace Divider.Data;

public class DividerDbContext : DbContext
{
    public DividerDbContext(DbContextOptions<DividerDbContext> options) : base(options)
    {
    }

    public DbSet<Group> Groups => Set<Group>();

    public DbSet<Member> Members => Set<Member>();

    public DbSet<Expense> Expenses => Set<Expense>();

    public DbSet<ExpenseSplit> ExpenseSplits => Set<ExpenseSplit>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cada entidade tem sua configuração em Data/Configurations.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DividerDbContext).Assembly);
    }
}
