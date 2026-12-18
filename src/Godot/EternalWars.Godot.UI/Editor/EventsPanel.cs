using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor;

/// <summary>
/// The editor's "Events" tab (ADR-115, EVT-6): the map's events in run order (new, from a simple form, up, down, delete), the chosen event's name,
/// whether it starts enabled, its towns or cells, and its tree. A node of the tree is edited as the text the map file writes
/// (<see cref="IMapEventNodeText"/>); actions come from a menu of templates (<see cref="MapEventTemplates"/>). Below: the map variables and the
/// validator's findings for the event, from the Problems panel's last check (<see cref="Follow"/>, ADR-540: the tab does not validate the map
/// itself, and is built again when a check brings new findings or starts: while one runs, the tab says so and marks the findings shown as the
/// last check's). Every change is an undoable <see cref="MapEditorSession"/> edit. The panel is rebuilt once for a burst of
/// edits, and not while its tab is hidden (ADR-232); what is typed in it and not applied yet outlives a rebuild (<see cref="TypedFields"/>).
/// </summary>
public partial class EventsPanel : ScrollContainer
{
    // The problem list's colours, which follow the high contrast (ADR-470).
    private static Color ErrorColour => UiTheme.IssueError;

    private static Color WarningColour => UiTheme.IssueWarning;

    /// <summary>A list's header in the event tree (a stage, a branch).</summary>
    private static readonly Color ListColour = new(0.7f, 0.85f, 1f);

    private readonly VBoxContainer _box = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Dictionary<ulong, Node> _nodes = [];
    private MapEditorSession _editor = null!;
    private IMapEventNodeText _nodeText = null!;
    private RefreshScheduler _refresh = null!;
    private IReadOnlyList<MapIssue> _issues = [];

    /// <summary>Whose checks the findings come from; null until <see cref="Follow"/>.</summary>
    private ProblemsPanel? _problems;

    /// <summary>The Problems panel's list the tab was last built with.</summary>
    private IReadOnlyList<MapIssue>? _issuesShown;

    /// <summary>Whether a check was running when the tab was last built: its findings are then the last check's.</summary>
    private bool _checkingShown;
    private string? _selected;
    private Node? _node;
    private string? _form;
    private TextEdit? _text;
    private Label? _textError;

    /// <summary>The node's text as the map writes it, which <see cref="_text"/> showed before any typing.</summary>
    private string _textShown = "";

    /// <summary>Typing not applied yet, which a rebuild after an edit made elsewhere must not cost: a name, a node's text, a form.</summary>
    private readonly TypedFields _typed = new();

    /// <summary>A node of the tree: list <see cref="List"/> of the action at <see cref="Parent"/> (empty: the event), and an action in it, or the list itself.</summary>
    private sealed record Node(IReadOnlyList<EventStep> Parent, int List, int? Index)
    {
        public IReadOnlyList<EventStep>? Path => Index is { } index ? [.. Parent, new EventStep(List, index)] : null;
    }

    /// <summary>The hero event whose cells a click on the map places or removes, or null when clicks use the tools.</summary>
    public string? PlacingCells { get; private set; }

    /// <summary>The selected event changed (the map highlights its cells).</summary>
    public event Action<string?>? SelectionChanged;

    /// <summary>"Show" on a cell or object: the camera goes there.</summary>
    public event Action<MapPosition>? ShowRequested;

    public void Bind(MapEditorSession editor, IMapEventNodeText nodeText)
    {
        (_editor, _nodeText) = (editor, nodeText);
        this.KeepBarRoom();
        AddChild(_box);
        _refresh = new RefreshScheduler(this, Refresh).OnlyWhileShown().On<UndoHistoryChanged>(editor.Events);
        Later(); // built when its tab first shows (ADR-533)
    }

    /// <summary>
    /// The findings come from <paramref name="problems"/>' checks: the tab is built again (once shown) when one starts or brings new ones.
    /// </summary>
    public void Follow(ProblemsPanel problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        _problems = problems;
        problems.Changed += () => // both panels go with the map's UI; a check that lands after this one is freed changes nothing
        {
            if (IsInstanceValid(this) && (!ReferenceEquals(problems.Issues, _issuesShown) || problems.IsChecking != _checkingShown))
            {
                Later();
            }
        };
        Later();
    }

