using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Widgets;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// A map dwelling (ADR-054): inspect stock, then use the town quantity controls to recruit directly into the
/// visiting hero's army at that hero's price. Closes with Escape or Close, and when
/// the hero leaves.
/// </summary>
public partial class DwellingPanel : PanelContainer
{
    private readonly Label _title = new();
    private readonly VBoxContainer _offer = new();
    private readonly Label _status = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) };
    private GameSession _session = null!;
    private MapObjectId? _dwelling;

    public event Action? Closed;

    public MapObjectId? CurrentDwelling => Visible ? _dwelling : null;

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
        box.AddChild(_offer);
        box.AddChild(_status);
        Visible = false;

        // One refresh at the end of the frame for a burst (a hero's step publishes several events): ADR-469's guardrail.
        new RefreshScheduler(this, Refresh)
            .On<DwellingRecruited>(session.Events)
            .On<DwellingCreaturesGrew>(session.Events)
            .On<ObjectOwnerChanged>(session.Events, e => e.Kind == MapObjectKind.Dwelling)
            .On<ResourcesChanged>(session.Events)
            .On<HeroMoved>(session.Events)
            .On<ArmyChanged>(session.Events)
            .On<TurnStarted>(session.Events);
    }

    /// <summary>Shows a dwelling an own hero of the player whose turn it is stands at.</summary>
    public void Open(MapObjectId dwelling)
    {
        _dwelling = dwelling;
        _status.Text = "";
        Refresh();
    }

    public void Close()
    {
        var wasOpen = _dwelling is not null;
        _dwelling = null;
        Visible = false;
        if (wasOpen)
        {
            Closed?.Invoke();
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && !ConfirmDialog.AnyOpen && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Refresh()
    {
        var state = _session.State;
        if (_dwelling is not { } id || state.FindObject(id) is not CreatureDwelling dwelling
            || state.HeroAt(dwelling.VisitPosition) is not { } hero || hero.Owner != state.CurrentPlayer.Id || state.PendingDecision is not null)
        {
            if (_dwelling is not null)
            {
                Close();
            }

            return;
        }

        Visible = true;
        var offer = RecruitmentOffer.AtDwelling(state, dwelling, hero);
        var creature = offer.Creature;
        var player = hero.Owner;
        _title.Text = Texts.Line("dwelling.title", ("name", creature.Name));
        _title.ThemeTypeVariation = UiTheme.TitleLabel;
        _offer.ClearChildren(detach: true);
        var row = new HBoxContainer();
        var face = RecruitControls.Slot(creature, offer.Available, 96);
        face.CustomMinimumSize = UiSizes.Square(96);
        face.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        face.WithInfo(detailed => InfoSheets.Creature(state, creature.Id, detailed));
        row.AddChild(face);
        var details = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        details.AddChild(new Label { Text = RecruitControls.Stock(offer), TooltipText = Texts.Line("recruit.forecast") });
        details.AddChild(new Label { Text = Texts.Line("recruit.into", ("destination", hero.Name)) });
        details.AddChild(new Label { Text = Texts.Key("recruit.now") });
        var price = new HBoxContainer();
        price.AddChild(new Label { Text = Texts.Key("recruit.each"), ThemeTypeVariation = UiTheme.QuietLabel });
        price.AddChild(new CostLabel(offer.Each, state.CurrentPlayer.Resources));
        details.AddChild(price);
        row.AddChild(details);
        _offer.AddChild(row);
        _offer.AddChild(new Label
        {
            Text = dwelling.Owner == player ? Texts.Key("dwelling.owned") : Texts.Key("dwelling.neutral"),
            ThemeTypeVariation = UiTheme.QuietLabel,
        });

        var refusal = offer.Available == 0 ? Texts.Line("recruit.empty")
            : !hero.Army.CanAccept(creature.Id) ? Texts.Line("recruit.hero.full", ("hero", hero.Name)) : null;
        var recruit = new Button { Text = Texts.Line("recruit.title", ("name", creature.Name)), Disabled = refusal is not null };
        face.Disabled = recruit.Disabled;
        void Choose()
        {
            var request = RecruitControls.Quantity(state, offer, recruit.Text, Texts.Key("recruit.hire"), hero.Name, Texts.Line("recruit.now"));
            SliderDialog.Open(this, request, count =>
            {
                var result = _session.Execute(new RecruitAtDwellingCommand(player, id, count));
                _status.Text = result.IsAccepted ? "" : Texts.Line("recruit.refused", ("reason", result.Error));
                _status.Visible = !result.IsAccepted;
            });
        }

        recruit.Pressed += Choose;
        face.Pressed += Choose;
        _offer.AddChild(recruit);
        _status.Text = refusal ?? "";
        _status.Visible = refusal is not null;
        _status.AddThemeColorOverride("font_color", UiTheme.TextRefusal);
    }
}
