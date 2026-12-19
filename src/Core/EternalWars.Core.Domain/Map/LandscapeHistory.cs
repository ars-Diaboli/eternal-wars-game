using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

public enum Remnant { Foundation, Wagon, Camp, Battlefield, Dig, Slide, Paving, Wash, Procession }

/// <summary>Old landscape features, independent of live battles and the game's random stream.</summary>
public static class LandscapeHistory
{
    // One winding trace or a group of fragments per district. Never consult neighbours beyond
    // the viewer's cover sample. Clipped stretches can resume on the other side of a road.
    public static Remnant? At(AdventureMap map, MapPosition tile, CoverSite site, bool occupied, out float turn, out float offset)
    {
        turn = 0;
        offset = 0;
        if (occupied || site.Slope > 0.42f || Math.Abs(site.Relief) > 0.21f ||
            (site.Edges & (CoverEdge.Unexplored | CoverEdge.FreshWater | CoverEdge.Shore)) != 0 ||
            !GroundClutter.Open(map, tile, occupied))
        {
            return null;
        }

        var terrain = map.GetTerrain(tile);
        if (terrain is TerrainType.Water or TerrainType.ShallowWater or TerrainType.Ice or TerrainType.Rock or TerrainType.Lava)
        {
            return null;
        }

        const int span = 11;
        var seed = GroundClutter.Seed(new MapPosition(tile.X / span, tile.Y / span, tile.Level));
        var x = (tile.X % span) - 3 - (int)(5 * GroundClutter.Unit(seed, 70));
        var y = (tile.Y % span) - 3 - (int)(5 * GroundClutter.Unit(seed, 71));
        if (GroundClutter.Unit(seed, 72) < .5f)
        {
            (x, y) = (y, -x);
            turn = MathF.PI / 2;
        }

        if (Math.Abs(x) > 3 || Math.Abs(y) > 2) return null;
        var dry = terrain is TerrainType.Sand or TerrainType.Wasteland or TerrainType.Rough or TerrainType.Beach;
        var roll = GroundClutter.Unit(seed, 73);
        var chip = GroundClutter.Unit(GroundClutter.Seed(tile), 74);
        if ((site.Edges & CoverEdge.Stone) != 0 && chip < .23f)
        {
            return Remnant.Slide;
        }

        // Reserve a margin around visitables, guards and pickups, including occupied approaches.
        if ((site.Edges & CoverEdge.Closed) != 0) return null;
        if (roll < (dry ? .56f : .28f))
        {
            var bend = .68f * x;
            var centre = .84f * MathF.Sin(bend);
            if (y != (int)MathF.Round(centre) || (!dry && chip < .17f)) return null;
            offset = (centre - y) * (turn > 0 ? -1 : 1);
            turn -= MathF.Atan(.57f * MathF.Cos(bend));
            return dry ? Remnant.Wash : terrain == TerrainType.StoneCircles ? Remnant.Procession : Remnant.Paving;
        }

        turn += (chip - .5f) * .68f;
        if (x == 0 && y == 0)
        {
            return terrain switch
            {
                TerrainType.CoalMine or TerrainType.RockyGround or TerrainType.Subterranean => Remnant.Dig,
                TerrainType.CursedLands or TerrainType.Wasteland => Remnant.Battlefield,
                TerrainType.Highlands or TerrainType.Snow => Remnant.Camp,
                _ when roll > .81f => Remnant.Wagon,
                _ => Remnant.Foundation,
            };
        }

        if (y == 0 && Math.Abs(x) <= 2 && chip > .25f) return Remnant.Paving;
        return x == 1 && y == 1 && roll > .81f ? Remnant.Camp : null;
    }

    public static bool Aqueduct(MapPosition tile, TerrainType terrain) =>
        terrain is TerrainType.Sand or TerrainType.Rough or TerrainType.Wasteland &&
        GroundClutter.Unit(GroundClutter.Seed(tile), 75) < .44f;
}
