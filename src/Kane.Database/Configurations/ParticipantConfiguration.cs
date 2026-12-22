using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kane.Database.Configurations;

public class ParticipantConfiguration : IEntityTypeConfiguration<Participant>
{
    public void Configure(EntityTypeBuilder<Participant> builder)
    {
        builder.ToTable("Participants");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DisplayName).HasMaxLength(40).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
        // expurgo das sessões vencidas pelo Worker
        builder.HasIndex(x => x.ExpiresAt).HasDatabaseName("IX_Participants_ExpiresAt");
    }
}
