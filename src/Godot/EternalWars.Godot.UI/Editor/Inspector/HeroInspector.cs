using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Editor.Inspector;

/// <summary>
/// A hero on the map (ADR-223: the hero's form; the objects' are <see cref="InspectorSections"/>). Identity: type or placeholder, stats,
/// Tactics, morale and luck. Contents: war machines, seven army slots, the spell book and spells (ADR-120), worn and carried artifacts
/// (ADR-061).
/// </summary>
internal static class HeroInspector
{
    /// <summary>
    /// The author's own hero (ADR-257): its name, the roster hero whose portrait it shows, its biography and its starting skills. A field applies on
    /// Enter or when it is left. Tactics is with the stats.
    /// </summary>
    private static void Custom(InspectorForm form, VBoxContainer panel, Hero hero)
    {
        var heroes = form.Editor.Heroes;
        var row = new HBoxContainer();
        panel.AddChild(row);
        row.AddChild(new Label { Text = Texts.Key("editor.hero.name") });
        var name = new LineEdit { Text = hero.Name, MaxLength = Hero.NameLength, CustomMinimumSize = UiSizes.Width(UiSizes.InspectorNameWidth) };
        // A field applies only a change typed over the value shown, while the hero still has it: one freed after an undo must not apply again.
        var shownName = hero.Name;
        void ApplyName()
        {
            if (name.Text.Trim() != shownName && hero.Name == shownName)
            {
                shownName = name.Text.Trim();
                form.Edit(() => heroes.SetName(hero.Id, name.Text));
            }
        }

        name.TextSubmitted += _ => ApplyName();
        name.FocusExited += ApplyName;
        row.AddChild(name);
        var portrait = PicturePicker.Add(row, Texts.Line("editor.hero.portrait"),
            [PickerItem.None(Texts.Line("editor.hero.own-portrait")), .. form.HeroItems()], hero.Portrait?.Value ?? "");
        portrait.Picked += picked => form.Edit(() => heroes.SetPortrait(hero.Id, picked.Length > 0 ? new HeroTypeId(picked) : (HeroTypeId?)null));

        var biography = new TextEdit
        {
            Text = hero.Biography ?? "",
            PlaceholderText = Texts.Key("editor.hero.biography"),
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = UiSizes.Size(UiSizes.InspectorNoteWidth, 72),
        };
        var shownBiography = hero.Biography ?? "";
        biography.FocusExited += () =>
        {
            if (biography.Text.Trim() != shownBiography && (hero.Biography ?? "") == shownBiography)
            {
                shownBiography = biography.Text.Trim();
                form.Edit(() => heroes.SetBiography(hero.Id, biography.Text));
            }
        };
        panel.AddChild(biography);

        var skills = new HFlowContainer();
        panel.AddChild(skills);
        skills.AddChild(new Label { Text = Texts.Key("editor.hero.skills") });
        foreach (var (skill, level) in hero.Skills.Levels.Where(s => s.Key != BuiltInSkills.Tactics).OrderBy(s => Texts.Shown(BuiltInSkills.Get(s.Key).Name), Texts.Order))
        {
            var definition = BuiltInSkills.Get(skill);
            var choice = skills.AddChoice(definition.Name, Enum.GetValues<SkillLevel>().Where(l => l <= definition.MaxLevel).Select(l => (l == SkillLevel.None ? Texts.Line("editor.hero.remove-skill") : l.Name(), l)), level);
            choice.Button.ItemSelected += _ => form.Edit(() => heroes.SetSkill(hero.Id, skill, choice.Value()));
        }

        var add = PicturePicker.Add(skills, null, [PickerItem.None(Texts.Line("editor.hero.add-skill")),
            .. InspectorForm.SkillItems().Where(i => i.Key != BuiltInSkills.Tactics && !hero.Skills.Levels.ContainsKey(i.Key))], "");
        add.Picked += picked =>
        {
            if (picked.Length > 0)
            {
                form.Edit(() => heroes.SetSkill(hero.Id, picked, SkillLevel.Basic));
            }
        };
    }

