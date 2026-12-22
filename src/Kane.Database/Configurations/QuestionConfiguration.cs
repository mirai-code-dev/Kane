using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kane.Database.Configurations;

public class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public const int MaxTextLength = 300;
    public const int MaxAnswerLength = 500;

    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("Questions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Text).HasMaxLength(MaxTextLength).IsRequired();
        builder.Property(x => x.Answer).HasMaxLength(MaxAnswerLength);

        // As perguntas vão embora com o leilão, como os lances.
        builder.HasOne(x => x.Auction).WithMany()
            .HasForeignKey(x => x.AuctionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Asker).WithMany()
            .HasForeignKey(x => x.AskerParticipantId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.AuctionId, x.CreatedAt }).HasDatabaseName("IX_Questions_AuctionId_CreatedAt");
        builder.HasIndex(x => x.AskerParticipantId).HasDatabaseName("IX_Questions_AskerParticipantId");
    }
}
