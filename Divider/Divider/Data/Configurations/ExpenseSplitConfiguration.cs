using Divider.Models;
using Divider.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Divider.Data.Configurations;

public class ExpenseSplitConfiguration : IEntityTypeConfiguration<ExpenseSplit>
{
    public void Configure(EntityTypeBuilder<ExpenseSplit> builder)
    {
        builder.Property(es => es.Amount)
            .HasPrecision(18, ValidationLimits.AmountDecimalPlaces);

        // Um ExpenseSplit pertence a uma Expense
        builder.HasOne(es => es.Expense)
            .WithMany(e => e.Splits)
            .HasForeignKey(es => es.ExpenseId)
            .OnDelete(DeleteBehavior.Cascade);

        // Um ExpenseSplit pertence a um Member
        builder.HasOne(es => es.Member)
            .WithMany(m => m.ExpenseSplits)
            .HasForeignKey(es => es.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
