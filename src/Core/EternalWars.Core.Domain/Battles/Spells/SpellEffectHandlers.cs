using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles.Spells;

/// <summary>
/// The registry of battle spell effects: the one <see cref="ISpellEffectHandler"/> of each <see cref="SpellEffectKind"/>. The aim checks
/// (<see cref="BattleMagic.CastRefusal"/>), the resolver and the battle AI ask it instead of switching on the kind, so a new effect kind is its
/// head in <see cref="Magic.Parsing.SpellEffectHeads"/> (and any new words in <see cref="Magic.Parsing.SpellEffectWords"/>) plus one handler class
/// registered here (a test checks every kind has exactly one).
/// </summary>
internal static class SpellEffectHandlers
{
    /// <summary>Every handler, in <see cref="SpellEffectKind"/> order.</summary>
    public static IReadOnlyList<ISpellEffectHandler> All { get; } =
    [
        new DamageHandler(),
        new HealHandler(),
        new BuffHandler(),
        new CurseHandler(),
        new SummonHandler(),
        new ReviveHandler(),
        new DispelHandler(),
        new SlayHandler(),
        new ZoneHandler(),
        new MoveHandler(),
        new CopyHandler(),
        new RaiseHandler(),
        new SacrificeHandler(),
    ];

    /// <summary>The handlers by the kind's number (the effect's facts, such as <see cref="SpellEffect.IsHostile"/>, are asked often).</summary>
    private static readonly ISpellEffectHandler?[] ByKind = ByNumber();

    /// <summary>The handler of the kind.</summary>
    public static ISpellEffectHandler For(SpellEffectKind kind) =>
        (uint)kind < (uint)ByKind.Length && ByKind[(int)kind] is { } handler
            ? handler
            : throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unregistered spell effect kind.");

    private static ISpellEffectHandler?[] ByNumber()
    {
        var byKind = new ISpellEffectHandler?[All.Max(h => (int)h.Kind) + 1];
        foreach (var handler in All)
        {
            byKind[(int)handler.Kind] = handler;
        }

        return byKind;
    }
}