    public static void Show(InspectorForm form, Hero hero)
    {
        var panel = form.In(InspectorPart.Identity);
        var scenario = form.Scenario;
        var heroes = form.Editor.Heroes;
        panel.AddChild(new Label { Text = Texts.Line("editor.hero.where", ("hero", hero.Name), ("player", scenario.GetPlayer(hero.Owner).Name),
            ("position", hero.Position)) });
        Custom(form, panel, hero);
        var identity = new HBoxContainer();
        panel.AddChild(identity);
        var type = PicturePicker.Add(identity, Texts.Line("editor.hero.hero"), [PickerItem.None(Texts.Line("editor.hero.custom")), .. form.HeroItems()], hero.Definition?.Value ?? "");
        type.Picked += picked => form.Edit(() => heroes.SetType(hero.Id, picked.Length > 0 ? new HeroTypeId(picked) : (HeroTypeId?)null));
        var placeholder = new CheckBox
        {
            Text = Texts.Key("editor.hero.placeholder"),
            ButtonPressed = hero.IsPlaceholder,
            TooltipText = Texts.Key("editor.hero.placeholder-tip"),
        };
        placeholder.Toggled += on => form.Edit(() => heroes.SetPlaceholder(hero.Id, on));
        identity.AddChild(placeholder);
        if (hero.IsPlaceholder)
        {
            panel.AddChild(new Label { Text = Texts.Key("editor.hero.placeholder-note") });
        }

        if (hero.Definition is not null)
        {
            var creature = hero.PreferredCreature is { } line && scenario.Creatures.TryGet(line, out var known) ? known.Name : hero.PreferredCreature?.Value;
            panel.AddChild(new Label
            {
                Text = Texts.Line("editor.hero.definition", ("class", hero.Class.DisplayName()), ("creature", creature),
                    ("specialty", hero.Specialty?.Describe(scenario.Spells)), ("skills", InfoSheets.SkillsText(hero.Skills.Levels) ?? Texts.Line("inspector.none"))),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = UiSizes.Width(UiSizes.InspectorNoteWidth),
            });
        }

        var stats = new HBoxContainer();
        panel.AddChild(stats);
        var attack = stats.AddSpin(Texts.Line("stat.attack"), hero.Attack, 0, 99);
        var defense = stats.AddSpin(Texts.Line("stat.defense"), hero.Defense, 0, 99);
        var spellPower = stats.AddSpin(Texts.Line("stat.spell-power"), hero.SpellPower, 0, 99);
        var knowledge = stats.AddSpin(Texts.Line("stat.knowledge"), hero.Knowledge, 0, 99);
        var tactics = stats.AddChoice(Texts.Line("editor.hero.tactics"),
            Enum.GetValues<SkillLevel>().Where(s => s <= SkillLevel.Expert).Select(s => (s.Name(), s)), hero.Tactics);
        void ApplyStats() => form.Edit(() => heroes.SetStats(
            hero.Id, (int)attack.Value, (int)defense.Value, tactics.Value(), (int)spellPower.Value, (int)knowledge.Value));
        InspectorForm.OnNumber(attack, false, _ => ApplyStats());
        InspectorForm.OnNumber(defense, false, _ => ApplyStats());
        InspectorForm.OnNumber(spellPower, false, _ => ApplyStats());
        InspectorForm.OnNumber(knowledge, false, _ => ApplyStats());
        tactics.Button.ItemSelected += _ => ApplyStats();

        var spirit = new HBoxContainer();
        panel.AddChild(spirit);
        var morale = spirit.AddSpin(Texts.Line("stat.morale"), hero.Morale, -5, 5);
        var luck = spirit.AddSpin(Texts.Line("stat.luck"), hero.Luck, -5, 5);
        void ApplySpirit() => form.Edit(() => heroes.SetMoraleAndLuck(hero.Id, (int)morale.Value, (int)luck.Value));
        InspectorForm.OnNumber(morale, false, _ => ApplySpirit());
        InspectorForm.OnNumber(luck, false, _ => ApplySpirit());

        panel = form.In(InspectorPart.Contents);
        var machines = new HBoxContainer();
        panel.AddChild(machines);
        machines.AddChild(new Label { Text = Texts.Key("editor.hero.war-machines") });
        var boxes = Enum.GetValues<WarMachineSlot>().Select(slot =>
        {
            var box = new CheckBox { Text = slot.Name(), ButtonPressed = hero.WarMachines.Contains(slot) };
            machines.AddChild(box);
            return (Slot: slot, Box: box);
        }).ToList();
        foreach (var (_, box) in boxes)
        {
            box.Toggled += _ => form.Edit(() => heroes.SetWarMachines(hero.Id, boxes.Where(b => b.Box.ButtonPressed).Select(b => b.Slot).ToHashSet()));
        }

        panel.AddHeading(Texts.Line("editor.hero.army"));
        var creatures = form.ArmyItems();
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            var row = new HBoxContainer();
            panel.AddChild(row);
            var stack = hero.Army[slot];
            var creature = PicturePicker.Add(row, $"{slot + 1}", creatures, stack?.Creature.Value ?? "");
            var count = row.AddSpin("×", stack?.Count ?? 1, 1, 9999);
            var index = slot;
            void ApplySlot() => form.Edit(() => heroes.SetArmySlot(
                hero.Id, index, creature.Value() is { Length: > 0 } id ? new CreatureStack(id, (int)count.Value) : null));
            creature.Picked += _ => ApplySlot();
            InspectorForm.OnNumber(count, false, _ => ApplySlot());
        }

