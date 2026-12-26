using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>Compare one hero at a time with the incumbent, including the effects of filling a vacant post.</summary>
internal sealed class GovernorSection(ITownSectionHost panel) : TownSection(panel)
{
    public VBoxContainer Row { get; } = new();

    protected override Node Anchor => Row;

    public override void Show(Town town)
    {
        Row.ClearChildren(detach: true);
        Fill(Panel, town, Row);
    }

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) => WatchCandidates(refresh, events);

    internal static void WatchCandidates(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<GovernorChanged>(events).On<HeroHired>(events).On<HeroDismissed>(events).On<HeroDefeated>(events)
            .On<HeroLeveledUp>(events).On<LessonTaken>(events).On<WitchHutSkillLearned>(events).On<MapEventSkillGained>(events);

    internal static void Fill(ITownSectionHost host, Town town, VBoxContainer body)
    {
        var state = host.Session.State;
        var player = state.CurrentPlayer.Id;
        var incumbent = StewardshipRules.GovernorOf(state, town);
        var candidates = state.AllHeroesOf(player).Where(hero => hero != incumbent && hero.SkillLevelOf(BuiltInSkills.Stewardship) > SkillLevel.None)
            .OrderBy(hero => Texts.Shown(hero.Name), Texts.Order).ToList();
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", UiSpacing.Section);
        body.AddChild(row);
        var list = new VBoxContainer { CustomMinimumSize = UiSizes.Width(218) };
        list.AddHeading(Texts.Key("governor.candidates"));
        row.AddChild(list);
        var card = new PanelContainer { ThemeTypeVariation = UiTheme.TilePanel, CustomMinimumSize = UiSizes.Width(605) };
        row.AddChild(card);
        var details = new VBoxContainer();
        card.AddChild(details);

        void Compare(Hero? candidate)
        {
            details.ClearChildren(detach: true);
            details.AddChild(Comparison(town, incumbent, candidate));
            details.AddChild(new HSeparator());
            if (candidate is not null && StewardshipRules.TownGovernedBy(state, candidate) is { } elsewhere)
            {
                details.AddChild(TownScreenPanel.Note(Texts.Line("governor.transfer", ("name", candidate.Name), ("town", elsewhere.Name)), UiTheme.TextCaution));
            }

            var actions = new HBoxContainer();
            if (incumbent is not null)
            {
                var dismiss = new Button { Text = Texts.Key("governor.dismiss") };
                dismiss.Pressed += () => host.Run(new DismissGovernorCommand(player, town.Id));
                actions.AddChild(dismiss);
            }

            if (candidate is not null)
            {
                var refusal = StewardshipRules.CheckAppoint(state, town, candidate)?.Text;
                var appoint = new Button
                {
                    Text = Texts.Line("governor.appoint", ("name", candidate.Name)), Disabled = refusal is not null, TooltipText = refusal ?? "",
                };
                appoint.Pressed += () => host.Run(new AppointGovernorCommand(player, town.Id, candidate.Id));
                actions.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
                actions.AddChild(appoint);
            }

            details.AddChild(actions);
        }

        if (candidates.Count == 0)
        {
            list.AddChild(TownScreenPanel.Note(incumbent is null ? Texts.Key("governor.required") : Texts.Key("governor.none")));
        }

        var group = new ButtonGroup();
        var playerColour = Palette.ForPlayer(state, player);
        foreach (var hero in candidates)
        {
            var choice = new Button
            {
                Text = hero.Name, Icon = HeroIcons.PortraitOrPlaceholder(hero.PortraitHero, hero.Name, 40),
                Alignment = HorizontalAlignment.Left, ToggleMode = true, ButtonGroup = group, ButtonPressed = hero == candidates[0],
            };
            choice.AddThemeColorOverride(UiTheme.SelectionColor, playerColour);
            choice.WithInfo(detailed => InfoSheets.Hero(state, hero, player, detailed));
            choice.Pressed += () => Compare(hero);
            list.AddChild(choice);
        }

        Compare(candidates.FirstOrDefault());
    }

    private static GridContainer Comparison(Town town, Hero? incumbent, Hero? candidate)
    {
        var current = GovernorBenefits.For(town, incumbent);
        var next = GovernorBenefits.For(town, candidate);
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Gap);
        void Add(string caption, string before, string after, int change = 0, string tip = "")
        {
            grid.AddChild(new Label { Text = caption, ThemeTypeVariation = UiTheme.QuietLabel, TooltipText = tip });
            grid.AddChild(Value(before));
            var projected = Value(candidate is null ? "—" : after);
            if (candidate is not null && change != 0)
            {
                projected.AddThemeColorOverride("font_color", change > 0 ? UiTheme.TextComplete : UiTheme.TextCaution);
            }

            grid.AddChild(projected);
        }

        grid.AddChild(new Control());
        grid.AddChild(Value(Texts.Key("governor.current"), heading: true));
        grid.AddChild(Value(Texts.Key("governor.candidate"), heading: true));
        Add("", incumbent?.Name ?? Texts.Line("governor.empty"), candidate?.Name ?? "");
        Add(Texts.Key("governor.stewardship"), current.Level.Name(), next.Level.Name());
        Add(Texts.Key("governor.building"), $"{current.BuildingDiscount} %", $"{next.BuildingDiscount} %", next.BuildingDiscount - current.BuildingDiscount);
        Add(Texts.Key("governor.creature"), $"{current.CreatureDiscount} %", $"{next.CreatureDiscount} %", next.CreatureDiscount - current.CreatureDiscount);
        Add(Texts.Key("governor.limit"), $"{current.CaravanLimit}", $"{next.CaravanLimit}", next.CaravanLimit - current.CaravanLimit);
        Add(Texts.Key("governor.market"), Texts.Number(current.MarketHalves / 2.0, "0.#"), Texts.Number(next.MarketHalves / 2.0, "0.#"),
            next.MarketHalves - current.MarketHalves, Texts.Line("governor.market.tip"));
        return grid;
    }

    private static Label Value(string text, bool heading = false) => new()
    {
        Text = text, HorizontalAlignment = HorizontalAlignment.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(160),
        ThemeTypeVariation = heading ? UiTheme.HeadingLabel : "",
    };
}
