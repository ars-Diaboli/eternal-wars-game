using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>One outer wall with space for a small cluster. The facing is across the
/// wall, away from the visit lane. Reuse the terrain's existing cover models.</summary>
public readonly record struct SiteVerge(int X, int Y)
{
    public const int MaxPlants = 2;
    public readonly record struct Plant(string Model, float X, float Y, float Turn, float Width);

    public static IEnumerable<(MapPosition Tile, SiteVerge Verge)> Walls(KnownObject known)
    {
        var fp = known.Footprint;
        if (SiteGrounding.For(known.Definition) != SiteGround.Foundation || fp.OccupiedCells.Count < 2)
        {
            yield break;
        }

        var vertical = known.Definition.CanRotate && fp.Width == 1;
        var span = vertical ? fp.Height : fp.Width;
        foreach (var (dx, dy, cell) in fp.OccupiedCells)
        {
            if (cell == FootprintCell.Visit) continue;
            var along = vertical ? dy : dx;
            if (along != 0 && along != span - 1) continue;
            var tile = known.Position.Offset(dx, dy);
            var side = span == 1 ? ((tile.Y & 1) * 2) - 1 : along == 0 ? -1 : 1;
            yield return (tile, vertical ? new SiteVerge(0, side) : new SiteVerge(side, 0));
        }
    }

    public int Scatter(AdventureMap map, MapPosition tile, IReadOnlyDictionary<MapPosition, int> occupied,
        Func<MapPosition, bool>? explored, Span<Plant> plants)
    {
        var outside = tile.Offset(X, Y);
        if (!GroundClutter.Open(map, tile, occupied.GetValueOrDefault(tile) != 1)
            || !GroundClutter.Open(map, outside, occupied.ContainsKey(outside))
            || explored is not null && (!explored(tile) || !explored(outside))
            || map.GetTerrain(outside) is TerrainType.Water or TerrainType.ShallowWater or TerrainType.Rock
            || Math.Abs(map.GroundHeightAt(tile) - map.GroundHeightAt(outside)) > .42f)
        {
            return 0;
        }

        var terrain = map.GetTerrain(tile);
        var soil = SceneryContact.On(terrain);
        var sparse = soil.Moss < .2f;
        var count = sparse || SceneryDressing.Sample(tile, 41) < .24f ? 1 : MaxPlants;
        ArgumentOutOfRangeException.ThrowIfLessThan(plants.Length, count);
        for (var i = 0; i < count; i++)
        {
            var alternate = SceneryDressing.Sample(tile, 42 + i) < .45f;
            var model = terrain switch
            {
                TerrainType.ForestFloor => alternate ? "clutter_wood_fern" : "clutter_crevice_fern",
                TerrainType.Swamp => alternate ? "clutter_cottongrass" : "clutter_sedge",
                TerrainType.Grass or TerrainType.Highlands => alternate ? "clutter_meadow_grass" : "clutter_quaking_grass",
                TerrainType.Sand or TerrainType.Wasteland or TerrainType.Rough => alternate ? "clutter_needlegrass" : "clutter_dry_grass",
                TerrainType.Dirt or TerrainType.Beach => "clutter_dry_grass",
                TerrainType.RockyGround => "clutter_crevice_fern",
                TerrainType.Tundra => "clutter_cottongrass",
                _ => null,
            };
            if (model is null) return 0;
            var across = .35f + (.15f * SceneryDressing.Sample(tile, 44 + i));
            var along = (.26f * SceneryDressing.Sample(tile, 46 + i)) - .3f + (.38f * i);
            var width = (sparse ? .23f : .32f) + (.17f * SceneryDressing.Sample(tile, 48 + i));
            plants[i] = new Plant(model, tile.X + (X * across) - (Y * along), tile.Y + (Y * across) + (X * along),
                SceneryDressing.Sample(tile, 50 + i), width);
        }

        return count;
    }
}
