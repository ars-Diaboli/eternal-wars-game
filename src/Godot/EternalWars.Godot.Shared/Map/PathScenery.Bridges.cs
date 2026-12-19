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
        var warm = map.GetTerrain(tile) is TerrainType.Sand or TerrainType.Beach;
        var beam = new Color(stone ? warm ? "976c48" : "686257" : "60412d");
        var deck = new Color(stone ? warm ? "cda16e" : "aca393" : snow ? "a08768" : "b88651");
        var edge = snow ? new Color("c2d0d5") : deck.Lightened(0.13f);
        _seed = RiverBed.Seed(tile.X, tile.Y);

        Vector3 At(float x, float z, float lift)
        {
            var p = (centre + (along * x) + (side * z)) * MapSpace.TileSize;
            var height = MapSpace.GroundY(map, level, p.X, p.Y);
            var t = x / half;
            var crown = stone ? .078f - (.096f * t * t) : .036f - (.054f * Mathf.SmoothStep(.42f, 1, Math.Abs(t)));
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

        var count = stone ? 9 : 11;
        var step = (2 * half) / count;
        for (var i = 0; i < count; i++)
        {
            var x = -half + (i * step);
            var width = stone ? 0.224f : 0.213f + (Next() * 0.017f);
            if (stone)
            {
                var joint = i % 2 == 0 ? -.052f : .052f;
                Block(x, x + step - .003f, -width, joint, 0, .04f, deck.Darkened(.16f * Next()));
                Block(x, x + step - .003f, joint + .003f, width, 0, .04f, deck.Darkened(.16f * Next()));
            }
            else
            {
                Block(x, x + step - .006f, -width, width, Next() * .005f, .046f, deck.Darkened(.18f * Next()));
            }
        }

        for (var s = -1; s <= 1; s += 2)
        {
            var z = s * 0.19f;
            if (stone)
            {
                // Taper the arch stones inward around a shallow elliptical opening.
                Vector3 Rim(float angle, bool outer)
                {
                    var x = Mathf.Sin(angle) * half * (outer ? .9f : .75f);
                    var rise = Mathf.Cos(angle);
                    return At(x, s * .226f, (outer ? .032f : -.034f) - (.115f * (1 - rise)));
                }

                for (var i = -4; i <= 4; i++)
                {
                    var a = (i - .49f) * Mathf.Pi / 9;
                    var b = (i + .49f) * Mathf.Pi / 9;
                    var tint = i == 0 ? edge : deck.Darkened(.12f + (.22f * Next()));
                    Quad(Rim(a, false), Rim(a, true), Rim(b, true), Rim(b, false), tint);
                    Block((i - .49f) * step, (i + .49f) * step, z - .026f, z + .026f,
                        .05f, .065f, snow ? edge : tint.Lightened(.11f));
                }
            }

            for (var i = -2; !stone && i < 2; i++)
            {
                var x = i * half * 0.5f;
                Block(x, x + (half * 0.5f), z - 0.022f, z + 0.022f, -0.025f, 0.072f, beam);
                Block(x, x + (half * 0.5f) - 0.004f, z - 0.014f, z + 0.014f, 0.029f, 0.035f, edge);
            }

            // Short mooring posts leave the middle open for the rider and route markers.
            for (var end = -1; end <= 1; end += 2)
            {
                var x = end * half * 0.76f;
                // Dressed abutment and a short open drain, below the verge on the approach.
                var rock = stone ? beam : new Color("827969");
                Block(x - .072f, x + .072f, z - .053f, z + .053f, -.018f, .17f, rock);
                var drain = end * (half + .082f);
                var verge = s * .235f;
                Block(drain - .094f, drain + .094f, verge - .041f, verge + .041f, .028f, .044f, rock.Darkened(.48f));
                for (var sideOffset = -.044f; sideOffset <= .044f; sideOffset += .088f)
                {
                    var lip = verge + sideOffset;
                    Block(drain - .098f, drain + .098f, lip - .012f, lip + .012f, .046f, .062f, rock.Lightened(.15f));
                }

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
