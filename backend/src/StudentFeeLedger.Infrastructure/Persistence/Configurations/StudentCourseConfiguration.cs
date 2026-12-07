using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Infrastructure.Persistence.Configurations;

public sealed class StudentCourseConfiguration : IEntityTypeConfiguration<StudentCourse>
{
    public void Configure(EntityTypeBuilder<StudentCourse> entity)
    {
        entity.ToTable("StudentCourses", table =>
            table.HasCheckConstraint("CK_StudentCourses_Amounts", "\"Fee\" >= 0 AND \"Discount\" >= 0 AND \"Payable\" >= 0"));
        entity.HasKey(x => x.Id);
        entity.Property(x => x.CourseName).HasMaxLength(120).IsRequired();
    }
}
