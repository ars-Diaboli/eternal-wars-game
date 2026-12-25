using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Editor.Inspector;

/// <summary>
/// Pandora's Boxes (ADR-100): for one box what it gives, its guard and the message shown when it opens; for one or several the hero
/// event they run. Skills, artifacts, creatures and guard stacks list what the box has and one empty row to add another; picking
/// "none" removes an entry.
/// </summary>
internal sealed class PandorasBoxInspector : InspectorSection<PandorasBox>
{
    protected override void Show(InspectorForm form, IReadOnlyList<PandorasBox> boxes)
    {
        form.In(InspectorPart.Contents);
        if (form.Single(boxes, Texts.Line("editor.pandora.the-contents")) is { } box)
        {
            ShowContents(form, box);
        }

        form.EventChoice(Texts.Line("editor.pandora.event"), MapEventKind.Hero, ObjectProperties.BoxEvent.Shared(boxes),
            name => ObjectProperties.BoxEvent.Apply(form.Editor, boxes, name));
    }

    private static void ShowContents(InspectorForm form, PandorasBox box)
    {
        var panel = form.In(InspectorPart.Contents);
        var c = box.Contents;
        var changed = new List<Action<Action>>();
        panel.AddHeading(Texts.Line("editor.pandora.gives"));
        var resourceRow = new HFlowContainer();
        panel.AddChild(resourceRow);
        var resources = Enum.GetValues<ResourceType>().Select(r => (Resource: r, Spin: resourceRow.AddSpin(r.Name(), c.Resources[r], 0, 1000000))).ToList();
        var heroRow = new HFlowContainer();
        panel.AddChild(heroRow);
        var experience = heroRow.AddSpin(Texts.Line("editor.object.xp"), c.Experience, 0, 1000000);
        var mana = heroRow.AddSpin(Texts.Line("stat.mana"), c.Mana, 0, 999);
        var morale = heroRow.AddSpin(Texts.Line("editor.pandora.morale"), c.Morale, 0, PandorasBoxRules.MaxMoraleOrLuck);
        var luck = heroRow.AddSpin(Texts.Line("editor.pandora.luck"), c.Luck, 0, PandorasBoxRules.MaxMoraleOrLuck);
        var statRow = new HFlowContainer();
        panel.AddChild(statRow);
        var stats = Enum.GetValues<PrimaryStat>().Select(s => (Stat: s, Spin: statRow.AddSpin(s.Name(), c.Stat(s), 0, 99))).ToList();
        foreach (var spin in resources.Select(r => r.Spin).Concat(stats.Select(s => s.Spin)).Concat([experience, mana, morale, luck]))
        {
            changed.Add(apply => InspectorForm.OnNumber(spin, false, _ => apply()));
        }

        panel.AddHeading(Texts.Line("editor.pandora.skills"));
        List<PickerItem> skillItems = [PickerItem.None(Texts.Line("editor.inspector.none")), .. InspectorForm.SkillItems()];
        var levelItems = Enum.GetValues<SkillLevel>().Where(l => l > SkillLevel.None).Select(l => (l.Name(), l)).ToList();
        var skills = c.Skills.OrderBy(s => s.Key).Select(s => (s.Key.Value, s.Value)).Append(("", SkillLevel.Basic)).Select(entry =>
        {
            var row = new HBoxContainer();
            panel.AddChild(row);
            var skill = PicturePicker.Add(row, Texts.Line("editor.pandora.skill"), skillItems, entry.Item1);
            var level = row.AddChoice("at", levelItems, entry.Item2);
            changed.Add(apply => skill.Picked += _ => apply());
            changed.Add(apply => level.Button.ItemSelected += _ => apply());
            return (Skill: skill, Level: level);
        }).ToList();

        panel.AddHeading(Texts.Line("editor.pandora.artifacts"));
        List<PickerItem> artifactItems = [PickerItem.None(Texts.Line("editor.inspector.none")), .. form.ArtifactItems()];
        var artifacts = c.Artifacts.Select(a => a.Value).Append("").Select(id =>
        {
            var row = new HBoxContainer();
            panel.AddChild(row);
            var artifact = PicturePicker.Add(row, Texts.Line("editor.object.artifact"), artifactItems, id);
            changed.Add(apply => artifact.Picked += _ => apply());
            return artifact;
        }).ToList();

        var messages = form.In(InspectorPart.Messages);
        var messageRow = new HBoxContainer();
        messages.AddChild(messageRow);
        messageRow.AddChild(new Label { Text = Texts.Key("editor.object.message") });
        var message = new LineEdit { Text = box.Message ?? "", CustomMinimumSize = UiSizes.Width(UiSizes.InspectorTextWidth),
            PlaceholderText = Texts.Key("editor.pandora.message-tip") };
        messageRow.AddChild(message);

        List<(PicturePicker Creature, SpinBox Count)>? joining = null, guard = null;
        void Changed() => Apply();
        joining = form.StackRows(panel, Texts.Line("editor.pandora.joining"), c.Creatures, Changed);
        guard = form.StackRows(form.In(InspectorPart.Guard), Texts.Line("editor.pandora.guards"), box.Guard, Changed);

        void Apply() => form.Edit(() => form.Editor.Contents.SetPandorasBox(
            box.Id,
            new BoxContents
            {
                Resources = resources.Aggregate(ResourceSet.Empty, (sum, r) => sum + ResourceSet.Of(r.Resource, (int)r.Spin.Value)),
                Experience = (int)experience.Value,
                Mana = (int)mana.Value,
                Morale = (int)morale.Value,
                Luck = (int)luck.Value,
                Attack = (int)stats.First(s => s.Stat == PrimaryStat.Attack).Spin.Value,
                Defense = (int)stats.First(s => s.Stat == PrimaryStat.Defense).Spin.Value,
                SpellPower = (int)stats.First(s => s.Stat == PrimaryStat.SpellPower).Spin.Value,
                Knowledge = (int)stats.First(s => s.Stat == PrimaryStat.Knowledge).Spin.Value,
                Skills = skills.Where(s => s.Skill.Value().Length > 0).GroupBy(s => s.Skill.Value()).ToDictionary(g => new Core.Domain.Common.SkillId(g.Key), g => g.Last().Level.Value()),
                Artifacts = [.. artifacts.Select(a => a.Value()).Where(a => a.Length > 0)],
                Creatures = InspectorForm.Stacks(joining!),
            },
            InspectorForm.Stacks(guard!),
            message.Text));

        foreach (var hook in changed)
        {
            hook(Apply);
        }

        message.TextSubmitted += _ => Apply();
        message.FocusExited += Apply;
    }
}
