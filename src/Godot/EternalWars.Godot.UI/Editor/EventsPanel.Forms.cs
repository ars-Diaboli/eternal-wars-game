using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>The Events tab's simple forms, each of which writes a new event.</summary>
public partial class EventsPanel
{
    // Simple event forms --------------------------------------------------------------------------------------------

    /// <summary>A form that writes a new event (HoMM3's timed events, event cells, town events and quests, ADR-115); the result is an ordinary tree.</summary>
    private void ShowForm(string form)
    {
        var scenario = _editor.Scenario;
        Heading(form switch
        {
            "timed" => Texts.Line("editor.events.form-timed"),
            "cell" => Texts.Line("editor.events.form-cell"),
            "town" => Texts.Line("editor.events.form-town"),
            _ => Texts.Line("editor.events.form-quest"),
        });
        var row = Row();
        row.AddChild(new Label { Text = Texts.Key("editor.events.name") });
        var name = new LineEdit { Text = _editor.MapEvents.UnusedName(form), CustomMinimumSize = UiSizes.Width(UiSizes.EventNameWidth) };
        row.AddChild(name);

        var message = new TextEdit
        {
            PlaceholderText = form == "quest" ? Texts.Key("editor.events.quest-proposal") : Texts.Key("editor.events.message"),
            CustomMinimumSize = UiSizes.Height(60),
            WrapMode = TextEdit.LineWrappingMode.Boundary,
        };
        _box.AddChild(message);

        SpinBox? first = null, every = null;
        if (form is "timed" or "town")
        {
            var days = Row();
            days.AddChild(new Label { Text = Texts.Key("editor.events.first-day") });
            first = days.AddSpin(null, 1, 1, 9999);
            days.AddChild(new Label { Text = Texts.Key("editor.events.then-every") });
            every = days.AddSpin(null, 0, 0, 999);
        }

        List<CheckBox> players = [];
        CheckBox? people = null, computers = null, once = null;
        if (form != "quest")
        {
            var who = new HFlowContainer();
            _box.AddChild(who);
            who.AddChild(new Label { Text = Texts.Key("editor.events.for-players") });
            players = [.. scenario.Players.Select(p => new CheckBox { Text = p.Name })];
            players.ForEach(p => who.AddChild(p));
            people = new CheckBox { Text = Texts.Key("editor.events.people"), ButtonPressed = true };
            computers = new CheckBox { Text = Texts.Key("editor.events.computers"), ButtonPressed = form == "town" };
            who.AddChild(people);
            who.AddChild(computers);
            if (form == "cell")
            {
                once = new CheckBox { Text = Texts.Key("editor.events.only-once"), ButtonPressed = true };
                who.AddChild(once);
            }
        }

        var towns = new List<(CheckBox Box, int Id)>();
        LineEdit? buildings = null;
        Inspector.PicturePicker? line = null;
        SpinBox? growth = null;
        var lines = scenario.Creatures.All.Where(c => !scenario.Creatures.IsUpgrade(c.Id)).OrderBy(c => c.Town?.Value).ThenBy(c => c.Tier).ToList();
        if (form == "town")
        {
            var flow = new HFlowContainer();
            _box.AddChild(flow);
            flow.AddChild(new Label { Text = Texts.Key("editor.events.towns") });
            foreach (var town in scenario.ObjectsOf<Town>().OrderBy(t => t.Id.Value))
            {
                var box = new CheckBox { Text = town.Name };
                flow.AddChild(box);
                towns.Add((box, town.Id.Value));
            }

            var build = Row();
            build.AddChild(new Label { Text = Texts.Key("editor.events.build") });
            buildings = new LineEdit { PlaceholderText = Texts.Key("editor.events.build-example"), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            build.AddChild(buildings);
            var hire = Row();
            hire.AddChild(new Label { Text = Texts.Key("editor.events.more-hire") });
            line = Inspector.PicturePicker.Add(hire, null, Inspector.PickerItems.Creatures(scenario, c => !scenario.Creatures.IsUpgrade(c.Id)), lines.FirstOrDefault()?.Id.Value ?? "");
            growth = hire.AddSpin(null, 0, -999, 999);
        }

        OptionButton? questKind = null;
        SpinBox? amount = null;
        LineEdit? questId = null;
        var questKinds = (string[])[Texts.Line("editor.events.quest-level"), Texts.Line("editor.events.quest-gold"),
            Texts.Line("editor.events.quest-creatures"), Texts.Line("editor.events.quest-artifact"), Texts.Line("editor.events.quest-monster"),
            Texts.Line("editor.events.quest-hero"), Texts.Line("editor.events.quest-be-hero"), Texts.Line("editor.events.quest-be-player")];
        if (form == "quest")
        {
            var ask = Row();
            ask.AddChild(new Label { Text = Texts.Key("editor.events.asks") });
            questKind = ask.AddOptions(questKinds);
            amount = ask.AddSpin(null, 5, 0, 999_999);
            questId = new LineEdit { PlaceholderText = Texts.Key("editor.events.id-name"), CustomMinimumSize = UiSizes.Width(UiSizes.FormPickerWidth) };
            ask.AddChild(questId);
        }

        _box.AddChild(new Label { Text = form == "quest" ? Texts.Key("editor.events.rewards-quest") : Texts.Key("editor.events.rewards") });
        var rewards = new GridContainer { Columns = 6 };
        _box.AddChild(rewards);
        var resources = Enum.GetValues<ResourceType>().Select(r => (r, rewards.AddSpin(r.Name(), 0, -99_999, 99_999))).ToList();
        var experience = rewards.AddSpin(Texts.Line("stat.experience"), 0, 0, 999_999);
        var attack = rewards.AddSpin(Texts.Line("stat.attack"), 0, 0, 99);
        var defense = rewards.AddSpin(Texts.Line("stat.defense"), 0, 0, 99);
        var power = rewards.AddSpin(Texts.Line("stat.spell-power"), 0, 0, 99);
        var knowledge = rewards.AddSpin(Texts.Line("stat.knowledge"), 0, 0, 99);
        var morale = rewards.AddSpin(Texts.Line("stat.morale"), 0, -3, 3);
        var luck = rewards.AddSpin(Texts.Line("stat.luck"), 0, -3, 3);
        var creatureRow = Row();
        creatureRow.AddChild(new Label { Text = Texts.Key("editor.events.creatures") });
        var creatureItems = Inspector.PickerItems.Creatures(scenario);
        var creature = Inspector.PicturePicker.Add(creatureRow, null, creatureItems, creatureItems.FirstOrDefault()?.Key ?? "");
        var count = creatureRow.AddSpin(null, 0, -9999, 9999);
        creatureRow.AddChild(new Label { Text = Texts.Key("editor.events.artifact") });
        var artifact = Inspector.PicturePicker.Add(creatureRow, null, [Inspector.PickerItem.None(Texts.Line("editor.events.no-artifact")),
            .. Inspector.PickerItems.Artifacts(scenario)], "");

        var buttons = Row();
        var problem = new Label { Modulate = ErrorColour };
        Button(buttons, Texts.Line("editor.events.create"), () =>
        {
            var reward = new SimpleRewards
            {
                Resources = resources.Where(r => r.Item2.Value != 0).ToDictionary(r => r.r, r => (int)r.Item2.Value),
                Experience = (int)experience.Value,
                Attack = (int)attack.Value,
                Defense = (int)defense.Value,
                SpellPower = (int)power.Value,
                Knowledge = (int)knowledge.Value,
                Morale = (int)morale.Value,
                Luck = (int)luck.Value,
                Creatures = count.Value == 0 || creature.Value().Length == 0 ? [] : [new CreatureStack(creature.Value(), (int)count.Value)],
                Artifacts = artifact.Value().Length == 0 ? [] : [new ArtifactId(artifact.Value())],
            };
            var who = new EventTriggers([.. players.Select((p, i) => (p, i)).Where(p => p.p.ButtonPressed).Select(p => p.i)],
                people?.ButtonPressed ?? true, computers?.ButtonPressed ?? false);
            var eventName = name.Text.Trim();
            MapEventDefinition definition;
            try
            {
                definition = form switch
                {
                    "timed" => SimpleEventForms.Timed(eventName, message.Text, (int)first!.Value, (int)every!.Value, who, reward),
                    "cell" => SimpleEventForms.Cell(eventName, message.Text, who, once!.ButtonPressed, reward),
                    "town" => SimpleEventForms.Town(eventName, [.. towns.Where(t => t.Box.ButtonPressed).Select(t => t.Id)], message.Text, (int)first!.Value,
                        (int)every!.Value, who, reward,
                        [.. buildings!.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)],
                        growth!.Value == 0 || line!.Value().Length == 0 ? new Dictionary<string, int>() : new Dictionary<string, int> { [line.Value()] = (int)growth.Value }),
                    _ => new MapEventDefinition(eventName, MapEventKind.Quest, [])
                    {
                        Stages = [Quest(_editor.Scenario, questKind!.Selected, (int)amount!.Value, questId!.Text.Trim(), message.Text, reward)],
                    },
                };
            }
            catch (FormatException e)
            {
                problem.Text = e.Message;
                return;
            }

            if (_editor.MapEvents.Add(definition) is not EditResult.Ok)
            {
                problem.Text = Texts.Key("editor.events.name-taken");
                return;
            }

            _form = null;
            PlacingCells = form == "cell" ? eventName : null;
            Select(eventName);
        });
        Button(buttons, Texts.Key("common.cancel"), () =>
        {
            _form = null;
            Later();
        });
        buttons.AddChild(problem);
    }

