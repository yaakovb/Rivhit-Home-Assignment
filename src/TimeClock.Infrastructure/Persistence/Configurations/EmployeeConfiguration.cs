using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeClock.Domain.Companies;
using TimeClock.Domain.Employees;

namespace TimeClock.Infrastructure.Persistence.Configurations;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Email).HasMaxLength(Employee.EmailMaxLength).IsRequired();
        builder.Property(e => e.FullName).HasMaxLength(Employee.FullNameMaxLength).IsRequired();
        builder.Property(e => e.Role).HasConversion<string>().HasMaxLength(32).IsUnicode(false);

        // The same email can exist in different companies, once per company.
        builder.HasIndex(e => new { e.CompanyId, e.Email }).IsUnique();

        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}
