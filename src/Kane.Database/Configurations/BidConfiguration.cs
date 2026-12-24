using Kane.Common.Constantes;
using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kane.Database.Configurations;

public class BidConfiguration : IEntityTypeConfiguration<Bid>
{
    public void Configure(EntityTypeBuilder<Bid> builder)
    {
        builder.ToTable("Bids", t => t.HasCheckConstraint("CK_Bids_Amount", $"[Amount] BETWEEN 1 AND {Creditos.ValorMaximo}"));
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Auction).WithMany(x => x.Bids)
            .HasForeignKey(x => x.AuctionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Participant).WithMany()
            .HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);

        // não é único: no empate de teto o lance automático do líder repete o valor do lance coberto
        builder.HasIndex(x => new { x.AuctionId, x.Amount }).HasDatabaseName("IX_Bids_AuctionId_Amount");
        builder.HasIndex(x => x.ParticipantId).HasDatabaseName("IX_Bids_ParticipantId");
    }
}
