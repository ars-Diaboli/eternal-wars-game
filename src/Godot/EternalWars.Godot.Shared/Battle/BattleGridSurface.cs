using EternalWars.Core.Domain.Battles;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One texel per square. Updates only when reach, deployment or settings change.</summary>
public sealed class BattleGridSurface
{
    private readonly ShaderMaterial _material;
    private readonly ImageTexture _texture;
    private readonly byte[] _mask;
    private readonly int _width;
    private readonly int _height;

    internal BattleGridSurface(Node3D field, int width, int height, int brightColumns)
    {
        _width = width;
        _height = height;
        _mask = new byte[width * height];
        using var blank = Image.CreateFromData(width, height, false, Image.Format.R8, _mask);
        _texture = ImageTexture.CreateFromImage(blank);
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_grid.gdshader") };
        _material.SetShaderParameter("coverage", _texture);
        _material.SetShaderParameter("bright_columns", (float)brightColumns);
        _material.SetShaderParameter("cells", new Vector2(width, height));
        field.AddChild(new MeshInstance3D
        {
            Name = "TacticalGrid",
            Mesh = new PlaneMesh { Size = new Vector2(width, height) * BattleSpace.CellSize, Material = _material },
            Position = BattleSpace.ToWorld(width / 2f, height / 2f) + (Vector3.Up * 0.01f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    public void ShowLines(bool visible) => _material.SetShaderParameter("lines", visible);

    public void SetReach(IEnumerable<CellPosition> cells, Color colour, bool deployment)
    {
        Array.Clear(_mask);
        foreach (var cell in cells)
        {
            _mask[(cell.Y * _width) + cell.X] = 255;
        }

        using var image = Image.CreateFromData(_width, _height, false, Image.Format.R8, _mask);
        _texture.Update(image);
        _material.SetShaderParameter("wash", colour);
        _material.SetShaderParameter("deployment", deployment);
    }
}
