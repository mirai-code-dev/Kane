using Kane.Common.Constantes;
using Kane.Service.Features.Auctions.Create;

namespace Kane.Service.Tests.Features.Auctions;

public sealed class CreateValidatorTests
{
    private static readonly Validator Sut = new();
    private static Command Valid => new("Relógio antigo", "Funciona", 100, 10, 30);

    [Fact]
    public void Comando_valido_passa() => Assert.True(Sut.Validate(Valid).IsValid);

    [Fact]
    public void Descricao_e_opcional() => Assert.True(Sut.Validate(Valid with { Description = null }).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Titulo_vazio_falha(string title) => Assert.False(Sut.Validate(Valid with { Title = title }).IsValid);

    [Fact]
    public void Titulo_acima_de_120_falha() => Assert.False(Sut.Validate(Valid with { Title = new string('a', 121) }).IsValid);

    [Theory]
    [InlineData(Creditos.ValorMaximo + 1)]
    [InlineData(long.MaxValue)]
    public void Preco_inicial_e_incremento_acima_do_teto_falham(long value)
    {
        Assert.False(Sut.Validate(Valid with { StartingPrice = value }).IsValid);
        Assert.False(Sut.Validate(Valid with { MinIncrement = value }).IsValid);
    }

    [Fact]
    public void Preco_inicial_e_incremento_no_teto_passam() =>
        Assert.True(Sut.Validate(Valid with { StartingPrice = Creditos.ValorMaximo, MinIncrement = Creditos.ValorMaximo }).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Preco_inicial_e_incremento_precisam_ser_positivos(long value)
    {
        Assert.False(Sut.Validate(Valid with { StartingPrice = value }).IsValid);
        Assert.False(Sut.Validate(Valid with { MinIncrement = value }).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Validator.MaxDurationMinutes + 1)]
    public void Duracao_fora_da_faixa_falha(int minutes) => Assert.False(Sut.Validate(Valid with { DurationMinutes = minutes }).IsValid);

    [Theory]
    [InlineData(Validator.MinDurationMinutes)]
    [InlineData(Validator.MaxDurationMinutes)]
    public void Duracao_nos_limites_passa(int minutes) => Assert.True(Sut.Validate(Valid with { DurationMinutes = minutes }).IsValid);

    [Fact]
    public void Anti_sniping_padrao_e_30_e_30()
    {
        Assert.Equal(30, Valid.AntiSnipingWindowSeconds);
        Assert.Equal(30, Valid.AntiSnipingExtensionSeconds);
        Assert.Equal(10, Valid.MaxExtensions);
    }

    [Fact]
    public void Anti_sniping_pode_ser_desligado() =>
        Assert.True(Sut.Validate(Valid with { AntiSnipingWindowSeconds = 0, AntiSnipingExtensionSeconds = 0 }).IsValid);

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Teto_de_prorrogacoes_fora_do_intervalo_falha(int max) =>
        Assert.False(Sut.Validate(Valid with { MaxExtensions = max }).IsValid);

    [Theory]
    [InlineData(0, 30)]
    [InlineData(30, 0)]
    public void Anti_sniping_com_so_um_lado_falha(int window, int extension) =>
        Assert.False(Sut.Validate(Valid with { AntiSnipingWindowSeconds = window, AntiSnipingExtensionSeconds = extension }).IsValid);

    [Theory]
    [InlineData(-1, 30)]
    [InlineData(30, Validator.MaxAntiSnipingSeconds + 1)]
    public void Anti_sniping_fora_da_faixa_falha(int window, int extension) =>
        Assert.False(Sut.Validate(Valid with { AntiSnipingWindowSeconds = window, AntiSnipingExtensionSeconds = extension }).IsValid);
}
