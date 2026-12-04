using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeClock.Domain.Companies;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;

namespace TimeClock.Infrastructure.Persistence.Configurations;

internal sealed class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    public void Configure(EntityTypeBuilder<Shift> builder)
    {
        builder.ToTable("Shifts", t =>
            t.HasCheckConstraint("CK_Shifts_ClockOutAfterClockIn", "[ClockOutUtc] IS NULL OR [ClockOutUtc] > [ClockInUtc]"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.ClockInSource).HasMaxLength(Shift.SourceMaxLength).IsUnicode(false).IsRequired();
        builder.Property(s => s.ClockOutSource).HasMaxLength(Shift.SourceMaxLength).IsUnicode(false);
        builder.Property(s => s.RowVersion).IsRowVersion();
        builder.Ignore(s => s.IsOpen);

        // At most one open shift per employee, enforced by the database even under races.
        builder.HasIndex(s => s.EmployeeId).IsUnique().HasFilter("[ClockOutUtc] IS NULL")
            .HasDatabaseName("IX_Shifts_EmployeeId_Open");

        // Shift history and payroll queries.
        builder.HasIndex(s => new { s.CompanyId, s.EmployeeId, s.ClockInUtc });

        builder.HasOne<Company>().WithMany().HasForeignKey(s => s.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Employee>().WithMany().HasForeignKey(s => s.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}
