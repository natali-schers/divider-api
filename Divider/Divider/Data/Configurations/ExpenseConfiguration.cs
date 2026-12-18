using Divider.Models;
using Divider.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Divider.Data.Configurations;

public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.Property(e => e.Description)
            .IsRequired()
            .HasMaxLength(ValidationLimits.ExpenseDescriptionMaxLength);

        builder.Property(e => e.Amount)
            .HasPrecision(18, ValidationLimits.AmountDecimalPlaces);

        // Uma Expense pertence a um Group
        builder.HasOne(e => e.Group)
            .WithMany(g => g.Expenses)
            .HasForeignKey(e => e.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // Uma Expense tem um Member pagador
        builder.HasOne(e => e.PaidByMember)
            .WithMany(m => m.ExpensesPaid)
            .HasForeignKey(e => e.PaidByMemberId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
