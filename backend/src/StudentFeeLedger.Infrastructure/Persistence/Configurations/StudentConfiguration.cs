using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Configurations;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> entity)
    {
        entity.ToTable("Students", table =>
        {
            table.HasCheckConstraint("CK_Students_DiscountPercent", "\"DiscountPercent\" BETWEEN 0 AND 100");
            table.HasCheckConstraint("CK_Students_FeeTotals", "\"TotalFee\" >= 0 AND \"TotalDiscount\" >= 0 AND \"TotalPayable\" >= 0");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Name).HasMaxLength(160).IsRequired();
        entity.Property(x => x.Mobile).HasMaxLength(32).IsRequired();
        entity.Property(x => x.DiscountPercent).HasPrecision(5, 2);
        entity.HasIndex(x => x.Mobile);
        entity.HasOne<TrainingProgram>().WithMany().HasForeignKey(x => x.ProgramId);
        entity.HasMany(x => x.Courses).WithOne().HasForeignKey(x => x.StudentId);
    }
}
