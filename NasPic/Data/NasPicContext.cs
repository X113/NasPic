using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NasPic.Models;

namespace NasPic.Data;

public class NasPicContext(DbContextOptions<NasPicContext> options) : DbContext(options)
{
    public DbSet<UploadRecord> Uploads => Set<UploadRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var dateTimeOffsetConverter = new ValueConverter<DateTimeOffset, long>(
            v => v.ToUnixTimeMilliseconds(),
            v => DateTimeOffset.FromUnixTimeMilliseconds(v));

        modelBuilder.Entity<UploadRecord>()
            .Property(x => x.UploadedAtUtc)
            .HasConversion(dateTimeOffsetConverter)
            .HasColumnType("INTEGER");

        modelBuilder.Entity<UploadRecord>()
            .Property(x => x.StoredFileName)
            .IsRequired()
            .HasMaxLength(260);

        modelBuilder.Entity<UploadRecord>()
            .Property(x => x.OriginalFileName)
            .IsRequired()
            .HasMaxLength(260);

        base.OnModelCreating(modelBuilder);
    }
}
