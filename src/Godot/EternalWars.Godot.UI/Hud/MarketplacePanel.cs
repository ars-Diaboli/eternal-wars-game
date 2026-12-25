using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Trade at the player's towns or at the fixed rate of a map market until the visitor leaves.</summary>
public partial class MarketplacePanel : PanelContainer
{
    private readonly Label _title = new();
    private readonly Label _info = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) };
    private readonly VBoxContainer _rows = new();
    private readonly MarketplaceView _market = new();
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) };
    private GameSession _session = null!;
    private bool _isOpen;
    private MapObjectId? _mapMarketplace;

    public event Action? Closed;

    public bool IsOpen => Visible && _isOpen;

    public void Bind(GameSession session)
    {
        _session = session;
        this.CenterAsScreen();
        var box = new VBoxContainer();
        AddChild(box);
        var header = new HBoxContainer();
        box.AddChild(header);
        header.AddChild(_title);
        header.AddCloseButton(Close);
        box.AddChild(_info);
        box.AddChild(_rows);
        box.AddChild(_status);
        Visible = false;

        // One refresh at the end of the frame for a burst (a hero's step publishes several events): ADR-469's guardrail.
        new RefreshScheduler(this, Refresh)
            .On<ResourcesChanged>(session.Events)
            .On<HeroMoved>(session.Events)
            .On<TownBuilt>(session.Events)
            .On<ObjectOwnerChanged>(session.Events, e => e.Kind == MapObjectKind.Town)
            .On<GovernorChanged>(session.Events)
            .On<TurnStarted>(session.Events)
            .On<DecisionRequested>(session.Events);
    }

    /// <summary>The player has a town with a marketplace, so the HUD may offer the trading screen.</summary>
    public static bool CanOpenFromTowns(GameState state) => MarketplaceRules.CanTrade(state, state.CurrentPlayer.Id);

    /// <summary>Opens trading with the player's marketplace towns, or with the map marketplace given.</summary>
    public void Open(MapObjectId? mapMarketplace = null)
    {
        _isOpen = true;
        _mapMarketplace = mapMarketplace;
        _status.Text = "";
        Refresh();
    }

    public void Close()
    {
        var wasOpen = _isOpen;
        _isOpen = false;
        _mapMarketplace = null;
        Visible = false;
        if (wasOpen)
        {
            Closed?.Invoke();
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Refresh()
    {
        // Another person's command of a simultaneous day: its battle and question are theirs, this screen keeps the one it shows (ADR-366).
        if (!_session.InShownTurn)
        {
            return;
        }

        if (!_isOpen)
        {
            return;
        }

        var state = _session.State;
        var player = state.CurrentPlayer;
        if (state.PendingDecision is not null || !player.IsHuman || !CanTrade(state, player.Id))
        {
            Close();
            return;
        }

        Visible = true;
        _title.Text = _mapMarketplace is null ? Texts.Key("hud.marketplace.title") : Texts.Key("hud.marketplace.map-title");
        var gold = ResourceAmountText.Short(ResourceType.Gold, player.Resources.Gold);
        _info.Text = _mapMarketplace is null
            ? Texts.Line("hud.marketplace.own-rates", ("player", player.Name), ("gold", gold))
            : Texts.Line("hud.marketplace.fixed-rates", ("towns", MarketplaceRules.MapMarketplaceTowns), ("player", player.Name), ("gold", gold));

        _rows.ClearChildren();
        _market.Fill(_rows, state, _mapMarketplace, command =>
        {
            var result = _session.Execute(command);
            _status.Text = result.IsAccepted ? Texts.Line("market.done") : result.Error ?? "";
        }, Refresh);
    }

    private bool CanTrade(GameState state, PlayerId player) =>
        _mapMarketplace is { } id
            ? state.FindObject(id) is Marketplace market && state.HeroAt(market.VisitPosition) is { } hero && hero.Owner == player
            : MarketplaceRules.CanTrade(state, player);
}