    /// <summary>Opens an event (the inspector's and the validator's links).</summary>
    public void Select(string name)
    {
        (_selected, _node, _form) = (name, null, null);
        SelectionChanged?.Invoke(name);
        Later();
    }

    /// <summary>A click on the map in cell mode: places a cell of the event there, or removes the cell of that event that is there.</summary>
    public EditResult ClickCell(MapPosition tile)
    {
        if (PlacingCells is not { } name)
        {
            return EditResult.InvalidTarget;
        }

        var existing = _editor.Scenario.MapEvents.Set.Cells.FirstOrDefault(c => c.Position == tile);
        return _editor.MapEvents.SetCell(tile, existing?.Event == name ? null : name);
    }

    private void Later() => _refresh.Request();

    private void Refresh()
    {
        _box.ClearChildren(detach: true);
        _typed.BeginRebuild();

        _nodes.Clear();
        (_text, _textError) = (null, null);
        var set = _editor.Scenario.MapEvents.Set;
        _issuesShown = _problems?.Issues;
        _checkingShown = _problems?.IsChecking ?? false;
        _issues = [.. (_issuesShown ?? []).Where(i => i.Event is not null)];
        if (_selected is not null && set.Find(_selected) is null)
        {
            (_selected, _node) = (null, null);
            SelectionChanged?.Invoke(null);
        }

        if (PlacingCells is not null && set.Find(PlacingCells) is not { Kind: MapEventKind.Hero })
        {
            PlacingCells = null;
        }

        ShowList(set);
        if (_form is not null)
        {
            var first = _box.GetChildCount();
            ShowForm(_form);
            _typed.KeepAll($"form:{_form}:", _box.GetChildren().Skip(first));
        }
        else if (_selected is not null && set.Find(_selected) is { } definition)
        {
            ShowEvent(definition);
        }

        ShowVariables(set);
        _typed.EndRebuild();
    }

    // The list of events ------------------------------------------------------------------------------------------------

