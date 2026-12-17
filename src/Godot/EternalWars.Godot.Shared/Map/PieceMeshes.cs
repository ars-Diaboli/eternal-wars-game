using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The unit meshes the map's batches draw the stand-in pieces (<see cref="PlaceholderModel"/>) and the monsters' figures
/// (<see cref="PlaceholderFigure"/>) with (ADR-529): a piece is its shape's mesh made at a unit size, scaled by its instance's transform to the
/// size it has, so the pieces of one shape in a square of the map are one batch however many sizes the looks give them (ADR-492's noise).
/// A figure piece whose shape is not the same at every size (a cylinder's two radii, a capsule's or a torus's proportions) has a unit mesh per
/// proportion, scaled alike in every direction. The batches' material (<c>shaders/map_pieces.gdshader</c>) lights the scaled faces as the
/// piece made at its size would be lit.
/// </summary>
internal static class PieceMeshes
{
    private const string ShaderPath = "res://shared/shaders/map_pieces.gdshader";

    /// <summary>The least a piece is scaled along an axis: a flat piece (a plate of no height) keeps a face to light, as when it was made flat.</summary>
    private const float Thinnest = 0.001f;

    /// <summary>The unit size a piece of <paramref name="shape"/> is made at, and the scale that gives it <paramref name="size"/>.</summary>
    public static (Vector3 Unit, Vector3 Scale) Of(ModelShape shape, Vector3 size) => Thick(shape switch
    {
        ModelShape.Box or ModelShape.Prism => (Vector3.One, size),
        ModelShape.Sphere => (new Vector3(1, 1, 0), new Vector3(size.X, size.Y > 0 ? size.Y : size.X, size.X)), // radius 1, half-height 1
        _ => (new Vector3(1, 1, 0), new Vector3(size.X, size.Y, size.X)), // a cone, cylinder or pyramid: radius (half-side) 1, height 1
    });

    /// <summary>The unit size a figure piece of <paramref name="shape"/> is made at, and the scale that gives it <paramref name="size"/>.</summary>
    public static (Vector3 Unit, Vector3 Scale) Of(FigureShape shape, Vector3 size) => Thick(Unscaled(shape, size));

    private static (Vector3 Unit, Vector3 Scale) Unscaled(FigureShape shape, Vector3 size)
    {
        switch (shape)
        {
            case FigureShape.Box:
                return (Vector3.One, size);
            case FigureShape.Sphere:
                return (new Vector3(1, 0, 0), Vector3.One * size.X);
            case FigureShape.Cylinder when Math.Max(size.X, size.Y) > 0:
                var radius = Math.Max(size.X, size.Y);
                return (new Vector3(size.X / radius, size.Y / radius, 1), new Vector3(radius, size.Z, radius));
            case FigureShape.Capsule when size.X > 0:
                return (new Vector3(1, Math.Max(size.Y, size.X * 2) / size.X, 0), Vector3.One * size.X);
            case FigureShape.Torus when size.Y > 0:
                return (new Vector3(size.X / size.Y, 1, 0), Vector3.One * size.Y);
            default:
                return (size, Vector3.One);
        }
    }

    private static (Vector3 Unit, Vector3 Scale) Thick((Vector3 Unit, Vector3 Scale) piece) =>
        (piece.Unit, new Vector3(Math.Max(piece.Scale.X, Thinnest), Math.Max(piece.Scale.Y, Thinnest), Math.Max(piece.Scale.Z, Thinnest)));

    /// <summary>The batches' material: lit, its colour each instance's.</summary>
    public static ShaderMaterial Material(bool snow = false)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
        material.SetShaderParameter("snow_covered", snow);
        return material;
    }

    /// <summary>A unit piece of every shape in the batches' material, for the shader warm-up (ADR-494); the figures' pieces draw alike.</summary>
    public static IEnumerable<Node3D> Samples()
    {
        var material = Material();
        foreach (var shape in Enum.GetValues<ModelShape>())
        {
            var mesh = PlaceholderModel.Mesh(shape, Of(shape, Vector3.One).Unit);
            mesh.Material = material;
            yield return Sample(mesh);
        }
    }

    /// <summary>A batch of one instance of <paramref name="mesh"/>, coloured, as the map draws its pieces.</summary>
    public static MultiMeshInstance3D Sample(Mesh mesh)
    {
        var multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = 1 };
        multimesh.SetInstanceTransform(0, Transform3D.Identity);
        multimesh.SetInstanceColor(0, Colors.White);
        return new MultiMeshInstance3D { Multimesh = multimesh };
    }
}
