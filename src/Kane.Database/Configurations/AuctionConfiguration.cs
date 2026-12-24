using Kane.Common.Constantes;
using Kane.Common.Enums;
using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kane.Database.Configurations;

public class AuctionConfiguration : IEntityTypeConfiguration<Auction>
{
    public void Configure(EntityTypeBuilder<Auction> builder)
    {
        // segunda barreira do teto: a soma do leilão é em long, e um valor fora da faixa estoura e grava saldo negativo
        builder.ToTable("Auctions", t =>
        {
            t.HasCheckConstraint("CK_Auctions_StartingPrice", $"[StartingPrice] BETWEEN 1 AND {Creditos.ValorMaximo}");
            t.HasCheckConstraint("CK_Auctions_MinIncrement", $"[MinIncrement] BETWEEN 1 AND {Creditos.ValorMaximo}");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.Status)
            .HasConversion(x => x.Value, v => AuctionStatus.FromValue(v))
            .HasMaxLength(20).IsUnicode(false).IsRequired();
        builder.Property(x => x.Category)
            .HasConversion(x => x.Value, v => AuctionCategory.FromValue(v))
            .HasMaxLength(20).IsUnicode(false).IsRequired().HasDefaultValue(AuctionCategory.Other);
        builder.Property(x => x.Condition)
            .HasConversion(x => x.Value, v => ItemCondition.FromValue(v))
            .HasMaxLength(20).IsUnicode(false).IsRequired().HasDefaultValue(ItemCondition.Good);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.CreatorParticipant).WithMany()
            .HasForeignKey(x => x.CreatorParticipantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeaderParticipant).WithMany()
            .HasForeignKey(x => x.LeaderParticipantId).OnDelete(DeleteBehavior.Restrict);

        // o Worker que encerra leilões varre só os abertos que já passaram do fim
        builder.HasIndex(x => new { x.Status, x.EndsAt }).HasDatabaseName("IX_Auctions_Status_EndsAt");
    }
}
