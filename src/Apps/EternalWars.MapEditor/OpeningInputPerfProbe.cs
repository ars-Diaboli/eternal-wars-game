using System.Diagnostics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.MapEditor;

internal sealed class OpeningInputPerfProbe(EditorParts parts)
{
    private readonly EditorParts _parts = parts;

    // Opt-in correctness run; keep readbacks and synthetic input out of the steady-state timing report.
    internal async Task RunAsync(string path, string report)
    {
        var clock = new Stopwatch();
        var rows = new List<string>();
        void Mark(string what)
        {
            var row = FormattableString.Invariant($"{clock.Elapsed.TotalMilliseconds:F1} ms frame={Engine.GetProcessFrames()} pending={_parts.World?.BuildingLater} {what}");
            rows.Add(row);
            GD.Print(row);
        }

        var passed = false;
        try
        {
            await ProcessFrame(); // blank editor ready; no wait on the target map
            var blank = _parts.Editor;
            clock.Start();
            Mark($"open {path}");
            _parts.Files.Open(path);
            var map = _parts.Editor.Scenario.Map;
            Require(blank != _parts.Editor && map.Levels == 2 && map.Width * map.Height >= 128 * 128, "expected a large two-level map");
            await OpeningDraw();
            Mark("first map draw");
            await ProcessFrame();
            RequirePending();
            var before = _parts.Camera.View;
            var rect = _parts.Workspace.MapView.GetGlobalRect();
            var from = rect.Position + rect.Size * new Vector2(0.18f, 0.5f);
            var to = rect.Position + rect.Size * new Vector2(0.82f, 0.5f);
            Mark("send middle drag and wheel out");
            _parts.Root.GetViewport().WarpMouse(from);
            SendMouse(new InputEventMouseMotion { Position = from });
            SendMouse(new InputEventMouseButton { Position = from, ButtonIndex = MouseButton.Middle, Pressed = true });
            SendMouse(new InputEventMouseMotion { Position = to, Relative = to - from, ButtonMask = MouseButtonMask.Middle });
            SendMouse(new InputEventMouseButton { Position = to, ButtonIndex = MouseButton.Middle });
            SendMouse(new InputEventMouseButton { Position = to, ButtonIndex = MouseButton.WheelDown, Pressed = true });
            SendMouse(new InputEventMouseButton { Position = to, ButtonIndex = MouseButton.WheelDown });
            await OpeningDraw();
            var after = _parts.Camera.View;
            Mark($"pan/zoom drawn: focus {before.Focus} -> {after.Focus}, distance {before.Distance} -> {after.Distance}");
            Require(before.Focus.DistanceTo(after.Focus) > 2 * MapSpace.TileSize && after.Distance > before.Distance, "drag or zoom did not move the camera");
            CheckShownGround(0);

            await ProcessFrame();
            RequirePending();
            Mark("switch underground");
            _parts.Commands.Run("view.level");
            await OpeningDraw();
            CheckShownGround(1);
            Mark("underground drawn");
            await ProcessFrame();
            RequirePending();
            var target = new MapPosition(map.Width - 3, map.Height - 3, 1);
            var chunk = GroundChunk(target);
            Require(chunk.Mesh is null, $"target {target} is not deferred");
            var old = map.GetTerrain(target);
            var paint = old == TerrainType.Grass ? TerrainType.Snow : TerrainType.Grass;
            Mark($"paint deferred {target}: {old} -> {paint}");
            Require(_parts.Editor.Terrain.Paint(target, paint) == 1 && map.GetTerrain(target) == paint, "paint did not change the target");
            RequirePending();
            _parts.Commands.Run("view.level");
            await OpeningDraw();
            CheckShownGround(0);
            Mark("surface drawn after edit");

            while (_parts.World!.BuildingLater)
            {
                Require(clock.Elapsed.TotalSeconds < 180, "deferred build timed out");
                await ProcessFrame();
            }

            _parts.Commands.Run("view.level");
            await OpeningDraw();
            CheckShownGround(1);
            Require(chunk.IsVisibleInTree() && chunk.Mesh is not null && map.GetTerrain(target) == paint, "deferred edit or its chunk missing after settlement");
            var texel = CheckTerrainTexel(target, paint);
            Mark($"PASS settled terrain texel {texel}");

            Mark("undo deferred terrain edit");
            _parts.Commands.Run("edit.undo");
            await OpeningDraw();
            Require(map.GetTerrain(target) == old, $"undo left terrain {map.GetTerrain(target)}, expected {old}");
            var restored = CheckTerrainTexel(target, old);
            Mark($"PASS undo restored terrain texel {restored}");

            _parts.Commands.Run("view.level");
            await OpeningDraw();
            var surface = CheckShownGround(0);
            var surfaceTexel = CheckTerrainTexel(surface, map.GetTerrain(surface));
            Mark($"PASS surface terrain texel {surfaceTexel}");
            passed = true;
        }
        catch (Exception e)
        {
            Mark($"FAILED: {e.Message}");
        }

        try
        {
            await File.WriteAllLinesAsync(report, rows);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"Could not write {report}: {e.Message}");
            passed = false;
        }

        _parts.Root.GetTree().Quit(passed ? 0 : 4);
    }

    private SignalAwaiter ProcessFrame() => _parts.Root.ToSignal(_parts.Root.GetTree(), SceneTree.SignalName.ProcessFrame);

    private SignalAwaiter OpeningDraw() => _parts.Root.ToSignal(RenderingServer.Singleton, "frame_post_draw");

    private void RequirePending() => Require(_parts.World?.BuildingLater == true, "input missed the deferred build");

    private static void Require(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    private MeshInstance3D GroundChunk(MapPosition tile)
    {
        var size = _parts.Context.GroundChunkTiles;
        return _parts.World!.GetNode<MeshInstance3D>($"Level{tile.Level}/Terrain/Ground{tile.X / size}_{tile.Y / size}");
    }

    private MapPosition CheckShownGround(int level)
    {
        var world = _parts.World!;
        Require(_parts.Context.Level == level && !world.GetNode<Node3D>($"Level{1 - level}").IsVisibleInTree(), $"wrong level, expected {level}");
        var at = _parts.Workspace.MapView.GetGlobalRect().GetCenter();
        var tile = MapSpace.PickTile(_parts.Camera, at, _parts.Editor.Scenario.Map, level) ?? throw new InvalidOperationException("no tile under camera");
        var chunk = GroundChunk(tile);
        Require(chunk.IsVisibleInTree() && chunk.Mesh is not null, $"missing shown ground at {tile}");
        return tile;
    }

    private int CheckTerrainTexel(MapPosition tile, TerrainType expected)
    {
        var chunk = GroundChunk(tile);
        var material = (ShaderMaterial)chunk.GetActiveMaterial(0);
        using var image = material.GetShaderParameter("terrain_map").As<Texture2D>().GetImage();
        var texel = image.GetPixel(tile.X, tile.Y).R8;
        Require(texel == (int)expected, $"terrain texel at {tile} is {texel}, expected {(int)expected}");
        return texel;
    }

    private void SendMouse(InputEventMouse input)
    {
        var window = _parts.Root.GetViewport().GetFinalTransform();
        input.Position = input.GlobalPosition = window * input.Position;
        if (input is InputEventMouseMotion motion) motion.Relative = window.BasisXform(motion.Relative);
        Input.ParseInputEvent(input);
        Input.FlushBufferedEvents();
        input.Dispose();
    }
}