using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class AdventureMapView
{
    private void ReleasePiece(MeshInstance3D piece)
    {
        if (_casts)
        {
            Replace(piece.GetChild<MeshInstance3D>(0), null);
        }

        Replace(piece, null);
    }

    /// <summary>
    /// The ground past the map's edge: <see cref="ApronTiles"/> rings of tiles around it, as four strips (top and bottom the full width, the
    /// sides between them). The surface takes the nearest edge corners' heights there, and the shader the nearest edge tile's terrain.
    /// </summary>
    private void RebuildApron()
    {
        if (!_apron.Visible)
        {
            _apronDirty = true;
            return;
        }

        _apronDirty = false;
        ReplaceApron(ApronSurfaces());
    }

    private void ReplaceApron((GroundSurface Shown, GroundSurface? Caster) surfaces)
    {
        _rim = MapCliffs.Rim(surfaces.Shown.Vertices.AsSpan(0, surfaces.Shown.VertexCount), _map!.Width, _map.Height);
        Replace(_apron, surfaces);
        if (_cliffs.Visible)
        {
            BuildCliffs();
        }
        else
        {
            TrimCliffs(0);
        }
    }

    private void BuildCliffs()
    {
        var index = 0;
        foreach (var mesh in MapCliffs.Build(_rim, _map!.Width, _map.Height, MapSpace.WaterY(_level), _material))
        {
            if (index == _cliffs.GetChildCount())
            {
                _cliffs.AddChild(new MeshInstance3D
                {
                    Name = $"Section{index}",
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    ExtraCullMargin = 0.5f,
                });
            }

            Replace(_cliffs.GetChild<MeshInstance3D>(index++), mesh);
        }

        TrimCliffs(index);
    }

    private void TrimCliffs(int count)
    {
        for (var i = _cliffs.GetChildCount() - 1; i >= count; i--)
        {
            var section = _cliffs.GetChild<MeshInstance3D>(i);
            Replace(section, null);
            _cliffs.RemoveChild(section);
            section.QueueFree();
        }
    }

    private (GroundSurface Shown, GroundSurface? Caster) ApronSurfaces()
    {
        var (width, height) = (_map!.Width, _map.Height);
        (int, int, int, int)[] strips =
        [
            (-ApronTiles, -ApronTiles, width + (2 * ApronTiles), ApronTiles), (-ApronTiles, height, width + (2 * ApronTiles), ApronTiles),
            (-ApronTiles, 0, ApronTiles, height), (width, 0, ApronTiles, height),
        ];
        var shown = Surface(strips);
        return (shown, _casts ? Steep(shown) : null);
    }
}
