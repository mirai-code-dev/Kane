using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kane.Database.Configurations;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.Property(x => x.Payload).IsRequired();

        // o dispatcher só lê o que ainda não foi entregue; o índice filtrado fica pequeno mesmo com a tabela grande
        builder.HasIndex(x => x.Id).HasFilter("[ProcessedAt] IS NULL").HasDatabaseName("IX_OutboxMessages_Pending");
    }
}
