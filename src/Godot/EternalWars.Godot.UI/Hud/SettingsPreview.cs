using EternalWars.Godot.UI;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>A small illustrative map showing the current effective UI scale, mirrored HUD and atmosphere setting.</summary>
public partial class SettingsPreview : Control
{
    private float _effectiveScale = 1f;
    private bool _mirrored;
    private bool _atmosphere = true;

    public SettingsPreview()
    {
        CustomMinimumSize = UiSizes.Size(320, 138);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Configure(float effectiveScale, bool mirrored, bool atmosphere)
    {
        _effectiveScale = Mathf.Max(0.1f, effectiveScale);
        _mirrored = mirrored;
        _atmosphere = atmosphere;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Size.X <= 0 || Size.Y <= 0)
        {
            return;
        }

        var frame = new Rect2(Vector2.Zero, Size);
        DrawRect(frame, new Color(0.055f, 0.067f, 0.074f));
        DrawRect(frame, new Color(0.42f, 0.43f, 0.39f), filled: false, width: 1.5f);

        var inset = 7f;
        var map = new Rect2(inset, inset, Size.X - inset * 2, Size.Y - inset * 2);
        DrawRect(map, new Color(0.17f, 0.25f, 0.19f));

        var previewScale = Mathf.Max(0.1f, _effectiveScale);
        var sideWidth = Mathf.Min(44f * previewScale, map.Size.X * 0.28f);
        var bannerHeight = Mathf.Min(13f * previewScale, map.Size.Y * 0.22f);
        var bottomHeight = Mathf.Min(20f * previewScale, map.Size.Y * 0.3f);
        var left = new Rect2(map.Position.X, map.Position.Y + bannerHeight, sideWidth, map.Size.Y - bannerHeight - bottomHeight);
        var right = new Rect2(map.End.X - sideWidth, left.Position.Y, sideWidth, left.Size.Y);
        var ground = new Rect2(map.Position.X + sideWidth + 2, map.Position.Y + bannerHeight + 2,
            map.Size.X - sideWidth * 2 - 4, map.Size.Y - bannerHeight - bottomHeight - 4);

        DrawRect(ground, new Color(0.26f, 0.34f, 0.24f));
        DrawRect(new Rect2(ground.Position.X + ground.Size.X * 0.12f, ground.Position.Y + ground.Size.Y * 0.16f,
            ground.Size.X * 0.32f, ground.Size.Y * 0.24f), new Color(0.39f, 0.35f, 0.24f));
        DrawRect(new Rect2(ground.Position.X + ground.Size.X * 0.52f, ground.Position.Y + ground.Size.Y * 0.53f,
            ground.Size.X * 0.38f, ground.Size.Y * 0.27f), new Color(0.33f, 0.29f, 0.22f));
        DrawPolyline(
        [
            new Vector2(ground.Position.X + ground.Size.X * 0.08f, ground.Position.Y + ground.Size.Y * 0.7f),
            new Vector2(ground.Position.X + ground.Size.X * 0.38f, ground.Position.Y + ground.Size.Y * 0.42f),
            new Vector2(ground.Position.X + ground.Size.X * 0.61f, ground.Position.Y + ground.Size.Y * 0.49f),
            new Vector2(ground.Position.X + ground.Size.X * 0.92f, ground.Position.Y + ground.Size.Y * 0.15f),
        ], new Color(0.28f, 0.43f, 0.48f), width: 3f, antialiased: true);

        if (_atmosphere)
        {
            DrawRect(ground, new Color(0.58f, 0.66f, 0.68f, 0.12f));
            DrawLine(new Vector2(ground.Position.X, ground.Position.Y + ground.Size.Y * 0.24f),
                new Vector2(ground.End.X, ground.Position.Y + ground.Size.Y * 0.24f), new Color(0.82f, 0.87f, 0.83f, 0.32f), 4f, true);
            DrawLine(new Vector2(ground.Position.X + ground.Size.X * 0.1f, ground.End.Y - 5f),
                new Vector2(ground.End.X - ground.Size.X * 0.1f, ground.End.Y - 5f), new Color(0.87f, 0.77f, 0.57f, 0.22f), 3f, true);
        }

        DrawRect(map, new Color(0.45f, 0.46f, 0.42f), filled: false, width: 1f);
        DrawRect(new Rect2(map.Position.X, map.Position.Y, map.Size.X, bannerHeight), new Color(0.08f, 0.09f, 0.09f, 0.94f));
        DrawRect(new Rect2(map.Position.X, map.End.Y - bottomHeight, map.Size.X, bottomHeight), new Color(0.08f, 0.09f, 0.09f, 0.96f));
        DrawRect(left, new Color(0.08f, 0.09f, 0.09f, 0.96f));
        DrawRect(right, new Color(0.08f, 0.09f, 0.09f, 0.96f));

        var firstRail = _mirrored ? right : left;
        var secondRail = _mirrored ? left : right;
        var unit = Mathf.Max(2f, 4f * previewScale);
        DrawRect(new Rect2(firstRail.Position.X + unit, firstRail.Position.Y + unit, firstRail.Size.X - unit * 2, unit), new Color(0.62f, 0.58f, 0.45f));
        DrawRect(new Rect2(secondRail.Position.X + unit, secondRail.Position.Y + unit * 2, secondRail.Size.X - unit * 2, unit), new Color(0.42f, 0.55f, 0.38f));
        DrawRect(new Rect2(ground.Position.X + ground.Size.X * 0.46f, ground.Position.Y + ground.Size.Y * 0.4f, unit * 1.5f, unit * 1.5f), new Color(0.75f, 0.62f, 0.34f));
    }
}