using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One GPU draw per Low map, independent of player, level, camera, time and visibility (ADR-729).</summary>
internal sealed class EdgeFogField
{
    private readonly SubViewport _field;
    private readonly int _created = Engine.GetFramesDrawn();

    public EdgeFogField(FogView owner)
    {
        // RGBA16F (7.5 MiB). Keep this on the GPU: reading back a nearly
        // million-cell field on the first frame would stall the opening.
        _field = new SubViewport
        {
            Name = "FogEdgeField",
            Size = new Vector2I(768, 1280),
            Disable3D = true,
            GuiDisableInput = true,
            UseHdr2D = true,
            TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
        };
        _field.AddChild(new ColorRect
        {
            Size = _field.Size,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/fog_edge_field.gdshader") },
        });
        owner.AddChild(_field);
    }

    // Keep the procedural path through the first draw, including a frame
    // in which scene setup and the draw of the new viewport may overlap.
    public bool Ready => Engine.GetFramesDrawn() - _created > 1;
    public Texture2D Texture => _field.GetTexture();
    public void Release() => _field.QueueFree();
}
