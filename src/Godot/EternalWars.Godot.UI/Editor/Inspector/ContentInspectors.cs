using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Editor.Inspector;

/// <summary>What signs say.</summary>
internal sealed class SignPostInspector : InspectorSection<SignPost>
{
    protected override void Show(InspectorForm form, IReadOnlyList<SignPost> signs)
    {
        var row = new HBoxContainer();
        form.In(InspectorPart.Messages).AddChild(row);
        form.Text(row, Texts.Line("editor.object.message"), ObjectProperties.SignMessage, signs, Texts.Line("editor.object.sign-tip"), UiSizes.InspectorTextWidth);
    }
}

/// <summary>Prisons' hero (or one drawn at start) and level (0 = rolled).</summary>
internal sealed class PrisonInspector : InspectorSection<Prison>
{
    protected override void Show(InspectorForm form, IReadOnlyList<Prison> prisons)
    {
        var row = new HBoxContainer();
        form.In(InspectorPart.Contents).AddChild(row);
        form.Picker(row, Texts.Line("editor.object.prisoner"), [PickerItem.None(Texts.Line("editor.object.random-start")), .. form.HeroItems()],
            ObjectProperties.PrisonHero, prisons, h => h?.Value ?? "", k => k.Length > 0 ? new HeroTypeId(k) : (HeroTypeId?)null);
        form.Spin(row, Texts.Line("editor.object.level"), 0, 75, ObjectProperties.PrisonLevel, prisons, l => l ?? 0, n => n == 0 ? null : n);
    }
}

/// <summary>Artifact pickups' artifact (or one of its tier drawn at start), and one scroll's spell (ADR-136).</summary>
internal sealed class ArtifactPickupInspector : InspectorSection<ArtifactPickup>
{
    protected override void Show(InspectorForm form, IReadOnlyList<ArtifactPickup> pickups)
    {
        var row = new HBoxContainer();
        form.In(InspectorPart.Contents).AddChild(row);
        var random = pickups.Select(p => p.Definition.Name).Distinct().Count() == 1
            ? Texts.Line("editor.object.random-named", ("kind", pickups[0].Definition.Name)) : Texts.Line("editor.object.random-start");

        // A written scroll counts as its blank artifact here; the spell row below sets what is written on it.
        var artifact = new ObjectProperty<ArtifactPickup, ArtifactId?>(
            ObjectProperties.PickupArtifact.Step, p => p.Artifact is { } current ? ArtifactCatalog.BaseOf(current) : (ArtifactId?)null, (e, p, v) => e.Contents.SetArtifactPickup(p.Id, v));
        form.Picker(row, Texts.Line("editor.object.artifact"), [PickerItem.None(random), .. form.ArtifactItems()], artifact, pickups,
            a => a?.Value ?? "", k => k.Length > 0 ? new ArtifactId(k) : (ArtifactId?)null);

        // A spell scroll (ADR-136): the spell written on it, or a random one of its level drawn at game start.
        var catalog = form.Scenario.Artifacts;
        if (pickups.Count == 1 && pickups[0].Artifact is { } chosen && catalog.TryGet(chosen, out var scroll) && scroll.ScrollLevel is { } level)
        {
            var spellRow = new HBoxContainer();
            form.Box.AddChild(spellRow);
            var spells = InspectorForm.SpellItems(catalog.ScrollSpells(level).Select(id => catalog.Spells.Get(id)));
            var spell = PicturePicker.Add(spellRow, Texts.Line("editor.object.spell"),
                [PickerItem.None(Texts.Line("editor.object.random-spell", ("level", level))), .. spells], scroll.Spell?.Value ?? "");
            spell.Picked += written => form.Edit(() => form.Editor.Contents.SetArtifactPickup(pickups[0].Id,
                written.Length > 0 ? ArtifactCatalog.WithSpell(chosen, new SpellId(written)) : ArtifactCatalog.BaseOf(chosen)));
        }
    }
}

