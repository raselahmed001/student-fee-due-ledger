using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Configurations;

public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> entity)
    {
        entity.ToTable("Branches", table =>
            table.HasCheckConstraint("CK_Branches_BranchCode", "\"BranchCode\" BETWEEN 1 AND 99"));
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
        entity.Property(x => x.BranchCode).UseIdentityByDefaultColumn();
        entity.HasIndex(x => x.BranchCode).IsUnique();
    }
}
