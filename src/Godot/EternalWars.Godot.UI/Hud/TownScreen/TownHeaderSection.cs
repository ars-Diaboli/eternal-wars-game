using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>The header: the town's crest, name and daily income, and the Marketplace and Thieves' Guild buttons while the town has them.</summary>
internal sealed class TownHeaderSection(ITownSectionHost panel) : TownSection(panel)
{
    public Label Title { get; } = new() { VerticalAlignment = VerticalAlignment.Center };

    public TextureRect Crest { get; } = new()
    {
        StretchMode = TextureRect.StretchModeEnum.KeepCentered,
        MouseFilter = Control.MouseFilterEnum.Pass,
        CustomMinimumSize = new Vector2(Heraldry.TitleSize, Heraldry.TitleSize),
    };

    public HBoxContainer Income { get; } = new();

    public Button Trade { get; } = new Button { Text = Texts.Key("town.header.marketplace"),
        TooltipText = Texts.Key("town.header.trade-tip") }.WithResourceIcon(ResourceType.Gold);

    public Button Guild { get; } = new Button { Text = Texts.Key("town.thieves-guild"), TooltipText = Texts.Key("town.thieves-guild.tip") }
        .WithIcon(UiIcon.ThievesGuild);

    /// <summary>Keep resource amounts visible first in the town screen's narrow bottom bar.</summary>
    internal static void ShowBarIncome(HBoxContainer income, ResourceSet amount)
    {
        income.ClearChildren(detach: true);
        var caption = new Label { Text = Texts.Key("town.screen.income"), ThemeTypeVariation = UiTheme.QuietLabel };
        var amounts = ResourceIcons.CostRow(amount, size: 20);
        var period = new Label { Text = Texts.Key("town.income-a-day") };
        income.AddChild(caption);
        income.AddChild(amounts);
        income.AddChild(period);
        foreach (var label in amounts.GetChildren().OfType<Label>().Append(caption).Append(period))
        {
            label.AddThemeFontSizeOverride("font_size", UiFonts.CaptionSize);
        }

        var daily = income.GetParent<ScrollContainer>();
        daily.TooltipText = $"{Texts.Line("town.screen.income")} {ResourceIcons.Describe(amount)} {Texts.Line("town.income-a-day")}";
        void FitIncome()
        {
            var room = daily.Size.X - amounts.GetCombinedMinimumSize().X;
            period.Visible = room >= period.GetCombinedMinimumSize().X + UiSpacing.Gap;
            caption.Visible = room >= period.GetCombinedMinimumSize().X + caption.GetCombinedMinimumSize().X + 2 * UiSpacing.Gap;
        }

        daily.Resized += FitIncome;
        caption.TreeExiting += () => daily.Resized -= FitIncome;
        FitIncome();
    }

    protected override Node Anchor => Title;

    public override void Show(Town town)
    {
        var state = State;
        Crest.Texture = Heraldry.Crest(town.TownType, Heraldry.TitleSize);
        Crest.TooltipText = Heraldry.FactionName(town.TownType.Value);
        Crest.Visible = Crest.Texture is not null;
        Title.Text = Texts.Line("town.header.title", ("town", town.Name), ("faction", town.TownType), ("player", state.CurrentPlayer.Name));
        Income.ClearChildren();
        Income.AddChild(ResourceIcons.CostRow(TownRules.DailyIncome(state, town), " " + Texts.Line("town.income-a-day")));
        Trade.Visible = town.Level(BuiltInBuildings.Marketplace) > 0;
        Guild.Visible = town.Level(BuiltInBuildings.Tavern) > 0;
    }

    /// <summary>Only the buildings, the governor and the turn change it: the screen rebuilds it then.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events)
    {
    }
}
