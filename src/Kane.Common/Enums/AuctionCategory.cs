using Ardalis.SmartEnum;

namespace Kane.Common.Enums;

public sealed class AuctionCategory : SmartEnum<AuctionCategory, string>
{
    public static readonly AuctionCategory Music = new(nameof(Music), "Music");
    public static readonly AuctionCategory Photography = new(nameof(Photography), "Photography");
    public static readonly AuctionCategory Timepieces = new(nameof(Timepieces), "Timepieces");
    public static readonly AuctionCategory Maps = new(nameof(Maps), "Maps");
    public static readonly AuctionCategory Furniture = new(nameof(Furniture), "Furniture");
    public static readonly AuctionCategory Electronics = new(nameof(Electronics), "Electronics");
    public static readonly AuctionCategory Collectibles = new(nameof(Collectibles), "Collectibles");
    public static readonly AuctionCategory Science = new(nameof(Science), "Science");
    public static readonly AuctionCategory Other = new(nameof(Other), "Other");

    private AuctionCategory(string name, string value) : base(name, value) { }
}
