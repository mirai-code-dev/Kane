using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kane.Database.Configurations;

public class BidConfiguration : IEntityTypeConfiguration<Bid>
{
    public void Configure(EntityTypeBuilder<Bid> builder)
    {
        builder.ToTable("Bids");
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Auction).WithMany(x => x.Bids)
            .HasForeignKey(x => x.AuctionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Participant).WithMany()
            .HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);

        // rede de segurança: nunca dois lances de mesmo valor no mesmo leilão, mesmo se a checagem do handler falhar
        builder.HasIndex(x => new { x.AuctionId, x.Amount }).IsUnique().HasDatabaseName("UX_Bids_AuctionId_Amount");
        builder.HasIndex(x => x.ParticipantId).HasDatabaseName("IX_Bids_ParticipantId");
    }
}
