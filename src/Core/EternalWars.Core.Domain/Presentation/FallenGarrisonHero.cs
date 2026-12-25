using EternalWars.Core.Domain.Events;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The garrison hero beaten just now (ADR-112). Its town falls right after it and the status line holds one line, so the town's line tells of the
/// hero too. A LAN player with refog may not hear of the town (ADR-520): a hero nobody asked for is forgotten when a turn starts.
/// </summary>
public sealed class FallenGarrisonHero
{
    private HeroDefeated? _beaten;

    public void Note(HeroDefeated defeat) => _beaten = defeat;

    /// <summary>The name of the hero its owner lost with the town in <paramref name="change"/>, told once; null for none.</summary>
    public string? FellWith(ObjectOwnerChanged change)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (_beaten is not { Town: { } town } beaten || town != change.Object || beaten.Owner != change.Previous)
        {
            return null;
        }

        _beaten = null;
        return beaten.Name;
    }

    /// <summary>A turn started: a town that changes hands from now on did not fall with the hero.</summary>
    public void Forget() => _beaten = null;
}
