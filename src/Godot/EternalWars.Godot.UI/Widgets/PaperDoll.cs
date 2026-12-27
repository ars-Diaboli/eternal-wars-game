using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Heroes;
using Godot;
using EternalWars.Godot.Shared.Art;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>A place on the paper doll: the slot's kind and which of its places (the second ring, the third misc).</summary>
public sealed record DollPlace(ArtifactSlot Slot, int Index);

/// <summary>
/// The paper doll (ADR-701, ADR-704): a painted Might or Magic figure with the thirteen <see cref="ArtifactTile"/>s placed on it: the head above, the neck
/// and cloak at the shoulders, the weapon and shield at the hands, the body on the chest, the rings at the hips, the boots at the feet, and the
/// four misc places on its left (ADR-461). The tiles stay from one
/// <see cref="Show"/> to the next, each on its own place, so a screen binds their clicks once (<see cref="Places"/>, <see cref="PlaceOf"/>);
/// what they do is the screen's.
/// </summary>
public partial class PaperDoll : Control
{
    private static readonly (ArtifactSlot Slot, int Index, float X, float Y)[] Layout =
    [
        (ArtifactSlot.Head, 0, 1.5f, 0f),
        (ArtifactSlot.Neck, 0, 0f, 0.75f),
        (ArtifactSlot.Cloak, 0, 3f, 0.75f),
        (ArtifactSlot.Body, 0, 1.5f, 1f),
        (ArtifactSlot.Weapon, 0, 0f, 1.95f),
        (ArtifactSlot.Shield, 0, 3f, 1.95f),
        (ArtifactSlot.Ring, 0, 0f, 3.15f),
        (ArtifactSlot.Ring, 1, 3f, 3.15f),
        (ArtifactSlot.Boots, 0, 1.5f, 4.05f),
    ];

