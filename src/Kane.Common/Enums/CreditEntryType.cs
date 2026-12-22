using Ardalis.SmartEnum;

namespace Kane.Common.Enums;

/// <summary>Tipo de movimento no extrato de créditos. O valor é gravado como texto legível no banco.</summary>
public sealed class CreditEntryType : SmartEnum<CreditEntryType, string>
{
    /// <summary>Saldo inicial da sessão de demonstração.</summary>
    public static readonly CreditEntryType InitialGrant = new(nameof(InitialGrant), "InitialGrant");
    /// <summary>Valor reservado por um lance líder (negativo).</summary>
    public static readonly CreditEntryType BidHold = new(nameof(BidHold), "BidHold");
    /// <summary>Reserva devolvida quando outro participante cobriu o lance (positivo).</summary>
    public static readonly CreditEntryType BidRelease = new(nameof(BidRelease), "BidRelease");

    /// <summary>Recarga do saldo de um bot, para ele continuar jogando (positivo).</summary>
    public static readonly CreditEntryType Refill = new(nameof(Refill), "Refill");

    private CreditEntryType(string name, string value) : base(name, value) { }
}
