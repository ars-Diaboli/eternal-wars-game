using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Armies;

/// <summary>
/// Names an army a command acts on (ADR-407): an own hero's on the map (<see cref="Hero"/>), or a town's garrison or visiting hero's
/// (<see cref="Town"/> and <see cref="Which"/>). Exactly one of <see cref="Hero"/> and <see cref="Town"/> is given.
/// </summary>
public sealed record ArmyRef(HeroId? Hero = null, MapObjectId? Town = null, TownArmy Which = TownArmy.Garrison)
{
    public static ArmyRef OfHero(HeroId hero) => new(Hero: hero);

    public static ArmyRef OfTown(MapObjectId town, TownArmy which) => new(Town: town, Which: which);

    public override string ToString() => Hero is { } hero ? hero.ToString() : $"{Town} {Which}";
}
