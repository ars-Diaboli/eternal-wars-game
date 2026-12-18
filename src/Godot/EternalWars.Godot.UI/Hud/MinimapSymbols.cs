using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Separate from the moving camera outline so panning keeps the same drawing commands and clusters.</summary>
internal sealed partial class MinimapSymbols : Control
{
    private static readonly Color Ink = new("16171c");
    private static readonly Color Ivory = new("fff1c8");
    private static readonly Color Gold = new("ffdb59");
    private static readonly Color Danger = new("a02e24");
    private static readonly Dictionary<ResourceType, Texture2D> FadedIcons = [];

    // The full symbol, including its keyline, fits a 24 px square centred at the origin.
    private static readonly Vector2[] Keep =
    [
        new(-9, 8), new(-9, -8), new(-5, -8), new(-5, -4), new(-2, -4), new(-2, -8),
        new(2, -8), new(2, -4), new(5, -4), new(5, -8), new(9, -8), new(9, 8),
    ];
    private static readonly Vector2[] KeepOutline = [.. Keep, Keep[0]];
    private static readonly Vector2[] Pennant = [new(-6, -8), new(0, -8), new(9, -4), new(0, 0), new(-6, 0)];
    private static readonly Vector2[] PennantOutline = [.. Pennant, Pennant[0]];
    private static readonly Vector2[] Shield = [new(0, -10), new(9, -6), new(8, 3), new(0, 10), new(-8, 3), new(-9, -6)];
    private static readonly Vector2[] ShieldOutline = [.. Shield, Shield[0]];
    private static readonly Vector2[] Steps = [new(-7, 5), new(-3, 5), new(-3, 1), new(1, 1), new(1, -3), new(5, -3), new(5, -7)];
    private IReadOnlyList<MinimapCluster> _clusters = [];
    private GameState _state = null!;

    public void Bind(GameState state)
    {
        _state = state;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Linear;
    }