        ShowSpells(form, hero);
        ShowArtifacts(form, hero);
    }

    /// <summary>The hero's spell book and the spells in it (ADR-120): a book box, one row per spell and an empty row to add another.</summary>
    private static void ShowSpells(InspectorForm form, Hero hero)
    {
        var book = new CheckBox { Text = Texts.Key("editor.hero.spell-book"), ButtonPressed = hero.HasSpellBook };
        form.Box.AddChild(book);
        List<PickerItem> items = [PickerItem.None(Texts.Line("editor.inspector.none")), .. InspectorForm.SpellItems(form.Scenario.Spells.All)];
        var rows = new HFlowContainer();
        form.Box.AddChild(rows);
        var choices = hero.Spells.Keys.Select(k => k.Value).Append("").Select(id => PicturePicker.Add(rows, null, items, id)).ToList();
        rows.Visible = hero.HasSpellBook;
        void Apply() => form.Edit(() => form.Editor.Heroes.SetSpells(
            hero.Id, book.ButtonPressed, book.ButtonPressed ? [.. choices.Select(c => c.Value()).Where(s => s.Length > 0).Distinct()] : []));
        book.Toggled += _ => Apply();
        foreach (var choice in choices)
        {
            choice.Picked += _ => Apply();
        }
    }

    /// <summary>
    /// What the hero wears and carries (ADR-061): one row per worn artifact (it goes to the slot its definition names) and per backpack item, and one
    /// empty row each to add another; "none" removes an entry. A set that does not fit the slots is refused (the warning names it).
    /// </summary>
    private static void ShowArtifacts(InspectorForm form, Hero hero)
    {
        var scenario = form.Scenario;
        List<PickerItem> items = [PickerItem.None(Texts.Line("editor.inspector.none")), .. form.ArtifactItems(bySlot: true)];

        // Written scrolls the hero has (ADR-136) are not catalog rows; list them so an edit keeps them. A blank scroll gets its spell at game start.
        foreach (var id in hero.Artifacts.AllWorn.Select(w => w.Id).Concat(hero.Artifacts.Backpack).Select(a => a.Value).Where(id => items.All(i => i.Key != id)).Distinct())
        {
            items.Add(scenario.Artifacts.TryGet(id, out var written) ? PickerItem.Of(id, written.Name, written.Slot.Name()) : PickerItem.Of(id, id, ""));
        }

        var changed = new List<PicturePicker>();
        List<PicturePicker> Rows(string title, IEnumerable<string> ids)
        {
            form.Box.AddChild(new Label { Text = title });
            var rows = new HFlowContainer();
            form.Box.AddChild(rows);
            return ids.Append("").Select(id =>
            {
                var choice = PicturePicker.Add(rows, null, items, id);
                changed.Add(choice);
                return choice;
            }).ToList();
        }

        var worn = Rows(Texts.Line("editor.hero.worn"), hero.Artifacts.AllWorn.Select(w => w.Id.Value));
        var backpack = Rows(Texts.Line("editor.hero.backpack"), hero.Artifacts.Backpack.Select(a => a.Value));
        void Apply() => form.Edit(() => form.Editor.Heroes.SetArtifacts(
            hero.Id,
            [.. worn.Select(w => w.Value()).Where(a => a.Length > 0)],
            [.. backpack.Select(b => b.Value()).Where(a => a.Length > 0)]));
        foreach (var choice in changed)
        {
            choice.Picked += _ => Apply();
        }
    }
}
