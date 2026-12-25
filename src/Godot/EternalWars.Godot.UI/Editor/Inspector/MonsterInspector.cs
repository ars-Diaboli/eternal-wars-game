using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Editor.Inspector;

/// <summary>
/// Monsters, one or several (ADR-255). Identity: creature, count (0 = rolled) and a random tier (ADR-126). Guard: disposition, whether
/// it never flees and its guard mode. Every field sets the one value on each monster shown.
/// </summary>
internal sealed class MonsterInspector : InspectorSection<MonsterGuard>
{
    protected override void Show(InspectorForm form, IReadOnlyList<MonsterGuard> monsters)
    {
        var row = new HBoxContainer();
        form.Box.AddChild(row);
        form.Picker(row, Texts.Line("editor.object.creature"), form.CreatureItems(), ObjectProperties.MonsterCreature, monsters, c => c.Value,
            k => new CreatureId(k));
        form.Spin(row, Texts.Line("editor.object.count"), 0, 999, ObjectProperties.MonsterCount, monsters, c => c ?? 0, n => n > 0 ? n : null);

        var row2 = new HBoxContainer();
        form.In(InspectorPart.Guard).AddChild(row2);
        form.Choice(row2, Texts.Line("editor.monster.disposition"), Enum.GetValues<GuardDisposition>().Select(d => (d.Name(), d)),
            ObjectProperties.MonsterDisposition, monsters);
        form.Check(row2, Texts.Line("editor.monster.never-flees"), ObjectProperties.MonsterNeverFlees, monsters);

        var row3 = new HBoxContainer();
        form.Box.AddChild(row3);
        form.Choice(row3, Texts.Line("editor.monster.guard-mode"), new[]
        {
            (Texts.Line("editor.monster.guard-classic"), GuardMode.Classic),
            (Texts.Line("editor.monster.guard-area"), GuardMode.Area),
        }, ObjectProperties.MonsterGuardMode, monsters);

        // A random monster (ADR-126): the creature above only shows it; the game start draws one of the tier.
        var row4 = new HBoxContainer();
        form.In(InspectorPart.Identity).AddChild(row4);
        var tiers = new[] { (Texts.Line("editor.monster.fixed"), (int?)null), (Texts.Line("editor.monster.any-tier"), 0) }
            .Concat(Enumerable.Range(1, CreatureDefinition.MaxTier).Select(t => (Texts.Line("editor.monster.random-tier", ("tier", t)), (int?)t)));
        form.Choice(row4, Texts.Line("editor.monster.random"), tiers, ObjectProperties.MonsterRandomTier, monsters);
    }
}
