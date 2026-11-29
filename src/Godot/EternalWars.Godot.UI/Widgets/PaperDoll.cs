using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Heroes;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>A place on the paper doll: the slot's kind and which of its places (the second ring, the third misc).</summary>
public sealed record DollPlace(ArtifactSlot Slot, int Index);

/// <summary>
/// The paper doll (ADR-407, HXS-7): a dark, neutral silhouette with the twelve <see cref="ArtifactTile"/>s placed on it: the head above, the neck
/// and cloak at the shoulders, the weapon and shield at the hands, the body on the chest, the rings at the hips, the boots at the feet and the
/// three misc places in a row below. The silhouette is the painted figure <c>doll.png</c>, drawn in code where the file is missing. The tiles stay from one
/// <see cref="Show"/> to the next, each on its own place, so a screen binds their clicks once (<see cref="Places"/>, <see cref="PlaceOf"/>);
/// what they do is the screen's.
/// </summary>
public partial class PaperDoll : Control
{
    /// <summary>Each place's position, in tiles and the gap after one: the figure stands in the middle column.</summary>
    private static readonly (ArtifactSlot Slot, int Index, float X, float Y)[] Layout =
    [
        (ArtifactSlot.Head, 0, 1.5f, 0f),
        (ArtifactSlot.Neck, 0, 0f, 0.75f),
        (ArtifactSlot.Cloak, 0, 3f, 0.75f),
        (ArtifactSlot.Body, 0, 1.5f, 1.6f),
        (ArtifactSlot.Weapon, 0, 0f, 1.95f),
        (ArtifactSlot.Shield, 0, 3f, 1.95f),
        (ArtifactSlot.Ring, 0, 0f, 3.15f),
        (ArtifactSlot.Ring, 1, 3f, 3.15f),
        (ArtifactSlot.Boots, 0, 1.5f, 4.05f),
        (ArtifactSlot.Misc, 0, 0.5f, 5.3f),
        (ArtifactSlot.Misc, 1, 1.5f, 5.3f),
        (ArtifactSlot.Misc, 2, 2.5f, 5.3f),
    ];

    private const string Silhouette = "res://shared/textures/ui/artifacts/doll.png";

    private readonly int _tile;
    private readonly float _unit;
    private readonly List<(DollPlace Place, ArtifactTile Tile)> _places = [];
    private readonly Texture2D? _silhouette;
    private Func<DollPlace, DropMark>? _mark;

    /// <param name="tile">A tile's side in pixels; the doll is about four tiles wide and six and a half high.</param>
    public PaperDoll(int tile = ArtifactTile.DefaultSize)
    {
        _tile = tile;
        _unit = tile * 1.15f;
        MouseFilter = MouseFilterEnum.Pass;
        CustomMinimumSize = new Vector2(3 * _unit + tile, 5.3f * _unit + tile);
        _silhouette = ResourceLoader.Exists(Silhouette) ? GD.Load<Texture2D>(Silhouette) : null;
        foreach (var (slot, index, x, y) in Layout)
        {
            var tileControl = new ArtifactTile(tile) { Position = new Vector2(x * _unit, y * _unit), Size = new Vector2(tile, tile) };
            AddChild(tileControl);
            _places.Add((new DollPlace(slot, index), tileControl));
        }
    }

    /// <summary>The twelve places and their tiles, in paper-doll order.</summary>
    public IReadOnlyList<(DollPlace Place, ArtifactTile Tile)> Places => _places;

    /// <summary>The tiles in focus order: down the figure, then the misc row.</summary>
    public IReadOnlyList<ArtifactTile> Tiles => [.. _places.Select(p => p.Tile)];

    /// <summary>The place of <paramref name="tile"/>.</summary>
    public DollPlace PlaceOf(ArtifactTile tile) => _places.First(p => p.Tile == tile).Place;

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
        foreach (var (place, tile) in _places)
        {
            var worn = hero.Artifacts.Worn(place.Slot);
            var blocked = hero.Artifacts.AllBlocked.Where(b => b.Slot == place.Slot).Select(b => b.Relic).ToList();
            var artifact = place.Index < worn.Count ? state.Artifacts.Get(worn[place.Index]) : null;
            var held = artifact is null && place.Index - worn.Count < blocked.Count ? state.Artifacts.Get(blocked[place.Index - worn.Count]) : null;
            tile.Show(artifact, place.Slot, artifact is null ? "" : details?.Invoke(artifact) ?? "", held);
        }

        Mark(_mark);
    }

    /// <summary>Marks each place while an artifact is moved (null: none marked), again after each <see cref="Show"/> until the next mark.</summary>
    public void Mark(Func<DollPlace, DropMark>? mark)
    {
        _mark = mark;
        foreach (var (place, tile) in _places)
        {
            tile.Mark(mark?.Invoke(place) ?? DropMark.None);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            QueueRedraw(); // the figure's colours follow the high contrast
        }
    }

    public override void _Draw()
    {
        var centre = 1.5f * _unit + _tile / 2f;
        if (_silhouette is not null)
        {
            var height = 4.05f * _unit + _tile;
            var width = height * _silhouette.GetWidth() / Math.Max(1, _silhouette.GetHeight());
            DrawTextureRect(_silhouette, new Rect2(centre - width / 2, 0, width, height), tile: false);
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
            DrawLine(new Vector2(centre - 0.95f * u, 1.3f * u), new Vector2(_tile / 2f, 1.95f * u + _tile / 2f), colour, arm);
            DrawLine(new Vector2(centre + 0.95f * u, 1.3f * u), new Vector2(3 * u + _tile / 2f, 1.95f * u + _tile / 2f), colour, arm);
            var leg = 0.38f * u + 2 * grow;
            DrawLine(new Vector2(centre - 0.35f * u, 3.1f * u), new Vector2(centre - 0.45f * u, 4.05f * u + _tile * 0.8f), colour, leg);
            DrawLine(new Vector2(centre + 0.35f * u, 3.1f * u), new Vector2(centre + 0.45f * u, 4.05f * u + _tile * 0.8f), colour, leg);
        }
    }
}