    /// <summary>The quest form's stage (<see cref="QuestForms"/>): what it asks, the proposal and the rewards.</summary>
    private static QuestStage Quest(GameState scenario, int kind, int amount, string id, string proposal, SimpleRewards rewards)
    {
        proposal = string.IsNullOrWhiteSpace(proposal) ? Texts.Line("editor.events.quest-proposal-default") : proposal;
        var given = rewards.Actions().ToArray();
        // A monster or a hero may be given by its name (ADR-257); the quest keeps the id.
        int Monster() => ObjectNames.Find(scenario, id) is MonsterGuard monster ? monster.Id.Value
            : throw new FormatException($"No one monster on the map has the name or id '{id}'.");
        int Hero() => ObjectNames.FindHero(scenario, id) is { } hero ? hero.Id.Value
            : throw new FormatException($"No one hero on the map has the name or id '{id}'.");
        string Id() => id.Length > 0 ? id : throw new FormatException("Give the id.");
        return kind switch
        {
            0 => QuestForms.Level(Math.Max(1, amount), proposal, given),
            1 => QuestForms.Resources(new ResourceSet(Gold: amount), proposal, given),
            2 => QuestForms.Creatures([new CreatureStack(Id(), Math.Max(1, amount))], proposal, given),
            3 => QuestForms.Artifacts([Id()], proposal, given),
            4 => QuestForms.DefeatMonster(Monster(), proposal, given),
            5 => QuestForms.DefeatHero(Hero(), proposal, given),
            6 => QuestForms.BeHero(Id(), proposal, given),
            _ => QuestForms.BePlayer(Math.Max(1, amount) - 1, proposal, given),
        };
    }
}