    public void ShowMarkers(IReadOnlyList<MinimapPictogram> pictograms, IReadOnlyCollection<HeroId> selected, float cellPixels, Vector2 size)
    {
        Size = size;
        _clusters = MinimapClusters.Arrange(pictograms, selected, cellPixels, size.X, size.Y);
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var cluster in _clusters)
        {
            var centre = new Vector2(cluster.X, cluster.Y);
            var scale = Vector2.One * (cluster.Side / 24f);
            DrawSetTransform(centre, 0, scale);
            if (cluster.Selected)
            {
                Medallion(Gold);
                DrawSetTransform(centre, 0, scale * 0.73f);
            }

            Symbol(cluster.Leader);
            if (cluster.Count > 1)
            {
                // A corner badge avoids unreadably small count text on the largest maps.
                DrawSetTransform(centre, 0, scale);
                var at = new Vector2(6.5f, 6.5f);
                DrawCircle(at, 5.3f, Ink, antialiased: true);
                var light = Tint(Ivory, cluster.Leader.Remembered);
                DrawLine(at - (Vector2.Right * 3.5f), at + (Vector2.Right * 3.5f), light, 2.2f, true);
                DrawLine(at - (Vector2.Down * 3.5f), at + (Vector2.Down * 3.5f), light, 2.2f, true);
            }
        }
    }

    private void Symbol(MinimapPictogram mark)
    {
        var old = mark.Remembered;
        var player = Tint(mark.Owner is { } owner ? Palette.ForPlayer(_state, owner) : Ivory.Darkened(0.13f), old);
        var light = Tint(Ivory, old);
        switch (mark.Kind)
        {
            case MinimapPictogramKind.Town:
                DrawPolyline(KeepOutline, Ink, 5, true);
                DrawColoredPolygon(Keep, player);
                DrawPolyline(KeepOutline, light, 1.7f, true);
                DrawCircle(new Vector2(0, 4), 3, Ink, antialiased: true);
                DrawRect(new Rect2(-3, 4, 6, 5), Ink);
                break;
            case MinimapPictogramKind.Hero:
                Flag(player);
                break;
            case MinimapPictogramKind.Mine:
                Mine(mark, player);
                break;
            case MinimapPictogramKind.Guard:
                DrawPolyline(ShieldOutline, Ink, 3.5f, true);
                DrawColoredPolygon(Shield, Tint(Danger, old));
                DrawPolyline(ShieldOutline, Tint(new Color("ffac73"), old), 1.5f, true);
                Swords(light);
                break;
            case MinimapPictogramKind.Portal:
                Medallion(Tint(new Color("cf9cff"), old));
                DrawArc(Vector2.Zero, 5.6f, 0, Mathf.Pi * 1.6f, 21, Tint(new Color("e1cdff"), old), 2.6f, true);
                DrawCircle(Vector2.Zero, 2.1f, light, antialiased: true);
                break;
            case MinimapPictogramKind.Underground:
                Medallion(Tint(new Color("50e5d7"), old));
                DrawPolyline(Steps, light, 2.7f, true);
                break;
        }
    }

    private void Flag(Color player)
    {
        var pole = new Vector2(-6, -9);
        var foot = new Vector2(-6, 9);
        DrawLine(pole, foot, Ink, 5, true);
        DrawPolyline(PennantOutline, Ink, 4, true);
        DrawColoredPolygon(Pennant, player);
        DrawPolyline(PennantOutline, Ivory, 1.6f, true);
        DrawLine(pole, foot, Ivory, 1.9f, true);
    }

    private void Medallion(Color border)
    {
        DrawCircle(Vector2.Zero, 11.8f, Ink, antialiased: true);
        DrawCircle(Vector2.Zero, 10.5f, border, antialiased: true);
        DrawCircle(Vector2.Zero, 8.2f, Ink, antialiased: true);
    }

    private void Mine(MinimapPictogram mark, Color player)
    {
        Medallion(player);
        if (mark.Resource is { } resource && ResourceIcon(resource, mark.Remembered) is { } icon)
        {
            DrawTextureRect(icon, new Rect2(-7.5f, -7.5f, 15, 15), false, new Color(1.3f, 1.3f, 1.3f));
        }
        else
        {
            DrawLine(new Vector2(-5, 5), new Vector2(4, -4), Ivory, 2.6f, true);
            DrawArc(new Vector2(-3, 3), 9, -1.65f, 0, 10, Ivory, 2.6f, true);
        }

        if (mark.Guarded)
        {
            var at = new Vector2(-5.6f, 5.6f);
            DrawCircle(at, 6.3f, Ink, antialiased: true);
            DrawCircle(at, 5.2f, Tint(Danger, mark.Remembered), antialiased: true);
            Swords(Tint(Ivory, mark.Remembered), at, 0.55f);
        }
    }

    private void Swords(Color light, Vector2 at = default, float scale = 1)
    {
        for (var sign = -1; sign <= 1; sign += 2)
        {
            var diagonal = new Vector2(sign, 1) * scale;
            var across = new Vector2(-sign, 1) * scale;
            var hilt = at + (diagonal * 2.6f);
            DrawLine(at - (diagonal * 5), at + (diagonal * 5), light, 2.5f * scale, true);
            DrawLine(hilt - (across * 1.8f), hilt + (across * 1.8f), light, 2 * scale, true);
        }
    }

    private static Color Tint(Color colour, bool remembered) =>
        remembered ? colour.Lerp(new Color(0.52f, 0.54f, 0.57f), 0.6f) : colour;

    private static Texture2D? ResourceIcon(ResourceType resource, bool remembered)
    {
        var icon = ResourceIcons.Get(resource, 16);
        if (!remembered || icon is null)
        {
            return icon;
        }

        if (!FadedIcons.TryGetValue(resource, out var faded))
        {
            using var image = icon.GetImage();
            image.AdjustBcs(0.7f, 1, 0.3f);
            faded = ImageTexture.CreateFromImage(image);
            FadedIcons[resource] = faded;
        }

        return faded;
    }
}
