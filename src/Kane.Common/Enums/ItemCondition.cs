using Ardalis.SmartEnum;

namespace Kane.Common.Enums;

public sealed class ItemCondition : SmartEnum<ItemCondition, string>
{
    public static readonly ItemCondition Excellent = new(nameof(Excellent), "Excellent");
    public static readonly ItemCondition Good = new(nameof(Good), "Good");
    public static readonly ItemCondition Worn = new(nameof(Worn), "Worn");
    public static readonly ItemCondition Restored = new(nameof(Restored), "Restored");

    private ItemCondition(string name, string value) : base(name, value) { }
}
