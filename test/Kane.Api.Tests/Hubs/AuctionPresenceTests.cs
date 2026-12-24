using Kane.Api.Hubs;

namespace Kane.Api.Tests.Hubs;

public sealed class AuctionPresenceTests
{
    private readonly AuctionPresence _sut = new();

    [Fact]
    public void Conexao_abre_salas_ate_o_teto_e_a_seguinte_e_recusada()
    {
        for (var i = 0; i < AuctionPresence.MaxRoomsPerConnection; i++)
            Assert.Equal(1, _sut.Join(Guid.NewGuid(), "c1", "ana"));

        Assert.Null(_sut.Join(Guid.NewGuid(), "c1", "ana"));
    }

    [Fact]
    public void Usuario_abre_conexoes_ate_o_teto_e_fechar_uma_libera_vaga()
    {
        for (var i = 0; i < AuctionPresence.MaxConnectionsPerUser; i++)
            Assert.True(_sut.Connect("ana", $"c{i}"));

        Assert.False(_sut.Connect("ana", "extra"));
        Assert.True(_sut.Connect("bia", "c-bia"));

        _sut.Disconnect("ana", "c0");

        Assert.True(_sut.Connect("ana", "extra"));
    }

    [Fact]
    public void Entrar_de_novo_na_mesma_sala_nao_conta_como_sala_nova()
    {
        var sala = Guid.NewGuid();
        for (var i = 0; i < AuctionPresence.MaxRoomsPerConnection - 1; i++)
            _sut.Join(Guid.NewGuid(), "c1", "ana");
        _sut.Join(sala, "c1", "ana");

        Assert.Equal(1, _sut.Join(sala, "c1", "ana"));
    }

    [Fact]
    public void Sair_de_uma_sala_libera_vaga_para_outra()
    {
        var salas = Enumerable.Range(0, AuctionPresence.MaxRoomsPerConnection).Select(_ => Guid.NewGuid()).ToList();
        salas.ForEach(s => _sut.Join(s, "c1", "ana"));

        _sut.Leave(salas[0], "c1");

        Assert.NotNull(_sut.Join(Guid.NewGuid(), "c1", "ana"));
    }

    [Fact]
    public void Conexao_que_cai_sai_de_todas_as_salas_e_libera_o_teto()
    {
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        _sut.Join(a, "c1", "ana");
        _sut.Join(a, "c2", "bia");
        _sut.Join(b, "c1", "ana");

        var mudancas = _sut.LeaveAll("c1");

        Assert.Equal(2, mudancas.Count);
        Assert.Equal(1, mudancas.Single(m => m.AuctionId == a).Count);
        Assert.Equal(0, mudancas.Single(m => m.AuctionId == b).Count);
        Assert.Empty(_sut.LeaveAll("c1"));
    }

    [Fact]
    public void Conta_participantes_e_nao_conexoes()
    {
        var sala = Guid.NewGuid();
        _sut.Join(sala, "c1", "ana");

        Assert.Equal(1, _sut.Join(sala, "c2", "ana"));
        Assert.Equal(2, _sut.Join(sala, "c3", "bia"));
    }
}