    private void ShowList(MapEventSet set)
    {
        Heading("Events (they run in this order)");
        var list = new ItemList { CustomMinimumSize = UiSizes.Height(120), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _box.AddChild(list);
        foreach (var definition in set.Events)
        {
            var mine = _issues.Where(i => i.Event == definition.Name).ToList();
            var index = list.AddItem(MapEventText.Describe(definition) + (mine.Count == 0 ? "" : $"  ⚠ {mine.Count}"));
            if (mine.Count > 0)
            {
                list.SetItemCustomFgColor(index, mine.Any(i => i.Severity == IssueSeverity.Error) ? ErrorColour : WarningColour);
            }

            if (definition.Name == _selected)
            {
                list.Select(index);
            }
        }

        if (set.Events.Count == 0)
        {
            list.AddItem("No events yet: add one with New.");
        }

        list.ItemSelected += index =>
        {
            if (index < set.Events.Count)
            {
                Select(set.Events[(int)index].Name);
            }
        };

        var row = Row();
        var add = Menu(row, "New ▾",
        [
            "Hero event (cells, boxes)", "Player event (turn start)", "Town event (turn start)", "Quest (quest objects)",
            "Captured event (a town falls)", "Battle event (a battle won)", null,
            "Timed event (form)…", "Event cell (form)…", "Town event (form)…", "Quest (form)…",
        ]);
        add.IdPressed += id =>
        {
            if (id < 6)
            {
                var kind = (MapEventKind[])[MapEventKind.Hero, MapEventKind.Player, MapEventKind.Town, MapEventKind.Quest, MapEventKind.Captured, MapEventKind.Battle];
                var name = _editor.MapEvents.UnusedName(kind[id].ToString().ToLowerInvariant());
                if (_editor.MapEvents.Add(MapEventTemplates.Blank(name, kind[id])) == EditResult.Ok)
                {
                    Select(name);
                }
            }
            else
            {
                _form = (string[])["timed", "cell", "town", "quest"] is var forms ? forms[id - 7] : null;
                Later();
            }
        };
        if (_selected is { } selected)
        {
            Button(row, "Up", () => _editor.MapEvents.Move(selected, -1));
            Button(row, "Down", () => _editor.MapEvents.Move(selected, 1));
            Button(row, "Delete", () => _editor.MapEvents.Remove(selected));
        }

        // Beside the buttons, so the list does not move when a check starts or lands.
        if (_checkingShown)
        {
            row.AddChild(new Label
            {
                Text = "Checking the map…",
                TooltipText = "The problems marked here are the last check's, until this one is done.",
                MouseFilter = MouseFilterEnum.Pass,
                Modulate = UiTheme.DimmedText,
            });
        }
    }

    // One event -----------------------------------------------------------------------------------------------------

    private void ShowEvent(MapEventDefinition definition)
    {
        var name = definition.Name;
        Heading($"{definition.Kind} event '{name}'");
        var row = Row();
        row.AddChild(new Label { Text = "Name" });
        var rename = new LineEdit { Text = name, CustomMinimumSize = UiSizes.Width(UiSizes.EventNameWidth) };
        _typed.Keep($"name:{name}", rename);
        rename.TextSubmitted += text =>
        {
            text = text.Trim();
            if (text != name && _editor.MapEvents.Replace(name, definition with { Name = text }) == EditResult.Ok)
            {
                Select(text);
            }
        };
        row.AddChild(rename);
        var enabled = new CheckBox { Text = "Enabled at the start", ButtonPressed = definition.Enabled };
        enabled.Toggled += on => Check(_editor.MapEvents.Replace(name, definition with { Enabled = on }));
        row.AddChild(enabled);

        switch (definition.Kind)
        {
            case MapEventKind.Hero:
                ShowCells(definition);
                break;
            case MapEventKind.Town or MapEventKind.Captured:
                ShowTowns(definition);
                break;
            case MapEventKind.Battle:
                _box.AddChild(new Label { Text = "Runs for the winner of every battle on the map; which battle it was is a condition (an If: defeated by, the hero)." });
                break;
            case MapEventKind.Quest:
                ShowQuestObjects(definition);
                break;
            default:
                _box.AddChild(new Label { Text = "Runs at the start of every player's turn; who it is for is a condition (an If)." });
                break;
        }

        ShowTree(definition);
        ShowNodeEditor(definition);

        foreach (var issue in _issues.Where(i => i.Event == name))
        {
            _box.AddChild(new Label
            {
                Text = $"{(_checkingShown ? "Last check: " : "")}{issue.Severity}: {issue.Message}",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Modulate = issue.Severity == IssueSeverity.Error ? ErrorColour : WarningColour,
            });
        }
    }

    private void ShowCells(MapEventDefinition definition)
    {
        var name = definition.Name;
        var cells = _editor.Scenario.MapEvents.Set.Cells.Where(c => c.Event == name).ToList();
        var boxes = _editor.Scenario.ObjectsOf<PandorasBox>().Where(b => b.Event == name).ToList();
        var row = Row();
        row.AddChild(new Label { Text = $"Cells: {cells.Count}{(boxes.Count == 0 ? "" : $"; run by {boxes.Count} Pandora's box(es)")}" });
        var place = new CheckButton { Text = "Place cells (click the map)", ButtonPressed = PlacingCells == name };
        place.Toggled += on =>
        {
            PlacingCells = on ? name : null;
            Later();
        };
        row.AddChild(place);
        if (cells.Count > 0)
        {
            var next = 0;
            Button(row, "Show a cell", () => ShowRequested?.Invoke(cells[next++ % cells.Count].Position));
        }
    }

    private void ShowTowns(MapEventDefinition definition)
    {
        _box.AddChild(new Label
        {
            Text = definition.Kind == MapEventKind.Captured
                ? "Runs when one of these towns falls to a player, for its new owner and the hero that took it:"
                : "Runs at the start of the owner's turn in these towns (neutral towns: at the start of the day):",
        });
        var flow = new HFlowContainer();
        _box.AddChild(flow);
        var towns = _editor.Scenario.ObjectsOf<Town>().OrderBy(t => t.Id.Value).ToList();
        foreach (var town in towns)
        {
            var id = town.Id.Value;
            var box = new CheckBox { Text = $"{town.Name} {town.VisitPosition}", ButtonPressed = definition.Towns.Contains(id) };
            box.Toggled += on => Check(_editor.MapEvents.Replace(definition.Name, definition with
            {
                Towns = on ? [.. definition.Towns, id] : [.. definition.Towns.Where(t => t != id)],
            }));
            flow.AddChild(box);
        }

        if (towns.Count == 0)
        {
            flow.AddChild(new Label { Text = "(the map has no towns)" });
        }
    }

    private void ShowQuestObjects(MapEventDefinition definition)
    {
        var sites = _editor.Scenario.ObjectsOf<QuestSite>().Where(q => q.Quest == definition.Name).ToList();
        var row = Row();
        row.AddChild(new Label
        {
            Text = sites.Count == 0 ? "No quest object runs it: pick it in a Seer's Hut's, Quest Guard's or Quest Gate's inspector." : $"The quest of the {sites[0].Definition.Name} at {sites[0].VisitPosition}",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        });
        if (sites.Count > 0)
        {
            Button(row, "Show", () => ShowRequested?.Invoke(sites[0].VisitPosition));
        }

        Button(row, "Add stage", () => _editor.MapEvents.Replace(definition.Name, definition with
        {
            Stages = [.. definition.Stages, QuestForms.Level(definition.Stages.Count + 2, $"Come back when you have reached level {definition.Stages.Count + 2}.")],
        }));
    }

    // The tree ------------------------------------------------------------------------------------------------------

    private void ShowTree(MapEventDefinition definition)
    {
        var tree = new Tree { HideRoot = true, CustomMinimumSize = UiSizes.Height(220), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _box.AddChild(tree);
        var root = tree.CreateItem();
        var names = MapEventTreeEdit.ListNames(definition);
        var lists = MapEventTreeEdit.Lists(definition);
        TreeItem? selected = null;
        for (var i = 0; i < lists.Count; i++)
        {
            var header = Item(tree, root, names[i] + (definition.Kind == MapEventKind.Quest ? $": {MapEventText.Describe(definition.Stages[i].Requirement, _editor.Scenario)}" : ""), new Node([], i, null), ref selected);
            header.SetCustomColor(0, ListColour);
            AddActions(tree, header, [], i, lists[i], ref selected);
        }

        if (lists.Count == 0)
        {
            Item(tree, root, "(no stages: add one)", new Node([], -1, null), ref selected);
        }

        selected?.Select(0);
        tree.ItemSelected += () =>
        {
            if (tree.GetSelected() is { } item && _nodes.TryGetValue(item.GetInstanceId(), out var node) && node != _node)
            {
                _node = node;
                FillText(definition);
            }
        };

        var row = Row();
        var actions = MapEventTemplates.Actions(_editor.Scenario, _editor.Scenario.MapEvents.Set.Events.FirstOrDefault(e => e.Name != definition.Name && e.Kind != MapEventKind.Quest)?.Name,
            _editor.Scenario.MapEvents.Set.Variables.Keys.Order(StringComparer.Ordinal).FirstOrDefault());
        var add = Menu(row, "Add action ▾", [.. actions.Select(a => a.Label)]);
        add.IdPressed += id => AddAction(definition, actions[(int)id].Action);
        Button(row, "Up", () => MoveNode(definition, -1));
        Button(row, "Down", () => MoveNode(definition, 1));
        Button(row, "Delete", () => DeleteNode(definition));
    }

    private void AddActions(Tree tree, TreeItem parent, IReadOnlyList<EventStep> at, int list, IReadOnlyList<EventAction> actions, ref TreeItem? selected)
    {
        for (var i = 0; i < actions.Count; i++)
        {
            var action = actions[i];
            var item = Item(tree, parent, MapEventText.Describe(action, _editor.Scenario), new Node(at, list, i), ref selected);
            var inner = MapEventTreeEdit.Lists(action);
            var names = MapEventTreeEdit.ListNames(action);
            IReadOnlyList<EventStep> path = [.. at, new EventStep(list, i)];
            for (var l = 0; l < inner.Count; l++)
            {
                var header = Item(tree, item, names[l], new Node(path, l, null), ref selected);
                header.SetCustomColor(0, ListColour);
                AddActions(tree, header, path, l, inner[l], ref selected);
            }
        }
    }

    private TreeItem Item(Tree tree, TreeItem parent, string text, Node node, ref TreeItem? selected)
    {
        var item = tree.CreateItem(parent);
        item.SetText(0, text);
        _nodes[item.GetInstanceId()] = node;
        if (node == _node)
        {
            selected = item;
        }

        return item;
    }

    private void AddAction(MapEventDefinition definition, EventAction action)
    {
        var lists = MapEventTreeEdit.Lists(definition);
        if (lists.Count == 0)
        {
            return;
        }

        // Into the chosen list (at its end), after the chosen action, else at the end of the event's first list.
        var (parent, list, index) = _node switch
        {
            { Index: { } i } node => (node.Parent, node.List, i + 1),
            { List: >= 0 } node => (node.Parent, node.List, Count(definition, node.Parent, node.List)),
            _ => ([], 0, lists[0].Count),
        };
        if (_editor.MapEvents.Replace(definition.Name, MapEventTreeEdit.Insert(definition, parent, list, index, action)) == EditResult.Ok)
        {
            _node = new Node(parent, list, index);
        }
    }

    private static int Count(MapEventDefinition definition, IReadOnlyList<EventStep> parent, int list) =>
        (parent.Count == 0 ? MapEventTreeEdit.Lists(definition) : MapEventTreeEdit.Lists(MapEventTreeEdit.Get(definition, parent)!))[list].Count;

    private void MoveNode(MapEventDefinition definition, int offset)
    {
        if (_node?.Path is { } path && _editor.MapEvents.Replace(definition.Name, MapEventTreeEdit.Move(definition, path, offset)) == EditResult.Ok)
        {
            _node = _node with { Index = MapEventTreeEdit.Moved(definition, path, offset)[^1].Index };
        }
    }

    private void DeleteNode(MapEventDefinition definition)
    {
        if (_node?.Path is { } path)
        {
            _editor.MapEvents.Replace(definition.Name, MapEventTreeEdit.Remove(definition, path));
            _node = null;
        }
        else if (definition.Kind == MapEventKind.Quest && _node is { Parent.Count: 0, List: >= 0 } stage && stage.List < definition.Stages.Count)
        {
            _editor.MapEvents.Replace(definition.Name, MapEventTreeEdit.SetStage(definition, stage.List, null));
            _node = null;
        }
    }

    // Editing a node as text ---------------------------------------------------------------------------------------

    private void ShowNodeEditor(MapEventDefinition definition)
    {
        _text = new TextEdit { CustomMinimumSize = UiSizes.Height(170), WrapMode = TextEdit.LineWrappingMode.Boundary, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _box.AddChild(_text);
        var row = Row();
        Button(row, "Apply", () => ApplyText(definition));
        var conditions = MapEventTemplates.Conditions(_editor.Scenario.MapEvents.Set.Variables.Keys.Order(StringComparer.Ordinal).FirstOrDefault());
        var insert = Menu(row, "Insert condition ▾", [.. conditions.Select(c => c.Label)]);
        insert.IdPressed += id => _text?.InsertTextAtCaret(_nodeText.Write(conditions[(int)id].Condition));
        _textError = new Label { Modulate = ErrorColour, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        row.AddChild(_textError);
        FillText(definition);
        _text.TextChanged += () =>
        {
            if (_text is { Editable: true } text)
            {
                _typed.Note(TextKey(), text.Text, text.Text == _textShown);
            }
        };
    }

    /// <summary>The key of the node text's typing: the event and the node of its tree the text is of.</summary>
    private string TextKey() => $"text:{_selected}:{string.Join('/', _node?.Parent ?? [])}:{_node?.List}:{_node?.Index}";

    /// <summary>The chosen action (or quest stage, without its actions) as the map file writes it.</summary>
    private void FillText(MapEventDefinition definition)
    {
        if (_text is null || _textError is null)
        {
            return;
        }

        _textError.Text = "";
        (_text.Text, _text.Editable) = _node switch
        {
            { Path: { } path } when MapEventTreeEdit.Get(definition, path) is { } action => (_nodeText.Write(action), true),
            { Parent.Count: 0, List: >= 0 } stage when definition.Kind == MapEventKind.Quest && stage.List < definition.Stages.Count =>
                (_nodeText.Write(definition.Stages[stage.List]), true),
            _ => ("Choose an action in the tree to edit it here (a quest's stage: its requirement and texts), or add one with \"Add action\".", false),
        };
        _textShown = _text.Text;
        if (_text.Editable && _typed.Typed(TextKey()) is string typed)
        {
            _text.Text = typed;
        }
    }

    private void ApplyText(MapEventDefinition definition)
    {
        if (_text is not { Editable: true } text || _textError is null)
        {
            return;
        }

        try
        {
            var edited = _node switch
            {
                { Path: { } path } => MapEventTreeEdit.Replace(definition, path, _nodeText.ReadAction(text.Text)),
                { List: var stage } => MapEventTreeEdit.SetStage(definition, stage, _nodeText.ReadStage(text.Text, definition.Stages[stage].Actions)),
                _ => definition,
            };
            _typed.Forget(TextKey()); // applied: the field shows the text as the map writes it
            _editor.MapEvents.Replace(definition.Name, edited);
        }
        catch (FormatException e)
        {
            _textError.Text = e.Message;
        }
    }

    // Variables -----------------------------------------------------------------------------------------------------

    private void ShowVariables(MapEventSet set)
    {
        Heading("Map variables (whole numbers, with their starting values; campaign: kept for the next map, taken from the last map)");
        foreach (var (name, value) in set.Variables.OrderBy(v => v.Key, StringComparer.Ordinal))
        {
            var row = Row();
            row.AddChild(new Label { Text = name, CustomMinimumSize = UiSizes.Width(UiSizes.EventVariableWidth) });
            var spin = row.AddSpin(null, value, int.MinValue / 2, int.MaxValue / 2);
            Inspector.InspectorForm.OnNumber(spin, false, v => Check(_editor.MapEvents.SetVariable(name, v)));
            var kept = new CheckBox { Text = "Kept", ButtonPressed = set.IsKept(name), TooltipText = "Kept for the next map: a campaign carries its value at the end of this map on." };
            var taken = new CheckBox { Text = "Taken", ButtonPressed = set.IsTaken(name), TooltipText = "Taken from the last map: in a campaign it starts with the value the last map kept." };
            row.AddChild(kept);
            row.AddChild(taken);
            kept.Toggled += on => Check(_editor.MapEvents.SetCampaignVariable(name, on, taken.ButtonPressed));
            taken.Toggled += on => Check(_editor.MapEvents.SetCampaignVariable(name, kept.ButtonPressed, on));
            Button(row, "Remove", () => _editor.MapEvents.RemoveVariable(name));
        }

        var add = Row();
        var newName = new LineEdit { PlaceholderText = "new variable", CustomMinimumSize = UiSizes.Width(UiSizes.EventVariableWidth) };
        add.AddChild(newName);
        var start = add.AddSpin(null, 0, int.MinValue / 2, int.MaxValue / 2);
        _typed.Keep("variable", newName);
        _typed.Keep("variable-start", start);
        Button(add, "Add", () =>
        {
            var result = _editor.MapEvents.SetVariable(newName.Text, (int)start.Value);
            if (result == EditResult.Ok)
            {
                _typed.Forget("variable");
                _typed.Forget("variable-start");
            }

            return result;
        });
    }

    // Controls ------------------------------------------------------------------------------------------------------

    private void Heading(string text)
    {
        _box.AddChild(new HSeparator());
        _box.AddChild(new Label { Text = text, Modulate = new Color(0.95f, 0.85f, 0.6f) });
    }

    private HBoxContainer Row()
    {
        var row = new HBoxContainer();
        _box.AddChild(row);
        return row;
    }

    public event Action<EditResult>? Refused;

    private void Check(EditResult result)
    {
        if (result != EditResult.Ok)
        {
            Refused?.Invoke(result);
            Later();
        }
    }

    private void Button(Container row, string text, Func<EditResult> edit) => Button(row, text, () =>
    {
        Check(edit());
    });

    private static void Button(Container row, string text, Action pressed)
    {
        var button = new global::Godot.Button { Text = text };
        if (text switch { "Up" => UiIcon.ArrowUp, "Down" => UiIcon.ArrowDown, "Apply" => UiIcon.Confirm, "Delete" => UiIcon.Close, "Cancel" => UiIcon.Ban, _ => (UiIcon?)null } is { } icon)
        {
            button.WithIcon(icon);
        }

        button.Pressed += pressed;
        row.AddChild(button);
    }

    /// <summary>A drop-down menu; a null entry is a separator. Item ids are the entries' indexes.</summary>
    private static PopupMenu Menu(Container row, string text, IReadOnlyList<string?> items)
    {
        var menu = new MenuButton { Text = text, Flat = false };
        row.AddChild(menu);
        var popup = menu.GetPopup();
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is { } item)
            {
                popup.AddItem(item, i);
            }
            else
            {
                popup.AddSeparator();
            }
        }

        return popup;
    }
}
