using Ardalis.SmartEnum;

namespace Kane.Common.Enums;

/// <summary>O valor é gravado como texto legível no banco.</summary>
public sealed class CreditEntryType : SmartEnum<CreditEntryType, string>
{
    public static readonly CreditEntryType InitialGrant = new(nameof(InitialGrant), "InitialGrant");
    public static readonly CreditEntryType BidHold = new(nameof(BidHold), "BidHold");
    public static readonly CreditEntryType BidRelease = new(nameof(BidRelease), "BidRelease");

    public static readonly CreditEntryType Refill = new(nameof(Refill), "Refill");

    private CreditEntryType(string name, string value) : base(name, value) { }
}
