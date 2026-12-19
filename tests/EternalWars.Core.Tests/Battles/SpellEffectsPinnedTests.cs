using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Tests.Battles;

/// <summary>
/// Every shipped spell's battle effect at each rank, as its readers see it (every public property of <see cref="SpellEffect"/> but the kind's
/// options object itself), and the refusal of each bad <c>battle</c> column the tests know: pinned, so a change to how the columns are read
/// (<see cref="Domain.Magic.Parsing.SpellEffectReader"/>) that changes an effect or a message shows here.
/// </summary>
public sealed class SpellEffectsPinnedTests
{
    /// <summary>Bad columns: those the grammar tests refuse, and one more for each rule the reader checks.</summary>
    private static readonly string[] BadColumns =
    [
        "curse frenzied turns 0", "curse confused turns 1 rounds 2", "heal 20 turns 1", "buff attack 2 health 300 rounds 2",
        "curse controlled rounds 2 targets 2", "buff controlled rounds 2", "curse frenzied rounds 1 enemies", "heal 40 splash 50",
        "buff attack 1 rounds 3 lasting", "damage 40 ring", "dispel some", "revive 0", "zone line 5 enter 30", "zone enter 30 rounds 3",
        "zone area 3 line 5 rounds 3", "zone area 3 attack 2 rounds 3", "damage 30 line 5", "damage 30 blocks", "copy", "copy rounds 0",
        "copy rounds 2 targets 2", "copy rounds 2 attack 1", "damage 30 survives 1", "raise 0", "raise 15 twice", "sacrifice 10",
        "sacrifice 10 per 0", "sacrifice 0 per 5", "curse attack -1 martyr% 50 rounds 2", "buff martyr% 50 rounds 3 allies",
        "buff martyr% 150 rounds 3", "buff attack 1 martyr-defense 2 rounds 3", "curse controlled rounds 2 split", "buff attack 3", "curse rounds 2",
        "damage 10 area", "heal", "damage 10 sparkle 3", "heal 40 rubble", "damage 70 rubble", "damage 70 column 1 rubble",
        "summon inferno.imp 100 kinds 2", "summon inferno.imp 100 lasting", "dispel own refund% 150", "curse entangled rounds 1 hit 0",
        "damage 50 spare-own-demons", "damage 50 all own% 120", "buff attack 2 rounds 2 cure", "damage 35 area 3 targets 2", "damage 40 targets 0",
        "buff attack 3 rounds 3 spare-own", "damage 40 spare-own", "move 0", "move", "move field rounds 2", "move 10 targets 2",
        "move field attack 2", "buff attack 2 rounds 2 shadow", "damage 30 again", "heal 20 drain% 50", "damage 30 area 3 drain% 50",
        "damage 30 drain-revive", "damage 30 drain% 0", "damage 30 cure", "damage 30 cure 3", "", "fly 3", "damage x", "summon sylvan.pegasus",
        "damage 30 speed -1", "heal 20 area 0", "damage 20 area 3 ring column 2", "slay 0", "revive 50 fallen lasting area 0", "zone area 2 rounds 0",
        "zone area 2 column 2 rounds 2", "zone line 4 wide 2 ring rounds 2", "zone area 2 wide 2 rounds 2", "curse attack -1 turns 2 turns 3",
        "curse attack -1 health 0 rounds 2", "curse controlled health -5 rounds 2", "curse controlled health 50 rounds 2 area 3",
        "damage 10 shadow", "move 3 shadow attack 1", "move 3 area 2", "move 3 walls 1", "move 3 living", "heal 10 drain-revive",
        "copy rounds 2 survives -1", "copy turns 2", "copy rounds 2 area 2", "copy rounds 2 walls 1", "copy rounds 2 living",
        "buff attack 1 martyr% 50 rounds 3 targets 2", "buff martyr% 50 martyr-defense -1 rounds 3", "buff attack 1 split rounds 2",
        "heal 10 revive% 101", "dispel enemy sap-power -1", "heal -5", "damage 70 area 3 ring rubble", "damage 50 spare-own-demons area 0",
        "zone area 2 attack 1 rounds 2 targets 2", "buff blind rounds 2 roll up", "damage 30 splash 10 lasting turns 2",
        "heal 30 area 3 splash 10 ring", "buff attack 1 rounds 2 survives 1 shadow", "curse frenzied turns 0 health 0 split",
        "damage 10 stun% 10 rounds 2 area", "zone line 3 enter 5 heal 5 rounds 2 targets 3 spare-own",
        "dispel own rounds 2 lasting", "raise 10 once more", "sacrifice 10 per 5 more", "summon inferno.imp 0", "move field again again-attack shadow area 1",
    ];

    [Fact]
    public void EveryShippedSpellEffect_AndEveryBadColumnsRefusal_IsPinned()
    {
        var text = new StringBuilder();
        foreach (var spell in SpellCatalog.Default.All.OrderBy(s => s.Id.Value, StringComparer.Ordinal))
        {
            for (var rank = 1; rank <= 3; rank++)
            {
                text.Append(spell.Id.Value).Append(' ').Append(rank).Append(": ").Append(Describe(spell.EffectAt(rank))).Append('\n');
            }
        }

        text.Append('\n');
        foreach (var column in BadColumns)
        {
            string refusal;
            try
            {
                refusal = "read as " + Describe(SpellEffect.Parse(column));
            }
            catch (FormatException e)
            {
                refusal = e.Message;
            }

            text.Append('\'').Append(column).Append("' → ").Append(refusal).Append('\n');
        }

        Pinned.Check(
            Path.Combine(Pinned.Folder(), "SpellEffects.txt"),
            text.ToString(),
            "A shipped spell now reads to another effect, or a bad battle column is refused with another message.");
    }

    /// <summary>
    /// Every public property of the effect by name, but the kind's options object and <see cref="SpellEffect.SecondAim"/> (their values show through
    /// the others: the options' fields, <see cref="SpellEffect.TwoClicks"/> and <see cref="SpellEffect.SecondIsStack"/>), and whose spells a dispel takes
    /// off for any other kind (nothing reads it there; a summon, Raise Dead and a sacrifice said Own, the others Any).
    /// </summary>
    private static string Describe(SpellEffect? effect) => effect is null
        ? "none"
        : string.Join(", ", typeof(SpellEffect).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.Name is not ("Options" or "SecondAim") && p.GetIndexParameters().Length == 0)
            .Where(p => p.Name != nameof(SpellEffect.Dispels) || effect.Kind == SpellEffectKind.Dispel)
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .Select(p => $"{p.Name}={Value(p.GetValue(effect))}"));

    private static string Value(object? value) => value switch
    {
        null => "null",
        string s => s,
        IEnumerable items => "[" + string.Join("|", items.Cast<object?>().Select(Value)) + "]",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => RecordText(value),
    };

    // Compiler-generated record ToString formats nested numbers with CurrentCulture.
    private static string RecordText(object value)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            return value.ToString() ?? "";
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