/// <summary>Witch huts' two skills, both set or both rolled at start.</summary>
internal sealed class WitchHutInspector : InspectorSection<WitchHut>
{
    protected override void Show(InspectorForm form, IReadOnlyList<WitchHut> huts)
    {
        var row = new HBoxContainer();
        form.In(InspectorPart.Contents).AddChild(row);
        List<PickerItem> skills = [PickerItem.None(Texts.Line("editor.object.rolled-start")), .. InspectorForm.SkillItems()];
        var shared = ObjectProperties.WitchHutSkills.Shared(huts);
        var first = PicturePicker.Add(row, Texts.Line("editor.object.skills"), skills, shared.Differs ? null : shared.Value.ElementAtOrDefault(0).Value);
        var second = PicturePicker.Add(row, Texts.Line("editor.object.skills-and"), skills, shared.Differs ? null : shared.Value.ElementAtOrDefault(1).Value);
        form.Box.AddChild(new Label { Text = Texts.Key("editor.object.skills-tip") });
        void ApplyHut()
        {
            // Both or neither: a half-set hut waits for its second skill.
            if (!first.Differs && !second.Differs && (first.Value().Length > 0) == (second.Value().Length > 0))
            {
                form.Edit(() => ObjectProperties.WitchHutSkills.Apply(form.Editor, huts, first.Value().Length > 0 ? [first.Value(), second.Value()] : []));
            }
        }

        first.Picked += _ => ApplyHut();
        second.Picked += _ => ApplyHut();
    }
}

/// <summary>Only shrines with the same spell pool share a picker. Warcry sites have a fixed lesson.</summary>
internal sealed class ShrineInspector : InspectorSection<Shrine>
{
    protected override void Show(InspectorForm form, IReadOnlyList<Shrine> shrines)
    {
        var site = shrines[0].Definition;
        if (shrines.Any(s => s.Definition.Id != site.Id))
        {
            form.In(InspectorPart.Contents).AddChild(new Label
            {
                Text = Texts.Key("editor.object.shrines-differ"), ThemeTypeVariation = UiTheme.QuietLabel,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            });
            return;
        }

        if (ShrineRules.IsWarcry(site))
        {
            form.In(InspectorPart.Contents).AddChild(new Label
            {
                Text = Texts.Line("browse.rule.warcry", ("calls", AdventureIntel.WarcryLesson(site.Amount))),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            });
            return;
        }

        var row = new HBoxContainer();
        form.In(InspectorPart.Contents).AddChild(row);
        var spells = InspectorForm.SpellItems(ShrineRules.Candidates(form.Scenario.Spells, site));
        form.Picker(row, Texts.Line("editor.object.spell"), [PickerItem.None(Texts.Line("editor.object.drawn-start")), .. spells],
            ObjectProperties.ShrineSpell, shrines, s => s?.Value ?? "", k => k.Length > 0 ? new SpellId(k) : (SpellId?)null);
    }
}

/// <summary>Treasure chests' fixed gold and experience, or rolled values; the three fields are one value set on every chest.</summary>
internal sealed class TreasureChestInspector : InspectorSection<TreasureChest>
{
    protected override void Show(InspectorForm form, IReadOnlyList<TreasureChest> chests)
    {
        var row = new HBoxContainer();
        form.In(InspectorPart.Contents).AddChild(row);
        var shared = ObjectProperties.ChestValues.Shared(chests);
        var values = shared.Differs ? null : shared.Value;
        var fixedValues = new CheckBox { Text = shared.Differs ? $"{Texts.Line("editor.object.fixed-values")} ({InspectorForm.Differs})"
            : Texts.Line("editor.object.fixed-values"), ButtonPressed = values is not null };
        row.AddChild(fixedValues);
        var gold = row.AddSpin(Texts.Line("editor.object.gold"), values?.Gold ?? 1000, 0, 100000);
        var experience = row.AddSpin(Texts.Line("editor.object.xp"), values?.Experience ?? 500, 0, 100000);
        if (shared.Differs)
        {
            // The values are one value: they are set after "Fixed values" is ticked (which sets the shown defaults on every chest).
            InspectorForm.ShowDiffers(gold);
            InspectorForm.ShowDiffers(experience);
            gold.Editable = false;
            experience.Editable = false;
        }

        void ApplyChest() => form.Edit(() => ObjectProperties.ChestValues.Apply(
            form.Editor, chests, fixedValues.ButtonPressed ? new ChestValues((int)gold.Value, (int)experience.Value) : null));
        fixedValues.Toggled += _ => ApplyChest();
        if (!shared.Differs)
        {
            InspectorForm.OnNumber(gold, false, _ => ApplyChest());
            InspectorForm.OnNumber(experience, false, _ => ApplyChest());
        }
    }
}

