using Kane.Common.Enums;
using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kane.Database.Configurations;

public class CreditEntryConfiguration : IEntityTypeConfiguration<CreditEntry>
{
    public void Configure(EntityTypeBuilder<CreditEntry> builder)
    {
        builder.ToTable("CreditEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type)
            .HasConversion(x => x.Value, v => CreditEntryType.FromValue(v))
            .HasMaxLength(20).IsUnicode(false).IsRequired();

        builder.HasOne(x => x.Participant).WithMany(x => x.CreditEntries)
            .HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Cascade);
        // Apagar um leilão antigo não apaga o extrato de ninguém: a linha perde só o vínculo, e o saldo continua se explicando.
        builder.HasOne(x => x.Auction).WithMany()
            .HasForeignKey(x => x.AuctionId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.ParticipantId).HasDatabaseName("IX_CreditEntries_ParticipantId");
    }
}
