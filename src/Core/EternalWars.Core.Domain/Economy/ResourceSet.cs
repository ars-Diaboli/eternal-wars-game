namespace EternalWars.Core.Domain.Economy;

public enum ResourceType
{
    Gold,
    Lumber,
    Ore,
    Crystal,
    Mercury,
    Sulfur,
}

/// <summary>Immutable bag of the six resources.</summary>
public readonly record struct ResourceSet(
    int Gold = 0,
    int Lumber = 0,
    int Ore = 0,
    int Crystal = 0,
    int Mercury = 0,
    int Sulfur = 0)
{
    public static ResourceSet Empty { get; } = new();

    public bool IsEmpty => this == Empty;

    public static ResourceSet Of(ResourceType type, int amount) => type switch
    {
        ResourceType.Gold => new(Gold: amount),
        ResourceType.Lumber => new(Lumber: amount),
        ResourceType.Ore => new(Ore: amount),
        ResourceType.Crystal => new(Crystal: amount),
        ResourceType.Mercury => new(Mercury: amount),
        ResourceType.Sulfur => new(Sulfur: amount),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public int this[ResourceType type] => type switch
    {
        ResourceType.Gold => Gold,
        ResourceType.Lumber => Lumber,
        ResourceType.Ore => Ore,
        ResourceType.Crystal => Crystal,
        ResourceType.Mercury => Mercury,
        ResourceType.Sulfur => Sulfur,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public bool CanAfford(ResourceSet cost) =>
        Gold >= cost.Gold && Lumber >= cost.Lumber && Ore >= cost.Ore &&
        Crystal >= cost.Crystal && Mercury >= cost.Mercury && Sulfur >= cost.Sulfur;

    public static ResourceSet operator +(ResourceSet a, ResourceSet b) => new(
        Add(a.Gold, b.Gold), Add(a.Lumber, b.Lumber), Add(a.Ore, b.Ore),
        Add(a.Crystal, b.Crystal), Add(a.Mercury, b.Mercury), Add(a.Sulfur, b.Sulfur));

    // Automatic income cannot be refused. Voluntary transfers check capacity before spending.
    private static int Add(int a, int b) => Clamp((long)a + b);

    private static int Clamp(long value) => (int)Math.Clamp(value, int.MinValue, int.MaxValue);

    public long RoomFor(ResourceType resource) => (long)int.MaxValue - this[resource];

    public static ResourceSet operator -(ResourceSet a, ResourceSet b) => new(
        Clamp((long)a.Gold - b.Gold), Clamp((long)a.Lumber - b.Lumber), Clamp((long)a.Ore - b.Ore),
        Clamp((long)a.Crystal - b.Crystal), Clamp((long)a.Mercury - b.Mercury), Clamp((long)a.Sulfur - b.Sulfur));

    public static ResourceSet operator *(ResourceSet a, int factor) => new(
        Clamp((long)a.Gold * factor), Clamp((long)a.Lumber * factor), Clamp((long)a.Ore * factor),
        Clamp((long)a.Crystal * factor), Clamp((long)a.Mercury * factor), Clamp((long)a.Sulfur * factor));
}
