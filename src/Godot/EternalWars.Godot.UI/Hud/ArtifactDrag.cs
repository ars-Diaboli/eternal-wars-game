using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>An artifact being moved on the hero or exchange screen: whose, which, and whether it is the worn copy.</summary>
public sealed record ArtifactInHand(HeroId Hero, Core.Domain.Common.ArtifactId Id, bool Worn);

/// <summary>Where an artifact is dropped: a hero's paper doll (put on) or its backpack (carry).</summary>
public sealed record ArtifactPlace(HeroId Hero, bool Doll);

/// <summary>
/// Drag and drop of artifacts (ADR-162) with Godot's control drag: a worn or carried artifact's button is pressed and dragged, a label with its
/// name follows the pointer, and letting go over a paper-doll slot or a backpack button moves it there. What a drop does is the screen's: the
/// same commands as its clicks. A drop the screen would ignore (back where it came from) shows the "no drop" pointer.
/// </summary>
public static class ArtifactDrag
{
    /// <summary>Whether moving <paramref name="item"/> to <paramref name="place"/> does something: to the other hero always, else on or off.</summary>
    public static bool Accepts(ArtifactInHand item, ArtifactPlace place) => item.Hero != place.Hero || item.Worn != place.Doll;

    /// <summary>
    /// The command that moves an artifact: onto another hero's paper doll (it puts it on) or into its backpack (<see cref="GiveArtifactCommand"/>);
    /// onto the own doll (<see cref="EquipArtifactCommand"/>) or into the own backpack (<see cref="UnequipArtifactCommand"/>); none when it would
    /// stay where it is.
    /// </summary>
    public static GameCommand? MoveCommand(PlayerId player, ArtifactInHand item, ArtifactPlace place) =>
        item.Hero != place.Hero ? new GiveArtifactCommand(player, item.Hero, item.Id, place.Hero, item.Worn, Wear: place.Doll)
        : place.Doll && !item.Worn ? new EquipArtifactCommand(player, place.Hero, item.Id)
        : !place.Doll && item.Worn ? new UnequipArtifactCommand(player, place.Hero, item.Id)
        : null;

    /// <summary>Lets <paramref name="control"/> be dragged when it shows an artifact (<paramref name="item"/>, named <paramref name="name"/>), and
    /// be a drop target for <paramref name="place"/> (the "no drop" pointer where <see cref="Accepts"/> says no).</summary>
    /// <param name="dropped">Runs the move.</param>
    public static T WithArtifactDrag<T>(this T control, ArtifactInHand? item, string? name, ArtifactPlace place,
        Action<ArtifactInHand, ArtifactPlace> dropped) where T : Control
    {
        control.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ =>
            {
                if (item is null)
                {
                    return default;
                }

                control.SetDragPreview(Preview(name ?? item.Id.Value));
                return Variant.From(new ArtifactDragPayload { Item = item });
            }),
            Callable.From<Vector2, Variant, bool>((_, data) => data.Obj is ArtifactDragPayload { Item: { } held } && Accepts(held, place)),
            Callable.From<Vector2, Variant>((_, data) =>
            {
                if (data.Obj is ArtifactDragPayload { Item: { } held })
                {
                    dropped(held, place);
                }
            }));
        return control;
    }

    /// <summary>
    /// Drag and drop on a place whose content changes from one show to the next (a tile of the paper doll or the backpack, bound once): at the
    /// start of a drag <paramref name="held"/> says what the place holds now (null: nothing to drag); <paramref name="takes"/> says whether a
    /// dragged artifact may be let go here, and <paramref name="dropped"/> runs the move.
    /// </summary>
    public static T WithArtifactDrag<T>(this T control, Func<(ArtifactInHand Item, string Name)?> held, Func<ArtifactInHand, bool> takes,
        Action<ArtifactInHand> dropped) where T : Control
    {
        control.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ =>
            {
                if (held() is not { } now)
                {
                    return default;
                }

                control.SetDragPreview(Preview(Texts.Shown(now.Name)));
                return Variant.From(new ArtifactDragPayload { Item = now.Item });
            }),
            Callable.From<Vector2, Variant, bool>((_, data) => data.Obj is ArtifactDragPayload { Item: { } item } && takes(item)),
            Callable.From<Vector2, Variant>((_, data) =>
            {
                if (data.Obj is ArtifactDragPayload { Item: { } item })
                {
                    dropped(item);
                }
            }));
        return control;
    }

    /// <summary>The artifact of the drag going on, if it is one.</summary>
    public static ArtifactInHand? Dragged(Viewport viewport) =>
        viewport.GuiIsDragging() && viewport.GuiGetDragData().Obj is ArtifactDragPayload { Item: { } item } ? item : null;

    private static Control Preview(string name)
    {
        var panel = new PanelContainer { Modulate = UiTheme.DragLabel, Position = new Vector2(12, 12) }; // beside the pointer, not under it
        panel.UseOpaqueBackground(UiSpacing.Padding);
        panel.AddChild(new Label { Text = name });
        return panel;
    }
}

/// <summary>What Godot carries during an artifact drag: the artifact in hand.</summary>
internal sealed partial class ArtifactDragPayload : RefCounted
{
    public ArtifactInHand? Item { get; init; }
}
