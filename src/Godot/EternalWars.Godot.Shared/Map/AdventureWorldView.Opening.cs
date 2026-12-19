using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class AdventureWorldView
{
    private EditorCamera? _openingCamera;
    private bool _openingViewChanged;
    // On large editor maps, bind every view before first draw but leave distant chunks and models
    // to the same sliced build as hidden levels. No game, shadow or fog visibility decisions here.
    private bool BeginOpening(int level)
    {
        var map = _context.State.Map;
        if (!_context.BuildsHiddenLevelsLater || _context.CastsShadows || _context.Viewer.HasValue ||
            map.Width * map.Height < 128 * 128 || GetViewport().GetCamera3D() is not EditorCamera camera)
        {
            return false;
        }

        var viewport = GetViewport();
        var area = CameraArea(camera, map, level).Grow(10).Clip(map);
        if (area.IsEmpty || area == CornerArea.Whole(map))
        {
            return false;
        }

        _levelBuilds = new IEnumerator<int>?[map.Levels];
        _levelBuildsFinished = new bool[map.Levels];
        _openingCamera = camera;
        _openingArea = area;
        _nextLevelBuild = (level + 1) % map.Levels;
        _activeLevelSteps = 2;
        EnsureLevelBuild(level, area);
        EnsureLevelReady(level, area);

        var previous = camera.View;
        var size = viewport.GetVisibleRect().Size;
        var prioritizedLevel = level;
        void CheckView()
        {
            if (_levelBuilds is null || IsQueuedForDeletion())
            {
                return;
            }

            var view = camera.View;
            var visibleSize = viewport.GetVisibleRect().Size;
            var shownLevel = Math.Clamp(_context.Level, 0, map.Levels - 1);
            if (shownLevel == prioritizedLevel && view.TopDown == previous.TopDown && view.YawDegrees == previous.YawDegrees && view.Distance == previous.Distance &&
                visibleSize == size && view.Focus.DistanceTo(previous.Focus) <= 2 * MapSpace.TileSize)
            {
                return;
            }

            previous = view;
            size = visibleSize;
            prioritizedLevel = shownLevel;
            _openingViewChanged = true;
        }

        this.WhileInTree(() =>
        {
            camera.Moved += CheckView;
            viewport.SizeChanged += CheckView;
            _context.LevelChanged += CheckView;
        }, () =>
        {
            camera.Moved -= CheckView;
            viewport.SizeChanged -= CheckView;
            _context.LevelChanged -= CheckView;
        });
        return true;
    }

    private void EnsureLevelBuild(int level, CornerArea area)
    {
        if (_levelBuilds is { } builds && _levelBuildsFinished is { } finished && !finished[level] && builds[level] is null)
        {
            builds[level] = BuildSteps(level, first: area).GetEnumerator();
        }
    }

    private CornerArea CurrentOpeningArea(int level)
    {
        if (_openingCamera is not { } camera)
        {
            return _openingArea;
        }

        var map = _context.State.Map;
        var area = CameraArea(camera, map, level).Grow(10).Clip(map);
        return area.IsEmpty || area == CornerArea.Whole(map) ? _openingArea : area;
    }


    // Bound the entire view down to the lowest ground. Include ray origins for tall props and
    // orthographic views. Fall back to the full level when a ray can see past the horizon.
    private static CornerArea CameraArea(EditorCamera camera, AdventureMap map, int level)
    {
        var size = camera.GetViewport().GetVisibleRect().Size;
        var floor = MapSpace.WaterY(level) - MapSpace.TileSize;
        var bounds = new Rect2(camera.GlobalPosition.X, camera.GlobalPosition.Z, 0, 0);
        foreach (var corner in new[] { Vector2.Zero, new Vector2(size.X, 0), new Vector2(0, size.Y), size })
        {
            var ray = camera.ProjectRayNormal(corner);
            var start = camera.ProjectRayOrigin(corner);
            if (ray.Y >= -0.001f || start.Y <= floor)
            {
                return CornerArea.Whole(map);
            }

            var end = start + (ray * ((floor - start.Y) / ray.Y));
            bounds = bounds.Expand(new Vector2(start.X, start.Z)).Expand(new Vector2(end.X, end.Z));
        }

        return new CornerArea(Mathf.FloorToInt(bounds.Position.X / MapSpace.TileSize), Mathf.FloorToInt(bounds.Position.Y / MapSpace.TileSize),
            Mathf.CeilToInt(bounds.End.X / MapSpace.TileSize), Mathf.CeilToInt(bounds.End.Y / MapSpace.TileSize));
    }
}

/// <summary>Pick opening models only after resolving regional styles from the whole level.</summary>
internal static class OpeningView
{

    // Godot frustum normals point outwards. Reject only a footprint wholly beyond a plane,
    // including the relief and a margin for overhanging art and neighbouring paths.
    internal static bool NearView(Plane[] planes, KnownObject one)
    {
        var p = one.Position;
        var size = new Vector3(one.Footprint.Width, 0, one.Footprint.Height);
        var centre = MapSpace.ToWorld(p) + ((size - new Vector3(1, 0, 1)) * 0.5f) + Vector3.Up * 7f;
        var extent = size * 0.5f + new Vector3(7, 9, 7);
        foreach (var plane in planes)
        {
            if (plane.DistanceTo(centre) > plane.Normal.Abs().Dot(extent))
            {
                return false;
            }
        }

        return true;
    }
}
