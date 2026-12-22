using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kane.Database.Configurations;

public class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyKeys");
        builder.HasKey(x => x.Key);
        builder.Property(x => x.Key).ValueGeneratedNever();
        builder.Property(x => x.Operation).HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.Property(x => x.Response).IsRequired();
        // expurgo por idade
        builder.HasIndex(x => x.CreatedAt).HasDatabaseName("IX_IdempotencyKeys_CreatedAt");
    }
}
