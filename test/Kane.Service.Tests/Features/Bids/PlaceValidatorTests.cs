using Kane.Common.Constantes;
using Kane.Service.Features.Bids.Place;

namespace Kane.Service.Tests.Features.Bids;

public sealed class PlaceValidatorTests
{
    private static readonly Validator Sut = new();
    private static Command ComLance(long amount, long? maxAmount = null) => Command.For(Guid.NewGuid(), Guid.NewGuid(), amount, maxAmount);

    [Fact]
    public void Lance_e_teto_no_limite_passam() => Assert.True(Sut.Validate(ComLance(Creditos.ValorMaximo, Creditos.ValorMaximo)).IsValid);

    [Theory]
    [InlineData(Creditos.ValorMaximo + 1)]
    [InlineData(long.MaxValue)]
    public void Lance_acima_do_teto_falha(long amount) => Assert.False(Sut.Validate(ComLance(amount)).IsValid);

    [Theory]
    [InlineData(Creditos.ValorMaximo + 1)]
    [InlineData(long.MaxValue)]
    public void Lance_automatico_acima_do_teto_falha(long maxAmount) =>
        Assert.False(Sut.Validate(ComLance(100, maxAmount)).IsValid);
}
