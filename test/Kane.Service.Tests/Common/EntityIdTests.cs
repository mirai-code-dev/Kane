using Kane.Database;
using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Tests.Common;

public class EntityIdTests
{
    [Fact]
    public void Entidade_nova_nasce_com_id_preenchido_e_diferente_das_outras()
    {
        var ids = new Entity[]
        {
            new Participant { DisplayName = "a" }, new Participant { DisplayName = "b" },
            new Auction { Title = "x" }, new Bid(),
        }.Select(e => e.Id).ToList();

        Assert.DoesNotContain(Guid.Empty, ids);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Id_pode_ser_atribuido_quando_o_caso_exige()
    {
        var id = Guid.NewGuid();

        Assert.Equal(id, new Bid { Id = id }.Id);
    }

    [Fact]
    public void Filho_novo_adicionado_pela_navegacao_de_um_pai_rastreado_entra_como_Added()
    {
        // Sem ValueGeneratedNever, o EF veria o Id já preenchido e trataria a linha como existente (UPDATE, falso conflito).
        using var db = new KaneDbContext(new DbContextOptionsBuilder<KaneDbContext>().UseSqlServer("Server=.;Database=x").Options);
        var participant = new Participant { DisplayName = "a" };
        db.Participants.Attach(participant);
        var entry = new CreditEntry { Type = Kane.Common.Enums.CreditEntryType.BidHold, Amount = -10 };

        participant.CreditEntries.Add(entry);
        db.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, db.Entry(entry).State);
    }
}