/// <summary>A two-way gate's link (changed with the LinkGates tool).</summary>
internal sealed class TwoWayGateInspector : InspectorSection<TwoWayGate>
{
    protected override void Show(InspectorForm form, IReadOnlyList<TwoWayGate> gates) => GateLink.Show(form, gates);
}

/// <summary>A one-way gate's exit (changed with the LinkGates tool).</summary>
internal sealed class OneWayGateInspector : InspectorSection<OneWayGateEntrance>
{
    protected override void Show(InspectorForm form, IReadOnlyList<OneWayGateEntrance> gates) => GateLink.Show(form, gates);
}

/// <summary>How a gate's link is changed; the link itself is a jump link (<see cref="InspectorForm.Links"/>).</summary>
internal static class GateLink
{
    public static void Show<T>(InspectorForm form, IReadOnlyList<T> gates)
        where T : MapObject
    {
        form.In(InspectorPart.Links);
        if (form.Single(gates, Texts.Line("editor.object.the-link")) is not { } gate)
        {
            return;
        }

        form.Box.AddChild(new Label
        {
            Text = gate.TeleportTarget switch
            {
                null => Texts.Line("editor.object.not-linked"),
                { } target when form.Scenario.FindObject(target) is null => Texts.Line("editor.object.linked-off-map", ("target", target.Value)),
                _ => Texts.Line("editor.object.link-tip"),
            },
        });
    }
}

/// <summary>A resource pile's fixed amount, or that it is rolled.</summary>
internal sealed class ResourcePileInspector : InspectorSection<ResourcePile>
{
    protected override void Show(InspectorForm form, IReadOnlyList<ResourcePile> piles)
    {
        form.In(InspectorPart.Contents);
        if (form.Single(piles, Texts.Line("editor.object.the-amount")) is { } pile)
        {
            form.Box.AddChild(new Label { Text = pile.Amount is { } fixedAmount ? $"{fixedAmount} {pile.Resource.Name()}"
                : Texts.Line("editor.object.amount-rolled", ("resource", pile.Resource)) });
        }
    }
}

/// <summary>The arena place (ADR-097): what it means for the battle of day 2.</summary>
internal sealed class CombatPlaceInspector : InspectorSection<CombatPlace>
{
    protected override void Show(InspectorForm form, IReadOnlyList<CombatPlace> places)
    {
        if (form.Single(places, Texts.Line("editor.object.the-arena")) is not { } place)
        {
            return;
        }

        var arena = form.Scenario.Rules.Arena;
        var text = place.Footprint.IsAdjacent
            ? Texts.Line("editor.object.arena-marker")
            : Texts.Line(arena ? Texts.Key("editor.object.arena-battle")
                : Texts.Key("editor.object.arena-battle-not-yet"), ("defender", place.VisitPosition), ("attacker", place.AttackCell));
        if (place.Footprint.IsAdjacent && !arena)
        {
            text += " " + Texts.Line("check.arena.place-unused", ("place", place.Definition.Name));
        }

        form.Box.AddChild(new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = UiSizes.Width(UiSizes.InspectorNoteWidth),
        });
    }
}

/// <summary>Quest objects' quest: one of the map's quest events.</summary>
internal sealed class QuestSiteInspector : InspectorSection<QuestSite>
{
    protected override void Show(InspectorForm form, IReadOnlyList<QuestSite> sites) =>
        form.EventChoice(Texts.Line("editor.object.quest"), MapEventKind.Quest, ObjectProperties.QuestSiteQuest.Shared(sites),
            name => ObjectProperties.QuestSiteQuest.Apply(form.Editor, sites, name));
}
