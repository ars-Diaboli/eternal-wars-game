using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The other windows (ADR-296): the town's defences (walls, towers, gate and moat at their level, the next level's gain, the garrison's strength,
/// the siege bonus of the unique buildings and the Grail building); the caravan (<see cref="CaravanSection"/>); the governor list from the
/// town's portrait, each hero with the discount it would give; the Undead Transformer (<see cref="TransformerSection"/>).
/// </summary>
internal sealed class DefencesWindowSection(TownScreenPanel panel)
{
    /// <summary>The defences' events beside every window's (the fort and the unique buildings): the garrison and its hero, and the fort's price.</summary>
    internal void FortEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.OnArmies(events, panel)
            .OnHeroPresence(events, panel)
            .OnTreasury(events, panel);

    /// <summary>
    /// The caravan's events beside every window's: the caravans, the map dwellings and providers it reaches, the garrison it sends from,
    /// and what the owner can pay.
    /// </summary>
    internal void CaravanEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        panel.Caravan.WatchCaravans(refresh, events);

    /// <summary>The governor list's events beside every window's: who governs which town, and the owner's heroes hired or dismissed.</summary>
    internal void GovernorEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        GovernorSection.WatchCandidates(refresh, events);

    /// <summary>The transformer's events beside every window's: the stacks of the garrison and the visiting hero.</summary>
    internal void TransformerEvents(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.OnArmies(events, panel)
            .OnHeroPresence(events, panel);

    internal void FillFort(Town town, VBoxContainer body)
    {
        var state = panel.State;
        var fort = FortOverview.For(state, town);
        var comparison = new HBoxContainer();
        comparison.AddThemeConstantOverride("separation", UiSpacing.Section);
        body.AddChild(comparison);
        var current = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        comparison.AddChild(current);
        void Benefit(VBoxContainer side, UiIcon icon, string text)
        {
            var row = new HBoxContainer();
            if (UiIcons.Get(icon, 28) is { } picture)
            {
                row.AddChild(new TextureRect { Texture = picture, StretchMode = TextureRect.StretchModeEnum.KeepCentered });
            }

            row.AddChild(new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            side.AddChild(row);
        }

        current.AddHeading(fort.Level == 0 ? "No fort: the town is not besieged, its garrison fights in the open" : panel.BuildingName(town, BuiltInBuildings.Fort));
        foreach (var line in fort.Defences)
        {
            Benefit(current, line == fort.Defences[0] ? UiIcon.TownFort : UiIcon.TownHall, line);
        }

        Benefit(current, UiIcon.Recruit, Texts.Line("fort.growth", ("percent", fort.Growth)));
        if (fort.Next is { } next)
        {
            comparison.AddChild(new VSeparator());
            var upgrade = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            comparison.AddChild(upgrade);
            upgrade.AddHeading($"Next: {next.Name}");
            foreach (var gain in fort.Gains)
            {
                Benefit(upgrade, gain == fort.Gains[0] ? UiIcon.TownFort : UiIcon.TownHall, gain);
            }

            if (fort.NextGrowth > fort.Growth)
            {
                Benefit(upgrade, UiIcon.Recruit, Texts.Line("fort.growth", ("percent", fort.NextGrowth)));
            }

            var refusal = TownRules.CheckBuild(state, town, BuiltInBuildings.Fort);
            var build = new Button { Text = $"Build {next.Name}", Disabled = refusal is not null, TooltipText = refusal ?? "" }
                .WithCost(TownRules.BuildCost(state, town, next), treasury: panel.Treasury);
            build.Pressed += () => panel.Run(new BuildCommand(panel.Player, town.Id, BuiltInBuildings.Fort));
            if (refusal is not null)
            {
                body.AddChild(TownScreenPanel.Note(refusal, UiTheme.TextRefusal));
            }

            body.AddChild(build);
        }
        else if (fort.FullyBuilt)
        {
            body.AddChild(TownScreenPanel.Note("The fort is fully built.", UiTheme.TextComplete));
        }

        body.AddChild(new HSeparator());
        var strength = fort.Strength;
        body.AddChild(new Label
        {
            Text = $"Garrison strength: {strength}" + (town.GarrisonHero is { } inside ? $", led by {inside.Name} (level {inside.Level})" : ", without a hero"),
        });
        var siege = fort.Siege;
        body.AddChild(new Label
        {
            Text = siege.IsNone ? "No building of the town adds to its defender in a siege." : $"A defending hero gets: {DescribeSiege(siege)}",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
    }

    private static string DescribeSiege(SiegeBonus bonus)
    {
        var parts = new List<string>();
        void Add(int value, string name)
        {
            if (value != 0)
            {
                parts.Add($"{value:+0;−0} {name}");
            }
        }

        Add(bonus.Attack, "Attack");
        Add(bonus.Defense, "Defense");
        Add(bonus.SpellPower, "Power");
        Add(bonus.Knowledge, "Knowledge");
        Add(bonus.Morale, "morale");
        Add(bonus.Luck, "luck");
        Add(bonus.Initiative, "initiative for every stack");
        return string.Join(", ", parts);
    }

    internal void FillCaravan(Town town, VBoxContainer body)
    {
        if (town.Level(BuiltInBuildings.Caravan) < 1)
        {
            body.AddChild(panel.NotBuilt(town, BuiltInBuildings.Caravan));
            return;
        }

        panel.Caravan.Show(town);
        TownScreenPanel.Adopt(panel.Caravan.Rows, body);
    }

    internal void FillGovernor(Town town, VBoxContainer body) => GovernorSection.Fill(panel, town, body);

    internal void FillTransformer(Town town, VBoxContainer body)
    {
        if (UndeadTransformer.CheckTown(town) is { } refusal)
        {
            body.AddChild(TownScreenPanel.Note(refusal));
            return;
        }

        panel.Transformer.Show(town, panel.Window!.Content);
        TownScreenPanel.Adopt(panel.Transformer.Row, body);
    }
}
