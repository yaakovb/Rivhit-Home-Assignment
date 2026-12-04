using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TimeClock.Domain.Companies;
using TimeClock.Domain.Employees;
using TimeClock.Domain.Shifts;

namespace TimeClock.Infrastructure.Persistence.Configurations;

internal sealed class ShiftAuditEntryConfiguration : IEntityTypeConfiguration<ShiftAuditEntry>
{
    public void Configure(EntityTypeBuilder<ShiftAuditEntry> builder)
    {
        builder.ToTable("ShiftAuditEntries");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Action).HasConversion<string>().HasMaxLength(32).IsUnicode(false);
        builder.Property(a => a.After).IsRequired();

        builder.HasIndex(a => a.ShiftId);

        builder.HasOne<Company>().WithMany().HasForeignKey(a => a.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Shift>().WithMany().HasForeignKey(a => a.ShiftId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Employee>().WithMany().HasForeignKey(a => a.ActorEmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}
