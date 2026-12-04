using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TimeClock.Infrastructure.Persistence;

/// <summary>
/// SQL Server's <c>datetime2</c> has no kind, so EF reads it back as <see cref="DateTimeKind.Unspecified"/>.
/// Every stored instant is UTC (D-017), so it's marked UTC on the way out.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v,
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
