using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StripeLab.Domain.Issuing;

namespace StripeLab.Infrastructure.Persistence.Configurations;

internal sealed class IssuingTopUpConfiguration : IEntityTypeConfiguration<IssuingTopUp>
{
    public void Configure(EntityTypeBuilder<IssuingTopUp> b)
    {
        b.ToTable("IssuingTopUps");
        b.HasKey(x => x.Id);

        b.Property(x => x.StripeTopUpId).HasMaxLength(255).IsRequired();
        b.HasIndex(x => x.StripeTopUpId).IsUnique();

        b.Property(x => x.IdempotencyKey).HasMaxLength(255).IsRequired();
        b.HasIndex(x => x.IdempotencyKey).IsUnique();

        b.Property(x => x.Amount).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        b.Property(x => x.Description).HasMaxLength(200);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.UpdatedAt).IsRequired();
    }
}
