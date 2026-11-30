using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// A part of the town screen (<see cref="TownScreenPanel"/>, ADR-223) that the screen fills itself: the top bar, the notices, the building strip,
/// the bottom bar's town buttons, or the open window. It rebuilds alone, once a frame, on the events <paramref name="subscribe"/> names, for as
/// long as <paramref name="anchor"/> is in the tree (a window's, while it is open); the whole screen rebuilds it with the rest.
/// </summary>
internal sealed class TownScreenPart(ITownSectionHost panel, Node anchor, Action<Town> show, Action<RefreshScheduler, IEventSubscriber> subscribe)
    : TownSection(panel)
{
    protected override Node Anchor => anchor;

    public override void Show(Town town) => show(town);

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) => subscribe(refresh, events);
}
