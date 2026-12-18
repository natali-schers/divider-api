using Divider.Models;
using Divider.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Divider.Data.Configurations;

public class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.Property(m => m.InviteEmail)
            .HasMaxLength(ValidationLimits.EmailMaxLength);

        // Um Member pertence a um Group
        builder.HasOne(m => m.Group)
            .WithMany(g => g.Members)
            .HasForeignKey(m => m.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // Um Member pode ter um User associado (opcional)
        builder.HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Uma conta só pode aparecer uma vez em cada grupo. Convidados (UserId nulo)
        // não entram na regra: no PostgreSQL, valores nulos não conflitam em índices únicos.
        builder.HasIndex(m => new { m.GroupId, m.UserId })
            .IsUnique();

        // Usado na busca de convites pendentes pelo e-mail do usuário.
        builder.HasIndex(m => m.InviteEmail);
    }
}
