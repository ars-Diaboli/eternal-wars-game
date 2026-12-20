using EternalWars.Godot.Shared.Cameras;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Side planes of the editor viewport and its opaque dock interiors (ADR-682).</summary>
internal sealed class EditorOcclusion
{
    private Sides _screen;
    private Sides[] _docks = [];

    public void Update(EditorCamera camera)
    {
        var size = camera.GetViewport().GetVisibleRect().Size;
        var clip = camera.GetCameraProjection() * new Projection(camera.GetCameraTransform().AffineInverse());
        var x = new Vector4(clip.X.X, clip.Y.X, clip.Z.X, clip.W.X);
        var y = new Vector4(clip.X.Y, clip.Y.Y, clip.Z.Y, clip.W.Y);
        var w = new Vector4(clip.X.W, clip.Y.W, clip.Z.W, clip.W.W);
        _screen = Project(new Rect2(Vector2.Zero, size).Grow(2));
        var docks = camera.OpaqueDocks;
        if (_docks.Length != docks.Length) _docks = new Sides[docks.Length];
        for (var i = 0; i < docks.Length; i++) _docks[i] = Project(docks[i]);

        // Compare clip x and y to each edge times clip w. This works for tilted and top-down
        // views without dividing by the depth of a corner behind the camera.
        Sides Project(Rect2 rect)
        {
            var a = rect.Position * 2 / size - Vector2.One;
            var b = rect.End * 2 / size - Vector2.One;
            return new Sides(x - w * a.X, w * b.X - x, -y - w * a.Y, y + w * b.Y);
        }
    }

    public bool Outside(Aabb box) => _screen.Excludes(box);

    public bool Hidden(Aabb box)
    {
        if (Outside(box)) return true;
        foreach (var dock in _docks)
        {
            if (dock.Contains(box)) return true;
        }

        return false;
    }

    // Test the extreme corner in each plane's direction. Keep anything crossing a dock edge,
    // including the gaps between neighbouring panels and the margin for water samples.
    private readonly record struct Sides(Vector4 Left, Vector4 Right, Vector4 Top, Vector4 Bottom)
    {
        public bool Excludes(Aabb box) => Maximum(Left, box) < 0 || Maximum(Right, box) < 0 ||
            Maximum(Top, box) < 0 || Maximum(Bottom, box) < 0;

        public bool Contains(Aabb box) => Maximum(-Left, box) < 0 && Maximum(-Right, box) < 0 &&
            Maximum(-Top, box) < 0 && Maximum(-Bottom, box) < 0;

        private static float Maximum(Vector4 plane, Aabb box)
        {
            var normal = new Vector3(plane.X, plane.Y, plane.Z);
            return normal.Dot(box.GetSupport(normal)) + plane.W;
        }
    }
}
