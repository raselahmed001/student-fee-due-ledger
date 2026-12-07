using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> entity)
    {
        entity.ToTable("Payments", table => table.HasCheckConstraint("CK_Payments_Amount", "\"Amount\" > 0"));
        entity.HasKey(x => x.Id);
        entity.Property(x => x.ReceiptNumber).HasMaxLength(10).IsRequired();
        entity.HasIndex(x => x.ReceiptNumber).IsUnique();
        entity.HasIndex(x => new { x.StudentId, x.ReceivedAt });
        entity.HasIndex(x => new { x.BranchId, x.ReceivedAt });
        entity.HasOne<Student>().WithMany(x => x.Payments).HasForeignKey(x => x.StudentId);
        entity.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId);
    }
}
