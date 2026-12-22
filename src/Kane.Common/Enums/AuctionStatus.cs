using Ardalis.SmartEnum;

namespace Kane.Common.Enums;

public sealed class AuctionStatus : SmartEnum<AuctionStatus, string>
{
    public static readonly AuctionStatus Open = new(nameof(Open), "Open");
    public static readonly AuctionStatus Closed = new(nameof(Closed), "Closed");

    private AuctionStatus(string name, string value) : base(name, value) { }
}
