using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Two small data textures, sampled at the HUD's resolution by the chart shader. Camera motion changes neither.</summary>
internal sealed partial class MinimapChart : ColorRect
{
    private readonly HashSet<int> _dirty = [];
    private ShaderMaterial _material = null!;
    private Image _ground = null!, _detail = null!;
    private ImageTexture _groundTexture = null!, _detailTexture = null!;
    private MinimapSurvey _survey = null!;
    private int _width, _height;

    public void Bind()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ShowBehindParent = true;
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/ui_minimap.gdshader") };
        Material = _material;
    }

    public void Paint(MinimapLayer layer, MinimapLayer? ghost, int width, IReadOnlyList<int>? changed)
    {
        if (changed is null)
        {
            _width = width;
            _height = layer.Cells.Count / width;
            _survey = new MinimapSurvey(layer.Cells, width);
            _ground = Image.CreateEmpty(_width, _height, false, Image.Format.Rgba8);
            _detail = Image.CreateEmpty(_width, _height, false, Image.Format.Rgba8);
            for (var index = 0; index < layer.Cells.Count; index++)
            {
                Write(index, layer, ghost);
            }

            _groundTexture = ImageTexture.CreateFromImage(_ground);
            _detailTexture = ImageTexture.CreateFromImage(_detail);
            _material.SetShaderParameter("ground", _groundTexture);
            _material.SetShaderParameter("detail", _detailTexture);
        }
        else if (changed.Count > 0)
        {
            // A changed tile also affects its neighbours' slopes and path links, including diagonals.
            _dirty.Clear();
            foreach (var index in changed)
            {
                var cx = index % _width;
                var cy = index / _width;
                for (var y = Math.Max(0, cy - 1); y <= Math.Min(_height - 1, cy + 1); y++)
                {
                    for (var x = Math.Max(0, cx - 1); x <= Math.Min(_width - 1, cx + 1); x++)
                    {
                        _dirty.Add((y * _width) + x);
                    }
                }
            }

            foreach (var index in _dirty)
            {
                Write(index, layer, ghost);
            }

            _groundTexture.Update(_ground);
            _detailTexture.Update(_detail);
        }
    }

    private void Write(int index, MinimapLayer layer, MinimapLayer? ghost)
    {
        var cell = layer.Cells[index];
        var x = index % _width;
        var y = index / _width;
        if (!cell.Explored)
        {
            _ground.SetPixel(x, y, default);
            _detail.SetPixel(x, y, default);
            return;
        }

        var colour = Tint(cell);
        if (ghost is not null)
        {
            colour = colour.Lerp(Tint(ghost.Cells[index]), AdventureMapView.GhostShare);
        }

        colour *= _survey.Shade(x, y);
        colour.A = cell.Remembered ? 0.5f : 1f;
        _ground.SetPixel(x, y, colour);

        // RG are the two eight-direction PathLinks masks. B selects the printed motif. A stores the two path kinds.
        var motif = cell.Terrain switch
        {
            TerrainType.Water or TerrainType.ShallowWater => 1,
            TerrainType.Rock => 2,
            _ => cell.Forest ? 3 : 0,
        };
        var paths = (int)cell.Road | ((int)cell.River << 4);
        _detail.SetPixel(x, y, Color.Color8((byte)_survey.Roads(x, y), (byte)_survey.Rivers(x, y), (byte)motif, (byte)paths));
    }

    // Parse the inks once. A large map can redraw tens of thousands of cells on a viewer switch.
    private static readonly Color Woodland = new("37593b");
    private static readonly Color[] Colours = Enum.GetValues<TerrainType>().Select(Ink).ToArray();

    private static Color Tint(MinimapCell cell) =>
        cell is { Forest: true, Terrain: TerrainType.Grass } ? Woodland : Colours[(int)cell.Terrain];

    private static Color Ink(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass => new Color("788e50"),
        TerrainType.ForestFloor => new Color("35563b"),
        TerrainType.Dirt => new Color("a18156"),
        TerrainType.Rock => new Color("504b49"),
        TerrainType.Water => new Color("2a5169"),
        TerrainType.ShallowWater => new Color("43808a"),
        TerrainType.Lava => new Color("803f32"),
        TerrainType.Snow => new Color("ccd2c9"),
        TerrainType.Sand => new Color("cdb779"),
        _ => Palette.ForTerrain(terrain).Lerp(new Color("887c66"), 0.20f),
    };
}
