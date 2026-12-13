using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Infrastructure.Persistence.Configurations;

public sealed class WatchpointConfiguration : IEntityTypeConfiguration<Watchpoint>
{
    private const char LineSeparator = ',';

    public void Configure(EntityTypeBuilder<Watchpoint> builder)
    {
        builder.ToTable("Watchpoints");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.StopId).IsRequired();
        builder.Property(w => w.CustomLabel).HasMaxLength(Watchpoint.MaxLabelLength).IsRequired();
        builder.Property(w => w.CreatedAt).IsRequired();

        builder.ComplexProperty(w => w.Coordinates, coordinates =>
        {
            coordinates.Property(c => c.Lat).HasColumnName("Lat");
            coordinates.Property(c => c.Lon).HasColumnName("Lon");
        });

        builder.Property(w => w.DelayThreshold)
            .HasColumnName("DelayThresholdSeconds")
            .HasConversion(vo => vo.Seconds, raw => new DelayThreshold(raw))
            .IsRequired();

        var linesComparer = new ValueComparer<IReadOnlyList<string>>(
            (left, right) => left!.SequenceEqual(right!),
            lines => lines.Aggregate(0, (hash, line) => HashCode.Combine(hash, line.GetHashCode())),
            lines => lines.ToArray());

        builder.Property(w => w.FilteredLines)
            .HasColumnName("FilteredLines")
            .HasConversion(
                lines => string.Join(LineSeparator, lines),
                raw => raw.Split(LineSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                linesComparer)
            .HasMaxLength(400)
            .IsRequired();

        builder.HasIndex(w => new { w.UserId, w.StopId }).IsUnique();
    }
}
