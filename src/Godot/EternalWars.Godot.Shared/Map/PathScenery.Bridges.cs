using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class PathScenery
{
    // One low span in the road chunk's existing opaque surface. Keep the deck at foot height
    // and roll the last boards down into the road cut on both banks.
    private void Bridge(BridgeSpan span, MapPosition tile)
    {
        var centre = new Vector2(span.Centre.X, span.Centre.Y);
        var along = new Vector2(span.Along.X, span.Along.Y);
        var side = new Vector2(-along.Y, along.X);
        var half = span.HalfLength;
        var stone = map.GetRoad(tile) == RoadType.Cobblestone;
        var snow = map.GetTerrain(tile) is TerrainType.Snow or TerrainType.Ice;
        var beam = new Color(stone ? "686257" : "60412d");
        var deck = new Color(stone ? "aca393" : snow ? "a08768" : "b88651");
        var edge = snow ? new Color("c2d0d5") : deck.Lightened(0.13f);
        _seed = RiverBed.Seed(tile.X, tile.Y);

        Vector3 At(float x, float z, float lift)
        {
            var p = (centre + (along * x) + (side * z)) * MapSpace.TileSize;
            var height = MapSpace.GroundY(map, level, p.X, p.Y);
            var crown = 0.036f - (0.054f * Mathf.SmoothStep(0.42f, 1, Math.Abs(x) / half));
            return new Vector3(p.X, height + ((crown + lift) * MapSpace.TileSize), p.Y);
        }

        void Block(float x0, float x1, float z0, float z1, float lift, float thickness, Color tint)
        {
            var a = At(x0, z0, lift);
            var b = At(x1, z0, lift);
            var c = At(x1, z1, lift);
            var d = At(x0, z1, lift);
            var down = Vector3.Down * thickness * MapSpace.TileSize;
            Quad(a, b, c, d, tint);
            var wall = tint.Darkened(0.30f);
            Quad(a, a + down, b + down, b, wall);
            Quad(b, b + down, c + down, c, wall);
            Quad(c, c + down, d + down, d, wall);
            Quad(d, d + down, a + down, a, wall);
        }

        var count = stone ? 7 : 10;
        var step = (2 * half) / count;
        for (var i = 0; i < count; i++)
        {
            var x = -half + (i * step);
            var width = stone ? 0.224f : 0.213f + (Next() * 0.017f);
            Block(x, x + step - 0.006f, -width, width, Next() * 0.005f, 0.046f, deck.Darkened(0.18f * Next()));
        }

        for (var s = -1; s <= 1; s += 2)
        {
            var z = s * 0.19f;
            for (var i = -2; i < 2; i++)
            {
                var x = i * half * 0.5f;
                Block(x, x + (half * 0.5f), z - 0.022f, z + 0.022f, -0.025f, 0.072f, beam);
                Block(x, x + (half * 0.5f) - 0.004f, z - 0.014f, z + 0.014f, 0.029f, 0.035f, edge);
            }

            // Short mooring posts leave the middle open for the rider and route markers.
            for (var end = -1; end <= 1; end += 2)
            {
                var x = end * half * 0.76f;
                Block(x - 0.026f, x + 0.026f, z - 0.026f, z + 0.026f, 0.107f, 0.22f, beam);
                Block(x - 0.03f, x + 0.03f, z - 0.03f, z + 0.03f, 0.12f, 0.018f, edge);
            }
        }
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
    {
        Face(a, b, c, tint);
        Face(a, c, d, tint);
    }
}
