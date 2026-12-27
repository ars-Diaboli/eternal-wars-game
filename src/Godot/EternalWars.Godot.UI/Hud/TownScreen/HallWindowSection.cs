using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The Hall (ADR-296): the buildings in columns by kind (Core, Military, Magic, Dwellings, Unique; the <c>kind</c> column of
/// <c>buildings.csv</c>) with their requirement links drawn between the tiles; hovering a tile lights its chain of requirements and dims the
/// rest. The dwellings stand as the 7-of-9 block, a row per tier. A click selects a tile for the detail dialog: the cost with what is lacking,
/// the requirements as ✓ / ✗ buttons that select them, what the level gives, the refusal, and Build; a dwelling that would close others
/// draws them crossed through, with the warning on the dialog. "Show in town" closes the Hall and shows a ghost of the selected level on its plot of the
/// 3D scene (ADR-304).
/// </summary>
internal sealed class HallWindowSection(TownScreenPanel panel)
{
    private static readonly Vector2 HallTileSize = new(128, 84);

    /// <summary>The selected tile of the Hall: a building's id, or a dwelling's plot id (<see cref="TownOverview.DwellingPlot"/>).</summary>
    private string? _hallSelected;

    /// <summary>The open Hall's tiles, so a selection changes in place; null while the Hall is not open.</summary>
    private HallView? _hall;

    internal void Select(string? plot) => _hallSelected = plot;

    private ConfirmDialog? _details;

    internal void Close()
    {
        _hall = null;
        HideDetails();
    }

    private void HideDetails()
    {
        var dialog = _details;
        _details = null;
        dialog?.Cancel();
    }

    /// <summary>
    /// The Hall's events beside every window's (the buildings, the governor's discount, the day's building): the owner's resources, what
    /// each tile and the dialog show as lacking.
    /// </summary>
    internal void HallEvents(RefreshScheduler refresh, IEventSubscriber events) => refresh.OnTreasury(events, panel);

    internal void FillHall(Town town, VBoxContainer body)
    {
        var state = panel.State;
        var playerColour = Palette.ForPlayer(state, panel.Player);
        var catalog = TownRules.Buildings(state, town);
        var nodes = BuildingTree.For(state, town).ToDictionary(n => n.Building.Value);
        var hall = new HallView(nodes);
        var tiles = hall.Tiles;
        var requires = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var links = new HallLinks();
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", UiSpacing.Gap * 2);
        var choice = HallChoice(town, _hallSelected);
        hall.Closing = Closing(choice);

        BuildingTile Tile(BuildingNode node)
        {
            var tile = new BuildingTile(node.Name, BuildingIcons.For(node.Building.Value), node.Next is null ? node.Level : node.Level + 1,
                node.MaxLevel, node.Status, node.Cost, panel.Treasury, TileTooltip(node.Status, node.Refusal?.Text), compact: true)
            {
                CustomMinimumSize = HallTileSize,
            };
            var id = node.Building;
            tile.WithInfo(detailed => InfoSheets.Building(panel.Session.State, town, id, detailed));
            return Track(tile, id.Value);
        }

        BuildingTile Track(BuildingTile tile, string key)
        {
            tile.AddThemeColorOverride(UiTheme.SelectionColor, playerColour);
            tiles[key] = tile;
            hall.Tooltips[key] = tile.TooltipText;
            tile.Pressed += () => SelectHall(key);
            tile.MouseEntered += () =>
            {
                hall.Hovered = key;
                hall.Light(key);
            };
            tile.MouseExited += () =>
            {
                hall.Hovered = null;
                hall.Light(_hallSelected);
            };
            if (key == _hallSelected)
            {
                tile.ToggleMode = true;
                tile.ButtonPressed = true;
            }

            return tile;
        }

        foreach (var kind in new[] { BuildingKind.Core, BuildingKind.Military, BuildingKind.Magic, BuildingKind.Dwelling, BuildingKind.Unique })
        {
            var column = new VBoxContainer();
            column.AddHeading(KindName(kind));
            var buildings = catalog.TownBuildings.Where(b => catalog.KindOf(b) == kind && nodes.ContainsKey(b.Value)).ToList();
            if (kind == BuildingKind.Dwelling)
            {
                var growth = new HBoxContainer();
                foreach (var building in buildings)
                {
                    growth.AddChild(Tile(nodes[building.Value]));
                }

                column.AddChild(growth);
                column.AddChild(DwellingBlock(town, Track));
            }
            else
            {
                foreach (var building in buildings)
                {
                    column.AddChild(Tile(nodes[building.Value]));
                }
            }

            columns.AddChild(column);
        }

        var stack = new MarginContainer();
        stack.AddChild(links);
        stack.AddChild(columns);
        body.AddChild(stack);

        // The links: each tile's next (or last) level's requirements, from the required tile to the tile.
        foreach (var (key, _) in tiles)
        {
            requires[key] = Requirements(town, key).SelectMany(r => KeysOf(town, r.Building.Value)).Where(tiles.ContainsKey).Distinct().ToList();
        }

        links.Links = [.. requires.SelectMany(r => r.Value.Select(from => (tiles[from], tiles[r.Key])))];

        hall.Light = key =>
        {
            var chain = new HashSet<string>(StringComparer.Ordinal);
            void Walk(string k)
            {
                if (chain.Add(k) && requires.TryGetValue(k, out var prerequisites))
                {
                    prerequisites.ForEach(Walk);
                }
            }

            if (key is not null)
            {
                Walk(key);
            }

            foreach (var (k, tile) in tiles)
            {
                tile.Modulate = key is null || chain.Contains(k) ? hall.Closing.Contains(k) ? ClosingTint : Colors.White : UiTheme.DimmedMissing;
            }

            links.Lit = key is null ? null : chain;
            links.QueueRedraw();
        };

        foreach (var key in hall.Closing.Where(tiles.ContainsKey))
        {
            MarkClosing(hall, key);
        }

        _hall = hall;
        hall.Light(_hallSelected);
        ShowDetails(town, nodes, choice);
    }

    /// <summary>
    /// Selects a tile of the open Hall in place: the tile pressed, the lines a dwelling would close crossed through, the lit chain under the
    /// pointer, and the detail dialog; the tiles and their scroll stay.
    /// </summary>
    private void SelectHall(string? key)
    {
        if (_hall is not { } hall || panel.Window is null || panel.Current is not { } town)
        {
            return;
        }

        var previous = _hallSelected;
        _hallSelected = key;
        if (previous is { } was && was != key && hall.Tiles.TryGetValue(was, out var unselected))
        {
            unselected.ButtonPressed = false;
            unselected.ToggleMode = false;
        }

        if (key is { } now && hall.Tiles.TryGetValue(now, out var selected))
        {
            selected.ToggleMode = true;
            selected.ButtonPressed = true; // again when the pressed tile was clicked (its toggle let go)
        }

        var choice = HallChoice(town, key);
        var closing = Closing(choice);
        foreach (var open in hall.Closing.Where(k => !closing.Contains(k) && hall.Tiles.ContainsKey(k)))
        {
            Reopen(hall, open);
        }

        foreach (var shut in closing.Where(k => !hall.Closing.Contains(k) && hall.Tiles.ContainsKey(k)))
        {
            MarkClosing(hall, shut);
        }

        hall.Closing = closing;
        hall.Light(hall.Hovered ?? _hallSelected);
        ShowDetails(town, hall.Nodes, choice);
    }

    /// <summary>The 7-of-9 choice the selected tile makes, when it is a dwelling: the lines building it would close.</summary>
    private DwellingChoice? HallChoice(Town town, string? key) =>
        key is { } chosen && TownRules.Lines(panel.State, town).FirstOrDefault(l => TownOverview.DwellingPlot(l.Id) == chosen) is { } line
            ? BuildingTree.DwellingChoices(panel.State, town).FirstOrDefault(c => c.Line == line)
            : null;

    private static HashSet<string> Closing(DwellingChoice? choice) =>
        choice?.ClosedLines.Select(l => TownOverview.DwellingPlot(l.Id)).ToHashSet(StringComparer.Ordinal) ?? new HashSet<string>(StringComparer.Ordinal);

    /// <summary>A line the selected dwelling would close: its tile crossed through, the warning in its tooltip.</summary>
    private static void MarkClosing(HallView hall, string key)
    {
        var tile = hall.Tiles[key];
        tile.TooltipText = Texts.Key("town.hall-window.closes-line");
        hall.Crosses[key] = CrossOut(tile);
    }

    /// <summary>A line no longer closed by the selection: its tile as it was.</summary>
    private static void Reopen(HallView hall, string key)
    {
        var tile = hall.Tiles[key];
        tile.TooltipText = hall.Tooltips[key];
        tile.Modulate = Colors.White;
        if (hall.Crosses.Remove(key, out var cross))
        {
            cross.QueueFree();
        }
    }

    private static readonly Color ClosingTint = new(1f, 0.55f, 0.5f, 0.85f);

    /// <summary>The 7-of-9 block: a column per tier with its two dwellings one above the other (the tier-5 line alone).</summary>
    private Control DwellingBlock(Town town, Func<BuildingTile, string, BuildingTile> track)
    {
        var state = panel.State;
        var tiers = TownRules.Lines(state, town).GroupBy(l => l.Tier).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();
        var block = new GridContainer { Columns = Math.Max(1, tiers.Count) };
        foreach (var tier in tiers)
        {
            block.AddChild(new Label { Text = Texts.Line("town.hall-window.tier", ("tier", tier[0].Tier)),
                HorizontalAlignment = HorizontalAlignment.Center, ThemeTypeVariation = UiTheme.QuietLabel });
        }

        for (var i = 0; i < 2; i++)
        {
            foreach (var lines in tiers)
            {
                if (i >= lines.Count)
                {
                    block.AddChild(new Control());
                    continue;
                }

                var line = lines[i];
                var status = BuildingTree.DwellingStatus(state, town, line);
                var next = TownRules.NextDwellingLevel(state, town, line);
                var level = town.DwellingLevel(line.Id);
                var key = TownOverview.DwellingPlot(line.Id);
                var tooltip = TileTooltip(status, TownRules.CheckDwelling(state, town, line.Id)?.Text);
                var tile = new BuildingTile(line.Name, BuildingIcons.Dwelling(line.Id.Value), next is null ? level : level + 1, line.UpgradesTo is null ? 1 : 2, status,
                    next is null ? null : TownRules.BuildCost(state, town, next), panel.Treasury, tooltip, compact: true) { CustomMinimumSize = HallTileSize };
                var dwelling = line;
                tile.WithInfo(detailed => InfoSheets.Dwelling(panel.Session.State, town, dwelling, detailed));
                block.AddChild(track(tile, key));
            }
        }

        return block;
    }

    /// <summary>A crossed-through tile: a line the selected dwelling would close. The cross, which goes when the selection changes.</summary>
    private static Label CrossOut(BuildingTile tile)
    {
        tile.Modulate = ClosingTint;
        var cross = new Label
        {
            Text = "╳",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        cross.AddThemeFontSizeOverride("font_size", UiFonts.TileCrossSize);
        cross.AddThemeColorOverride("font_color", new Color(0.9f, 0.2f, 0.2f, 0.8f));
        tile.AddChild(cross);
        cross.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return cross;
    }

    /// <summary>The detail dialog of the selected tile: the next level, its cost, requirements, what it gives, the refusal and Build.</summary>
    private void ShowDetails(Town town, IReadOnlyDictionary<string, BuildingNode> nodes, DwellingChoice? choice)
    {
        var state = panel.State;
        HideDetails();
        if (_hallSelected is null)
        {
            return;
        }

        var line = TownRules.Lines(state, town).FirstOrDefault(l => TownOverview.DwellingPlot(l.Id) == _hallSelected);
        BuildingNode? node = line is null ? nodes.GetValueOrDefault(_hallSelected) : null;
        if (line is null && node is null)
        {
            _hallSelected = null;
            return;
        }

        var next = line is null ? node!.Next : TownRules.NextDwellingLevel(state, town, line);
        var refusal = (line is null ? node!.Refusal : TownRules.CheckDwelling(state, town, line.Id))?.Text;
        var sheet = line is null ? InfoSheets.Building(state, town, node!.Building, false) : InfoSheets.Dwelling(state, town, line, false);
        var text = new VBoxContainer { CustomMinimumSize = UiSizes.Width(460) };
        text.AddThemeConstantOverride("separation", UiSpacing.Row);
        var title = line is null
            ? next is null ? Texts.Line("town.hall-window.complete", ("building", node!.Name))
                : Texts.Line("hall.level", ("building", next.Name), ("level", next.Level), ("max", node!.MaxLevel))
            : next is null ? Texts.Line("town.hall-window.dwelling-complete", ("creature", line.Name)) : next.Level == 1
                ? Texts.Line("town.hall-window.dwelling", ("creature", line.Name)) : Texts.Line("town.hall-window.dwelling-upgrade", ("creature", line.Name));
        if (next is not null)
        {
            var cost = new HBoxContainer();
            cost.AddChild(new Label { Text = Texts.Key("town.hall-window.cost"), ThemeTypeVariation = UiTheme.QuietLabel });
            var price = new CostLabel(TownRules.BuildCost(state, town, next), panel.Treasury);
            cost.AddChild(price);
            if (!price.Lacking.IsEmpty)
            {
                cost.AddChild(TownScreenPanel.Note(Texts.Line("town.hall-window.you-lack", ("lacking", ResourceIcons.Describe(price.Lacking))),
                    UiTheme.TextRefusal));
            }

            text.AddChild(cost);
            if (next.Requires.Count > 0)
            {
                var needs = new HFlowContainer();
                needs.AddChild(new Label { Text = Texts.Key("town.hall-window.needs"), ThemeTypeVariation = UiTheme.QuietLabel });
                foreach (var requirement in next.Requires)
                {
                    var met = TownRules.Level(state, town, requirement.Building) >= requirement.Level;
                    var target = KeysOf(town, requirement.Building.Value).FirstOrDefault();
                    var name = BuiltInBuildings.DwellingTier(requirement.Building) is { } tier
                        ? Texts.Line(requirement.Level > 1 ? Texts.Key("town.hall-window.tier-upgraded")
                            : Texts.Key("town.hall-window.tier-dwelling"), ("tier", tier))
                        : Texts.Shown(TownRules.Buildings(state, town).Get(requirement.Building, requirement.Level).Name);
                    var link = new Button { Text = $"{(met ? "✓" : "✗")} {name}", Flat = true, Disabled = target is null };
                    link.AddThemeColorOverride("font_color", met ? UiTheme.TextComplete : UiTheme.TextRefusal);
                    link.Pressed += () => SelectHall(target);
                    needs.AddChild(link);
                }

                text.AddChild(needs);
            }
        }

        foreach (var info in sheet.Text.Take(4))
        {
            text.AddChild(TownScreenPanel.Note(info));
        }

        if (choice is { ClosedLines.Count: > 0 })
        {
            text.AddChild(TownScreenPanel.Note(Texts.Line("town.hall-window.closes",
                ("dwellings", string.Join(", ", choice.ClosedLines.Select(l => Texts.Shown(l.Name))))), UiTheme.TextCaution));
        }

        if (refusal is not null && next is not null)
        {
            text.AddChild(TownScreenPanel.Note(refusal, UiTheme.TextRefusal));
        }

        if (next is not null)
        {
            text.AddChild(new HSeparator());
            text.AddChild(DetailActions(town, line, node, next, title, refusal));
        }

        var key = _hallSelected;
        _details = ConfirmDialog.OpenDetails(panel, title, text, () =>
        {
            if (_details is null)
            {
                return; // replaced by a prerequisite or a refresh
            }

            _details = null;
            SelectHall(null);
            if (_hall is { } hall && hall.Tiles.TryGetValue(key, out var tile))
            {
                tile.GrabFocus();
            }
        });
    }

    private HBoxContainer DetailActions(Town town, CreatureDefinition? line, BuildingNode? node, BuildingLevel next, string title, string? refusal)
    {
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        var plot = line is null ? node!.Building.Value : TownOverview.DwellingPlot(line.Id);
        if (panel.Scene is { IsOpen: true } scene
            && scene.Plots.FirstOrDefault(p => p.Id == plot) is { } shown && (shown.Buildable || shown.State is PlotState.Built or PlotState.BuiltToday))
        {
            // "Show in town" (ADR-304): the Hall closes and a ghost of the next level stands on its plot (not on land that can never take it).
            var level = next.Level;
            var show = new Button { Text = Texts.Key("town.hall-window.show-town"), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                TooltipText = Texts.Key("town.hall-window.show-in-town-tip") };
            show.Pressed += () =>
            {
                _hallSelected = null;
                panel.CloseWindow();
                if (scene.ShowGhost(plot, level))
                {
                    panel.Status.Text = Texts.Line("town.hall-window.showing", ("building", title));
                }
            };
            actions.AddChild(show);
        }

        var build = new Button { Text = next.Level > 1 && line is not null ? Texts.Key("common.upgrade")
            : Texts.Key("common.build"), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, Disabled = refusal is not null, TooltipText = refusal ?? "" };
        var player = panel.Player;
        build.Pressed += () =>
        {
            SelectHall(null);
            panel.Run(line is null ? new BuildCommand(player, town.Id, node!.Building) : new BuildDwellingCommand(player, town.Id, line.Id));
        };
        actions.AddChild(build);
        return actions;
    }

    /// <summary>The requirements a tile's links show: its next level's, or the last level's once fully built.</summary>
    private IReadOnlyList<BuildingRequirement> Requirements(Town town, string key)
    {
        var state = panel.State;
        if (TownRules.Lines(state, town).FirstOrDefault(l => TownOverview.DwellingPlot(l.Id) == key) is { } line)
        {
            var building = BuiltInBuildings.Dwelling(line.Tier);
            var level = TownRules.NextDwellingLevel(state, town, line)?.Level ?? Math.Max(1, town.DwellingLevel(line.Id));
            return TownRules.Buildings(state, town).Get(building, level).Requires;
        }

        var catalog = TownRules.Buildings(state, town);
        var id = new Core.Domain.Common.BuildingId(key);
        return TownRules.NextLevel(state, town, id)?.Requires ?? catalog.Get(id, Math.Clamp(town.Level(id), 1, catalog.MaxLevel(id))).Requires;
    }

    /// <summary>The Hall's tile keys a requirement points to: the building, or every line of a dwelling requirement's tier.</summary>
    private IEnumerable<string> KeysOf(Town town, string building) =>
        BuiltInBuildings.DwellingTier(building) is { } tier
            ? TownRules.Lines(panel.State, town).Where(l => l.Tier == tier).Select(l => TownOverview.DwellingPlot(l.Id))
            : [building];

    /// <summary>Why the tile's next level cannot be built; nothing where the tile itself says all of it: "can build", "built", "tomorrow" (ADR-757).</summary>
    internal static string TileTooltip(BuildingStatus status, string? refusal) =>
        status is BuildingStatus.Available or BuildingStatus.Complete or BuildingStatus.BuiltToday ? "" : refusal ?? "";

    private static string KindName(BuildingKind kind) => kind switch
    {
        BuildingKind.Core => Texts.Line("town.hall-window.core"),
        BuildingKind.Military => Texts.Line("town.hall-window.military"),
        BuildingKind.Magic => Texts.Line("town.hall-window.magic"),
        BuildingKind.Dwelling => Texts.Line("town.hall-window.dwellings", ("max", TownRules.MaxDwellings)),
        _ => Texts.Line("town.hall-window.unique"),
    };
}

/// <summary>The open Hall's tiles by key, so its selection changes in place: the tooltips before a closing note, the crosses, the dialog.</summary>
internal sealed class HallView(IReadOnlyDictionary<string, BuildingNode> nodes)
{
    public IReadOnlyDictionary<string, BuildingNode> Nodes => nodes;

    public Dictionary<string, BuildingTile> Tiles { get; } = new(StringComparer.Ordinal);

    /// <summary>The tiles' own tooltips, without the note of a line the selection would close.</summary>
    public Dictionary<string, string> Tooltips { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, Label> Crosses { get; } = new(StringComparer.Ordinal);

    /// <summary>The lines the selected dwelling would close.</summary>
    public HashSet<string> Closing { get; set; } = new(StringComparer.Ordinal);

    /// <summary>The tile under the pointer, whose chain of requirements is lit.</summary>
    public string? Hovered { get; set; }

    /// <summary>Lights a tile's chain of requirements and dims the rest (null: none lit).</summary>
    public Action<string?> Light { get; set; } = _ => { };
}

/// <summary>The Hall's requirement links (ADR-296): a line from each required tile to the tile needing it, drawn behind the tiles; a lit chain in bright bronze.</summary>
internal sealed partial class HallLinks : Control
{
    public HallLinks() => MouseFilter = Control.MouseFilterEnum.Ignore;

    private int _settling;
    private IReadOnlyList<(Control From, Control To)> _links = [];

    /// <summary>The links; set once the tiles are built, which settle over the next frames.</summary>
    public IReadOnlyList<(Control From, Control To)> Links
    {
        get => _links;
        set
        {
            _links = value;
            _settling = 10;
        }
    }

    /// <summary>The tiles of the hovered chain, or null when nothing is hovered.</summary>
    public HashSet<string>? Lit { get; set; }

    public override void _Process(double delta)
    {
        if (_settling > 0)
        {
            _settling--;
            QueueRedraw(); // the tiles settle over the frames after the window is built
        }
    }

    public override void _Draw()
    {
        var origin = GetGlobalRect().Position;
        foreach (var (from, to) in Links)
        {
            if (!IsInstanceValid(from) || !IsInstanceValid(to))
            {
                continue;
            }

            var a = from.GetGlobalRect().GetCenter() - origin;
            var b = to.GetGlobalRect().GetCenter() - origin;
            var lit = Lit is not null && from.Modulate.A > 0.5f && to.Modulate.A > 0.5f;
            DrawLine(a, b, lit ? UiTheme.BorderBright : new Color(UiTheme.BorderDim, 0.6f), lit ? 3 : 2, antialiased: true);
        }
    }
}
