using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>One conversion per army slot, with the same owner and stack previews on selection and confirmation.</summary>
internal sealed class TransformerSection(ITownSectionHost panel) : TownSection(panel)
{
    private sealed record Conversion(TransformOrder Order, HeroId? Visitor, string Owner, UndeadTransform Stacks);

    private readonly Dictionary<(TownArmy Army, int Slot), Conversion> _chosen = [];

    public VBoxContainer Row { get; } = new();

    protected override Node Anchor => Row;

    public void Reset() => _chosen.Clear();

    public override void Show(Town town) => Show(town, Row);

    internal void Show(Town town, VBoxContainer footer)
    {
        Row.ClearChildren(detach: true);
        if (UndeadTransformer.CheckTown(town) is not null)
        {
            return;
        }

        var options = Options(town).ToList();
        foreach (var key in _chosen.Keys.Where(key => !options.Contains(_chosen[key])).ToList())
        {
            _chosen.Remove(key);
        }

        if (options.Count == 0)
        {
            Row.AddChild(TownScreenPanel.Note(Texts.Key("transform.empty")));
            return;
        }

        var run = new Button { Text = Texts.Key("transform.review"), CustomMinimumSize = UiSizes.Width(150) };
        var selection = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var buttons = new List<(Conversion Choice, Button Toggle, Label Mark)>();
        void Update()
        {
            foreach (var (choice, toggle, mark) in buttons)
            {
                var selected = _chosen.GetValueOrDefault((choice.Order.Army, choice.Order.Slot)) == choice;
                toggle.SetPressedNoSignal(selected);
                mark.Text = selected ? Texts.Key("transform.selected") : Texts.Key("transform.select");
            }

            run.Disabled = _chosen.Count == 0;
            selection.Text = Texts.Line("transform.selection", ("count", _chosen.Count));
        }

        Row.AddChild(TownScreenPanel.Note(Texts.Key("transform.free")));
        var grid = Table(selectable: true);
        var playerColour = Palette.ForPlayer(State, Player);
        Row.AddChild(grid);
        foreach (var option in options)
        {
            AddPreview(grid, option);
            var order = option.Order;
            var toggle = new Button { ToggleMode = true, CustomMinimumSize = UiSizes.Size(118, 36) };
            toggle.AddThemeColorOverride(UiTheme.SelectionColor, playerColour);
            var mark = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            toggle.AddChild(mark);
            mark.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var stacks = option.Stacks;
            toggle.SetMeta(AutoInput.LabelMeta, $"{option.Owner} · {stacks.Count} {State.Creatures.Get(stacks.From).Name} → {stacks.Result} {State.Creatures.Get(stacks.To).Name}");
            toggle.Toggled += on =>
            {
                if (on)
                {
                    _chosen[(order.Army, order.Slot)] = option;
                }
                else
                {
                    _chosen.Remove((order.Army, order.Slot));
                }

                Update();
            };
            buttons.Add((option, toggle, mark));
            grid.AddChild(toggle);
        }

        var actions = new HBoxContainer();
        actions.AddChild(selection);
        actions.AddChild(run);
        footer.AddChild(actions);
        run.Pressed += () => Review(town, run);
        Update();
    }

    private IEnumerable<Conversion> Options(Town town)
    {
        var armies = new List<(TownArmy Key, Army Slots, HeroId? Visitor, string Owner)>
        {
            (TownArmy.Garrison, town.Garrison, null, RecruitControls.Garrison(town)),
        };
        if (TownRules.VisitingHero(State, town) is { } hero)
        {
            armies.Add((TownArmy.VisitingHero, hero.Army, hero.Id, Texts.Line("transform.visitor", ("name", hero.Name))));
        }

        foreach (var (key, slots, visitor, owner) in armies)
        {
            foreach (var (slot, stack) in slots.Stacks)
            {
                var lines = UndeadTransformer.NeedsLine(State, stack.Creature) ? new[] { CreatureCategory.A, CreatureCategory.B } : [CreatureCategory.None];
                foreach (var line in lines)
                {
                    if (UndeadTransformer.Of(State, town, stack.Creature, stack.Count, line).Transform is { } transform)
                    {
                        yield return new Conversion(new TransformOrder(key, slot, line), visitor, owner, transform);
                    }
                }
            }
        }
    }

    private static GridContainer Table(bool selectable)
    {
        var grid = new GridContainer { Columns = selectable ? 5 : 4 };
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Section);
        grid.AddChild(new Label { Text = Texts.Key("transform.owner"), ThemeTypeVariation = UiTheme.HeadingLabel });
        grid.AddChild(new Label { Text = Texts.Key("transform.input"), ThemeTypeVariation = UiTheme.HeadingLabel });
        grid.AddChild(new Control());
        grid.AddChild(new Label { Text = Texts.Key("transform.output"), ThemeTypeVariation = UiTheme.HeadingLabel });
        if (selectable)
        {
            grid.AddChild(new Control());
        }

        return grid;
    }

    private void AddPreview(GridContainer grid, Conversion option)
    {
        var stacks = option.Stacks;
        grid.AddChild(new Label
        {
            Text = option.Owner, CustomMinimumSize = UiSizes.Width(188), AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.Fill,
        });
        grid.AddChild(RecruitControls.Stack(State.Creatures.Get(stacks.From), stacks.Count));
        grid.AddChild(new Label { Text = "→" });
        grid.AddChild(RecruitControls.Stack(State.Creatures.Get(stacks.To), stacks.Result));
    }

    private void Review(Town town, Button run)
    {
        var selected = _chosen.Values.OrderBy(c => c.Order.Army).ThenBy(c => c.Order.Slot).ToList();
        var body = new VBoxContainer();
        var grid = Table(selectable: false);
        foreach (var option in selected)
        {
            AddPreview(grid, option);
        }

        if (selected.Count > Army.SlotCount)
        {
            var scroll = new ScrollContainer { CustomMinimumSize = UiSizes.Size(780, 380), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            scroll.AddChild(grid);
            body.AddChild(scroll);
        }
        else
        {
            body.AddChild(grid);
        }

        body.AddChild(new HSeparator());
        body.AddChild(new Label { Text = Texts.Key("transform.warning"), Modulate = UiTheme.TextCaution });
        var player = Player;
        ConfirmDialog.Open(run, Texts.Key("transform.title"), body, Texts.Key("transform.confirm"), () =>
        {
            // A network update can replace a stack, its owner or its upgraded output while the question is open.
            if (Shown is not { } current || current.Id != town.Id || Player != player || selected.Except(Options(current)).Any())
            {
                Panel.ShowStatus(Texts.Line("transform.changed"));
                return;
            }

            _chosen.Clear();
            Run(new TransformCreaturesCommand(player, town.Id, selected.Select(c => c.Order).ToList()));
        }, cancelFirst: true);
    }

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnHeroPresence(refresh, events).OnArmies(events, Panel);
}
