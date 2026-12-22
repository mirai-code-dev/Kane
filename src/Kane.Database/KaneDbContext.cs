using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kane.Database;

public partial class KaneDbContext(DbContextOptions<KaneDbContext> options) : DbContext(options)
{
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<Auction> Auctions => Set<Auction>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<CreditEntry> CreditEntries => Set<CreditEntry>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
}
