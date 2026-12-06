using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// A map dwelling (ADR-054) visited by an own hero: the creatures waiting and what they cost this hero (its Stewardship counts),
/// with buttons to recruit one, a week's worth, or all it can pay into the hero's army. Closes with Escape or "Close", and when
/// the hero leaves.
/// </summary>
public partial class DwellingPanel : PanelContainer
{
    private readonly Label _title = new();
    private readonly Label _info = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) };
    private readonly HBoxContainer _price = new();
    private readonly HBoxContainer _buttons = new();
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
        box.AddChild(_info);
        box.AddChild(_price);
        box.AddChild(_buttons);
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
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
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
        var creature = state.Creatures.Get(dwelling.Creature);
        var available = dwelling.Available ?? 0;
        var each = StewardshipRules.DiscountCreatures(creature.Cost, hero.SkillLevelOf(BuiltInSkills.Stewardship));
        _title.Text = $"{creature.Name} dwelling";
        _info.Text = $"{available} waiting, {creature.GrowthText} more every week. "
                     + (dwelling.Owner == hero.Owner ? "Yours: towns with a caravan can hire from it." : "Not yours yet.");
        _price.ClearChildren();

        _price.AddChild(ResourceIcons.CostLine($"Each for {hero.Name}:", each));

        _buttons.ClearChildren();

        var affordable = TownRules.MaxAffordable(state.CurrentPlayer.Resources, each, available);
        foreach (var (label, count) in new[] { ("1", 1), ($"week ({creature.GrowthIn(state.Date)})", creature.GrowthIn(state.Date)), ($"max ({affordable})", affordable) }
                     .Select(o => (o.Item1, Math.Min(o.Item2, available))).DistinctBy(o => o.Item2))
        {
            var button = new Button { Text = $"Recruit {label}", Disabled = count < 1 || count > affordable || !hero.Army.CanAccept(creature.Id) };
            if (count > 0)
            {
                button.WithCost(each * count);
            }

            var number = count;
            button.Pressed += () =>
            {
                var result = _session.Execute(new RecruitAtDwellingCommand(state.CurrentPlayer.Id, id, number));
                _status.Text = result.IsAccepted ? "" : $"Refused: {result.Error}";
            };
            _buttons.AddChild(button);
        }
    }
}
