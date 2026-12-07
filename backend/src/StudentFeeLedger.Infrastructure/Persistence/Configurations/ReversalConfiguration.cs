using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Configurations;

public sealed class ReversalConfiguration : IEntityTypeConfiguration<Reversal>
{
    public void Configure(EntityTypeBuilder<Reversal> entity)
    {
        entity.ToTable("Reversals");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        entity.HasIndex(x => x.PaymentId).IsUnique();
        entity.HasOne(x => x.Payment).WithOne(x => x.Reversal).HasForeignKey<Reversal>(x => x.PaymentId);
        entity.HasIndex(x => x.ReversedAt);
    }
}
