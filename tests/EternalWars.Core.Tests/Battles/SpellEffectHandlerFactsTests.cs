using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Battles.Spells;
using EternalWars.Core.Domain.Magic;
using static EternalWars.Core.Domain.Battles.BattleSide;

namespace EternalWars.Core.Tests.Battles;

/// <summary>
/// The facts each kind's handler now tells (<see cref="ISpellEffectHandler.IsHostile"/>, <see cref="ISpellEffectHandler.EitherSide"/>,
/// <see cref="ISpellEffectHandler.SecondAim"/>) against the switches on the kind they replaced, for one effect of each kind and every shipped one.
/// </summary>
public sealed class SpellEffectHandlerFactsTests
{
    public static TheoryData<string> Columns() =>
    [
        "damage 30", "damage 30 drain% 50", "damage 30 area 3", "damage 30 attack -1 rounds 2", "heal 40", "buff attack 2 rounds 2",
        "buff martyr% 50 rounds 3", "curse attack -2 rounds 2", "curse controlled health 300 rounds 2 split", "summon inferno.imp 100",
        "revive 50 fallen", "dispel own", "dispel enemy", "dispel any", "slay 10", "zone area 2 enter 10 rounds 2", "move 5",
        "move field shadow again", "copy rounds 2", "raise 20 once", "sacrifice 10 per 5",
    ];

    [Theory]
    [MemberData(nameof(Columns))]
    public void TheHandlersFacts_AreTheOldSwitchesOnTheKind(string column) => AssertOldFacts(SpellEffect.Parse(column));

    [Fact]
    public void TheHandlersFacts_AreTheOldSwitchesOnTheKind_ForEveryShippedEffect()
    {
        var effects = SpellCatalog.Default.All.SelectMany(s => new[] { s.EffectAt(1), s.EffectAt(2), s.EffectAt(3) }).OfType<SpellEffect>().ToList();
        Assert.All(effects, AssertOldFacts);
        Assert.Equal(Enum.GetValues<SpellEffectKind>().Length, effects.Select(e => e.Kind).Distinct().Count());
    }

    [Fact]
    public void OnlyADrainAndMartyrdom_ChooseASecondStack()
    {
        var battle = TestBattle.Create();
        battle.Add(Attacker, TestBattle.Fixed("a", 1), 5, 0, 0);
        battle.Add(Attacker, TestBattle.Fixed("b", 1), 5, 0, 4);
        var none = SpellEffectHandlers.All.Where(h => h.Kind is not (SpellEffectKind.Damage or SpellEffectKind.Buff));
        Assert.All(none, h => Assert.Null(h.ChooseSecond(battle.State, Attacker, Known("heal 10"), null)));
        Assert.Null(SpellEffectHandlers.For(SpellEffectKind.Buff).ChooseSecond(battle.State, Attacker, Known("buff attack 1 rounds 2"), 1));
        Assert.NotNull(SpellEffectHandlers.For(SpellEffectKind.Buff).ChooseSecond(battle.State, Attacker, Known("buff martyr% 50 rounds 2"), 1));
    }

    private static KnownSpell Known(string column) =>
        new(SpellCatalog.Default.Get("light.bless") with { Effect = SpellEffect.Parse(column), Rank2 = null, Rank3 = null }, 1, 0);

    private static void AssertOldFacts(SpellEffect effect)
    {
        var handler = SpellEffectHandlers.For(effect.Kind);
        var hostile = effect.Kind is SpellEffectKind.Damage or SpellEffectKind.Curse or SpellEffectKind.Slay or SpellEffectKind.Zone
                      || (effect.Kind == SpellEffectKind.Dispel && effect.Dispels == DispelScope.Enemy);
        var eitherSide = effect.Kind == SpellEffectKind.Dispel && effect.Dispels == DispelScope.Any;
        var twoClicks = effect.Kind == SpellEffectKind.Move || effect.DrainPercent > 0 || effect.Modifiers.MartyrPercent > 0;
        var secondIsStack = effect.DrainPercent > 0 || effect.Modifiers.MartyrPercent > 0;

        Assert.Equal(hostile, handler.IsHostile(effect));
        Assert.Equal(eitherSide, handler.EitherSide(effect));
        Assert.Equal(twoClicks, handler.SecondAim(effect) != SpellSecondAim.None);
        Assert.Equal(secondIsStack, handler.SecondAim(effect) == SpellSecondAim.Stack);
        Assert.Equal((hostile, eitherSide, twoClicks, secondIsStack), (effect.IsHostile, effect.EitherSide, effect.TwoClicks, effect.SecondIsStack));
    }
}
