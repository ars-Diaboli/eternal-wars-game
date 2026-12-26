using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The map's bans (ADR-126): heroes, artifacts, spells and skills that no pool or roll of the game offers. One list per kind with a filter; ticking
/// a box bans it. Every change goes through <see cref="MapEditorSession.SetScenarioRules"/>, so it is undoable; the validator points out what the
/// author placed by hand that a ban names.
/// </summary>
public partial class BansPanel : VBoxContainer
{
    private readonly OptionButton _kind = new();
    private readonly LineEdit _filter = new() { PlaceholderText = Texts.Key("editor.bans.filter"), ClearButtonEnabled = true };
    private readonly CheckBox _bannedOnly = new() { Text = Texts.Key("editor.bans.banned-only") };
    private readonly VBoxContainer _list = new();
    private readonly Label _summary = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Dictionary<string, CheckBox> _boxes = new(StringComparer.Ordinal);
    private MapEditorSession _editor = null!;

    private MapBanKind Kind => (MapBanKind)_kind.GetSelectedId();

    public void Bind(MapEditorSession editor)
    {
        _editor = editor;
        AddChild(new Label
        {
            Text = Texts.Key("editor.bans.tip"),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        var row = new HBoxContainer();
        foreach (var kind in Enum.GetValues<MapBanKind>())
        {
            _kind.AddItem(kind switch
            {
                MapBanKind.Hero => Texts.Key("editor.bans.heroes"),
                MapBanKind.Artifact => Texts.Key("editor.bans.artifacts"),
                MapBanKind.Spell => Texts.Key("editor.bans.spells"),
                _ => Texts.Key("editor.bans.skills"),
            }, (int)kind);
        }

        _kind.ItemSelected += _ => Rebuild();
        row.AddChild(_kind);
        _filter.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _filter.TextChanged += _ => Rebuild();
        row.AddChild(_filter);
        _bannedOnly.Toggled += _ => Rebuild();
        row.AddChild(_bannedOnly);
        AddChild(row);
        var clear = new Button { Text = Texts.Key("editor.bans.allow-all") };
        clear.Pressed += () => Change(bans => bans.Of(Kind).Aggregate(bans, (b, id) => b.With(Kind, id, banned: false)));
        AddChild(clear);
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = UiSizes.Height(360) }.KeepBarRoom(horizontal: true);
        _list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(_list);
        AddChild(scroll);
        AddChild(_summary);
        Rebuild();
        new RefreshScheduler(this, Sync).OnlyWhileShown().On<ScenarioRulesChanged>(editor.Events).On<UndoHistoryChanged>(editor.Events);
    }

    /// <summary>Every id of the selected kind with its label.</summary>
    private IEnumerable<(string Id, string Label)> Entries()
    {
        var scenario = _editor.Scenario;
        return Kind switch
        {
            MapBanKind.Hero => scenario.HeroRoster.All.Select(h => (h.Id.Value, $"{Texts.Shown(h.Name)} ({Texts.Shown(BuiltInMapObjects.TownName(h.Town))}, {h.Class.DisplayName()})")),
            MapBanKind.Artifact => scenario.Artifacts.All.Select(a => (a.Id.Value, $"{Texts.Shown(a.Name)} ({a.Slot.Name()}, {a.Tier.Name()})")),
            MapBanKind.Spell => scenario.Spells.All.Select(s => (s.Id.Value,
                Texts.Line("editor.bans.spell", ("spell", s.Name), ("level", s.Level), ("school", s.School)))),
            _ => BuiltInSkills.All.Select(s => (s.Id.Value, $"{Texts.Shown(s.Name)} ({Texts.Shown(BuiltInSkills.GetGroup(s.Group).Name)})")),
        };
    }

    /// <summary>The list for the kind, filter and "banned only" box, sorted by label.</summary>
    private void Rebuild()
    {
        _list.ClearChildren();

        _boxes.Clear();
        var bans = _editor.Scenario.Rules.Bans;
        var kind = Kind;
        var filter = _filter.Text.Trim();
        foreach (var (id, label) in Entries().OrderBy(e => e.Label, Texts.Order))
        {
            var banned = bans.Of(kind).Contains(id, StringComparer.Ordinal);
            if ((_bannedOnly.ButtonPressed && !banned) || (filter.Length > 0 && !label.Contains(filter, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var box = new CheckBox { Text = label, ButtonPressed = banned };
            box.Toggled += on => Change(b => b.With(kind, id, on));
            _list.AddChild(box);
            _boxes[id] = box;
        }

        ShowSummary();
    }

    /// <summary>After a change or an undo: the boxes follow the bans (the list itself only changes when it shows banned ones only).</summary>
    private void Sync()
    {
        if (_bannedOnly.ButtonPressed)
        {
            Rebuild();
            return;
        }

        var ids = _editor.Scenario.Rules.Bans.Of(Kind);
        foreach (var (id, box) in _boxes)
        {
            box.SetPressedNoSignal(ids.Contains(id, StringComparer.Ordinal));
        }

        ShowSummary();
    }

    private void ShowSummary()
    {
        var bans = _editor.Scenario.Rules.Bans;
        _summary.Text = bans.IsEmpty
            ? Texts.Line("editor.bans.none")
            : Texts.Line("editor.bans.summary", ("heroes", Texts.Plural("editor.bans.count-heroes", bans.Heroes.Count)),
                ("artifacts", Texts.Plural("editor.bans.count-artifacts", bans.Artifacts.Count)),
                ("spells", Texts.Plural("editor.bans.count-spells", bans.Spells.Count)), ("skills", Texts.Plural("editor.bans.count-skills", bans.Skills.Count)));
    }

    private void Change(Func<MapBans, MapBans> change)
    {
        var rules = _editor.Scenario.Rules;
        _editor.Map.SetRules(rules with { Bans = change(rules.Bans) });
    }
}