    private readonly int _tile;
    private float _unit;
    internal GridContainer MiscSlots { get; } = new() { Columns = 1, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
    private readonly List<(DollPlace Place, ArtifactTile Tile)> _places = [];
    private readonly List<(ArtifactTile Tile, float X, float Y)> _figureTiles = [];
    // Estimated landmarks measured down from the top of each costume, in texture coordinates.
    private readonly record struct Costume(string Name, float Inseam = 0, float Knee = 0, float Split = 0, float FootInset = 0);
    private Costume _costume;
    private Texture2D? _silhouette;
    private Func<DollPlace, DropMark>? _mark;

    /// <param name="tile">A tile's side in pixels.</param>
    public PaperDoll(int tile = ArtifactTile.DefaultSize)
    {
        _tile = tile;
        _unit = tile is ArtifactTile.CompactSize or ArtifactTile.CompactHeroSize ? tile + UiSpacing.Row : tile * 1.15f;
        MouseFilter = MouseFilterEnum.Pass;
        CustomMinimumSize = new Vector2(3 * _unit + tile, 4.05f * _unit + tile);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        MiscSlots.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        MiscSlots.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        for (var i = 0; i < 4; i++)
        {
            var misc = new ArtifactTile(tile) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            MiscSlots.AddChild(misc);
            _places.Add((new DollPlace(ArtifactSlot.Misc, i), misc));
        }

        foreach (var (slot, index, x, y) in Layout)
        {
            var tileControl = new ArtifactTile(tile) { Position = new Vector2(x * _unit, y * _unit), Size = new Vector2(tile, tile) };
            AddChild(tileControl);
            _figureTiles.Add((tileControl, x, y));
            _places.Add((new DollPlace(slot, index), tileControl));
        }
    }

    /// <summary>The thirteen places and their tiles: the misc column, then down the figure.</summary>
    public IReadOnlyList<(DollPlace Place, ArtifactTile Tile)> Places => _places;

    /// <summary>The tiles in focus order: the misc column, then down the figure.</summary>
    public IReadOnlyList<ArtifactTile> Tiles => [.. _places.Select(p => p.Tile)];

    /// <summary>The place of <paramref name="tile"/>.</summary>
    public DollPlace PlaceOf(ArtifactTile tile) => _places.First(p => p.Tile == tile).Place;

    private float _actionWidth;
    private const int HeroInset = UiSpacing.Gap + UiSpacing.Cell;
    private VBoxContainer? _heroActions;
    private float FigureLeft
    {
        get
        {
            var space = Size.X - 3 * _unit - _tile;
            // In a narrow panel use the spare left margin to keep the robe clear of the relic name.
            var clearance = _actionWidth + (4.05f * _unit + _tile) * 0.2f;
            // The hero’s left equipment column can use the space beneath the offensive machine.
            var minimum = _heroActions is null ? 0f : Mathf.Min(0f, space);
            var left = Mathf.Max(minimum, space / 2 - Mathf.Max(0, clearance - Size.X / 2));
            return _heroActions is null ? left : left - HeroInset;
        }
    }

    /// <summary>Keep the book above the cloak and the actions below the right ring.</summary>
    internal void PlaceActions(Button spellBook, VBoxContainer actions, bool exchange)
    {
        AddChild(spellBook);
        AddChild(actions);
        _actionWidth = actions.GetCombinedMinimumSize().X;
        actions.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        actions.GrowHorizontal = GrowDirection.Begin;
        actions.GrowVertical = GrowDirection.Begin;
        actions.MinimumSizeChanged += actions.ResetSize;
        spellBook.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        if (!exchange)
        {
            _heroActions = actions;
            spellBook.Position += Vector2.Left * HeroInset;
            actions.Resized += FitFigure;
        }
    }

    /// <summary>Use the space beside the bottom accessory without taking a row from the figure.</summary>
    internal void PlaceRelic(VBoxContainer relic)
    {
        AddChild(relic);
        relic.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        relic.Position += Vector2.Left * (_tile + UiSpacing.Cell);
        relic.GrowVertical = GrowDirection.Begin;
        relic.MinimumSizeChanged += relic.ResetSize;
    }

    private void FitFigure()
    {
        // Keep the costume proportional and the tiles at backpack size, even when relic actions take a row.
        var availableWidth = Size.X + (_heroActions is null ? 0 : _tile);
        _unit = Mathf.Min((availableWidth - _tile) / 3, (Size.Y - _tile) / 4.05f);
        // Lower both side columns together, leaving room for Take off all.
        var offset = _heroActions is null ? 0f : Mathf.Clamp(
            Size.Y - _heroActions.Size.Y - UiSpacing.Cell - (3.15f * _unit + _tile), 0f, _tile / 2f);
        foreach (var (tile, x, y) in _figureTiles)
        {
            var top = y * _unit + (x == 1.5f ? 0f : offset);
            if (y == 0.75f)
            {
                top = Mathf.Max(top, _tile + (FigureLeft < 0 ? UiFonts.CompactBodySize * 2 : UiSpacing.Cell));
            }

            // Close one third of the empty gap toward the weapon and shield row.
            if (_heroActions is not null && x != 1.5f)
            {
                var distance = 1.95f * _unit + offset - top;
                top += Mathf.Sign(distance) * Mathf.Max(0f, Mathf.Abs(distance) - _tile) / 3f;
                top -= UiSpacing.Gap;
            }

            tile.Position = new Vector2(FigureLeft + x * _unit, top);
        }

        QueueRedraw();
    }

    /// <summary>The tile of <paramref name="place"/>.</summary>
    public ArtifactTile TileAt(DollPlace place) => _places.First(p => p.Place == place).Tile;

    /// <summary>
    /// Shows what <paramref name="hero"/> wears: each place its artifact, or the relic that blocks it, or empty. <paramref name="details"/> gives an
    /// artifact's tooltip lines after its name (what it gives, its relic or set).
    /// </summary>
    public void Show(Core.Domain.Game.GameState state, Hero hero, Func<ArtifactDefinition, string>? details = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ShowFigure(hero.Class, state.HeroRoster.FigureOf(hero));
        foreach (var (place, tile) in _places)
        {
            var worn = hero.Artifacts.Worn(place.Slot);
            var blocked = hero.Artifacts.AllBlocked.Where(b => b.Slot == place.Slot).Select(b => b.Relic).ToList();
            var artifact = place.Index < worn.Count ? state.Artifacts.Get(worn[place.Index]) : null;
            var held = artifact is null && place.Index - worn.Count < blocked.Count ? state.Artifacts.Get(blocked[place.Index - worn.Count]) : null;
            tile.Show(artifact, place.Slot, artifact is null || details is null ? null : () => details(artifact), held);
        }

        Mark(_mark);
    }

    private void ShowFigure(HeroClass heroClass, HeroFigure? figure)
    {
        Costume costume = (heroClass, figure) switch
        {
            (HeroClass.Mage, HeroFigure.Female) => new("doll_magic_female", 0.48f, 0.67f),
            (HeroClass.Mage, _) => new("doll_magic_male", 0.49f, 0.69f),
            (_, HeroFigure.Female) => new("doll_might_female", 0.48f, 0.645f, 0.56f, 0.08f),
            _ => new("doll_might_male", 0.49f, 0.655f, 0.59f, 0.105f),
        };
        if (costume.Name != _costume.Name)
        {
            _silhouette = LoadFigure(costume.Name);
            _costume = _silhouette is null ? new Costume(costume.Name) : costume;
            _silhouette ??= LoadFigure("doll");
            QueueRedraw();
        }
    }

    private static Texture2D? LoadFigure(string name) =>
        IconLibrary.Path(name) is { } path && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;

    /// <summary>Marks each place while an artifact is moved (null: none marked), again after each <see cref="Show"/> until the next mark.</summary>
    public void Mark(Func<DollPlace, DropMark>? mark)
    {
        if ((_mark is null) != (mark is null))
        {
            QueueRedraw();
        }

        _mark = mark;
        foreach (var (place, tile) in _places)
        {
            tile.Mark(mark?.Invoke(place) ?? DropMark.None);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            FitFigure();
        }

        if (what == NotificationThemeChanged)
        {
            QueueRedraw(); // the figure's colours follow the high contrast
        }
    }

    public override void _Draw()
    {
        var left = FigureLeft;
        var centre = left + 1.5f * _unit + _tile / 2f;
        if (_silhouette is not null)
        {
            var height = 4.05f * _unit + _tile;
            var width = height * _silhouette.GetWidth() / Math.Max(1, _silhouette.GetHeight());
            var opacity = _mark is not null ? 0.35f : UiTheme.HighContrast ? 0.55f : 0.8f;
            DrawCostume(_silhouette, new Rect2(centre - width / 2, 0, width, height), new Color(Colors.White, opacity));
            return;
        }

        // A plain standing figure behind the tiles: the rim's grey a little larger, then the dark body over it.
        var u = _unit;
        foreach (var (grow, colour) in new[] { (2f, UiTheme.RimDim), (0f, UiTheme.HighContrast ? new Color(0.2f, 0.2f, 0.22f) : new Color(0.13f, 0.135f, 0.15f)) })
        {
            DrawCircle(new Vector2(centre, _tile * 0.5f), _tile * 0.62f + grow, colour);
            DrawLine(new Vector2(centre, _tile), new Vector2(centre, 1.3f * u), colour, _tile * 0.35f + 2 * grow); // the neck
            DrawColoredPolygon(
            [
                new Vector2(centre - 1.05f * u - grow, 1.2f * u - grow), new Vector2(centre + 1.05f * u + grow, 1.2f * u - grow),
                new Vector2(centre + 0.6f * u + grow, 3.2f * u + grow), new Vector2(centre - 0.6f * u - grow, 3.2f * u + grow),
            ], colour);
            var arm = 0.32f * u + 2 * grow;
            DrawLine(new Vector2(centre - 0.95f * u, 1.3f * u), new Vector2(left + _tile / 2f, 1.95f * u + _tile / 2f), colour, arm);
            DrawLine(new Vector2(centre + 0.95f * u, 1.3f * u), new Vector2(left + 3 * u + _tile / 2f, 1.95f * u + _tile / 2f), colour, arm);
            var leg = 0.38f * u + 2 * grow;
            DrawLine(new Vector2(centre - 0.35f * u, 3.1f * u), new Vector2(centre - 0.3f * u, 4.05f * u + _tile * 0.8f), colour, leg);
            DrawLine(new Vector2(centre + 0.35f * u, 3.1f * u), new Vector2(centre + 0.3f * u, 4.05f * u + _tile * 0.8f), colour, leg);
        }
    }

    private void DrawCostume(Texture2D texture, Rect2 bounds, Color colour)
    {
        if (_costume.Knee == 0)
        {
            DrawTextureRect(texture, bounds, tile: false, colour);
            return;
        }

        // Match adult inseam and knee heights, allowing for headgear. Leave the head and
        // soles fixed. The plate figures also draw the legs inward below the skirt.
        var plate = _costume.FootInset > 0;
        var hip = plate ? 0.53f : 0.54f;
        var knee = plate ? 0.715f : 0.73f;
        var split = plate ? _costume.Split : _costume.Inseam;
        var splitY = Mathf.Lerp(hip, knee, Mathf.InverseLerp(_costume.Inseam, _costume.Knee, split));
        const float collar = 0.14f;
        DrawBand(0, collar, 0, collar);
        DrawBand(collar, _costume.Inseam, collar, hip);
        if (plate)
        {
            DrawBand(_costume.Inseam, split, hip, splitY);
        }

        DrawBand(split, _costume.Knee, splitY, knee);
        DrawBand(_costume.Knee, 0.9f, knee, 0.91f);
        DrawBand(0.9f, 1, 0.91f, 1);

        void DrawBand(float top, float bottom, float y, float end)
        {
            if (!plate || bottom <= split)
            {
                var size = texture.GetSize();
                DrawTextureRectRegion(texture,
                    new Rect2(bounds.Position.X, bounds.Position.Y + y * bounds.Size.Y, bounds.Size.X, (end - y) * bounds.Size.Y),
                    new Rect2(0, top * size.Y, size.X, (bottom - top) * size.Y), colour);
                return;
            }

            for (var side = 0; side < 2; side++)
            {
                var x = side * 0.5f;
                var inset = side == 0 ? _costume.FootInset : -_costume.FootInset;
                var a = x + inset * Mathf.InverseLerp(splitY, 1, y);
                var b = x + inset * Mathf.InverseLerp(splitY, 1, end);
                Vector2[] uv = [new(x, top), new(x + 0.5f, top), new(x + 0.5f, bottom), new(x, bottom)];
                Vector2[] points = [new(a, y), new(a + 0.5f, y), new(b + 0.5f, end), new(b, end)];
                for (var i = 0; i < points.Length; i++)
                {
                    points[i] = bounds.Position + points[i] * bounds.Size;
                }

                DrawColoredPolygon(points, colour, uv, texture);
            }
        }
    }
}
