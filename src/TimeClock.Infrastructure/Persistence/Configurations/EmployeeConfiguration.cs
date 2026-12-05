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

        builder.Property(e => e.PasswordHash).HasMaxLength(Employee.PasswordHashMaxLength).IsUnicode(false);

        // Unique across all companies, so login can find the employee by email alone (D-058).
        builder.HasIndex(e => e.Email).IsUnique();
        builder.HasIndex(e => e.CompanyId);

        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}
