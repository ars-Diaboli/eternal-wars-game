using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class PlantCommunitiesTests
{
    private static GrassBladePatch[] Grass(AdventureMap map, MapPosition tile, CoverSite site)
    {
        var community = PlantCommunities.At(map, tile, site);
        Span<GrassBladePatch> patches = stackalloc GrassBladePatch[GroundCover.MaxGrass];
        var count = PlantCommunities.Grass(map, tile, site, community, patches);
        return patches[..count].ToArray();
    }

    private static CommunityPiece[] Scatter(AdventureMap map, MapPosition tile, CoverSite site)
    {
        var community = PlantCommunities.At(map, tile, site);
        var pieces = new CommunityPiece[GroundClutter.MaxPerTile];
        var count = PlantCommunities.Scatter(map, tile, site, community, pieces);
        return pieces[..count];
    }

    [Fact]
    public void WildflowerPatches_KeepTheirSpeciesAcrossChunksAndLeaveGaps()
    {
        var map = new AdventureMap(64, 64);
        var flowers = new Dictionary<MapPosition, string>();
        var total = 0;
        var gaps = 0;
        foreach (var tile in map.Positions(0))
        {
            var community = PlantCommunities.At(map, tile, default);
            Assert.InRange(community.Strength, 0f, 1f);
            var pieces = Scatter(map, tile, default);
            Assert.Equal(pieces, Scatter(map, tile, default));
            total += pieces.Length;
            if (community.Habitat == Habitat.Plain)
            {
                Assert.Equal(0f, community.Strength);
                gaps++;
            }
            else if (community.Habitat == Habitat.Flowers && pieces.Length > 0 && pieces[0].Model is { } flower)
            {
                flowers[tile] = flower;
            }
        }

        Assert.True(gaps > map.Width * map.Height / 10);
        Assert.InRange((double)total / (map.Width * map.Height), 0.3, 0.56);
        Assert.True(flowers.Values.Distinct().Count() >= 3);
        Assert.Contains(flowers.Keys, p => p.X % 16 == 0 && flowers.GetValueOrDefault(p.Offset(-1, 0)) == flowers[p]);
    }

    [Fact]
    public void RoadVerge_GrowsShorterTowardsTheTravelledSide()
    {
        var road = new CoverSite { East = CoverEdge.Road | CoverEdge.Closed };
        var map = new AdventureMap(16, 16);
        var pairs = map.Positions(0).SelectMany(p => Grass(map, p, road).Select(g => (Tile: p, Blade: g))).ToArray();
        var near = pairs.Where(g => g.Blade.Patch.X - g.Tile.X > 0.25f).ToArray();
        Assert.NotEmpty(near);
        Assert.All(near, g =>
        {
            Assert.True(g.Blade.Patch.X - g.Tile.X < 0.42f);
            Assert.NotEqual(GrassForm.Tall, g.Blade.Form);
            var untrimmed = Grass(map, g.Tile, default).Single(b => b.Patch.X == g.Blade.Patch.X && b.Patch.Y == g.Blade.Patch.Y);
            Assert.True(g.Blade.Patch.Size < untrimmed.Patch.Size);
        });
        Assert.Contains(pairs, g => g.Blade.Form == GrassForm.Tall);
    }

    [Fact]
    public void WoodlandAndFreshwater_FollowExploredEdgesOnly()
    {
        var map = TestWorld.Create("A.........B", "...........", "...........").Map;
        var tile = new MapPosition(5, 1);
        var neighbour = tile.Offset(0, -1);
        var empty = new Dictionary<MapPosition, int>();
        var woods = new Dictionary<MapPosition, CoverEdge> { [neighbour] = CoverEdge.Woods };
        CoverSite Site(bool explored) => CoverSite.At(map, tile, empty, woods, p => explored || p != neighbour);
        var hidden = Site(false);
        var wood = PlantCommunities.At(map, tile, Site(true));
        Assert.True(wood.Habitat is Habitat.Ferns or Habitat.Brambles or Habitat.Litter);
        map.SetRiver(neighbour, RiverType.Clear);
        Assert.Equal(hidden, Site(false));
        Assert.Equal(Habitat.Bank, PlantCommunities.At(map, tile, Site(true)).Habitat);
        map.SetRiver(neighbour, RiverType.None);
        Assert.Equal(wood, PlantCommunities.At(map, tile, Site(true)));

        map.SetRoad(tile, RoadType.Dirt);
        Assert.Empty(Grass(map, tile, Site(true)));
        Assert.Empty(Scatter(map, tile, Site(true)));
        map.SetRoad(tile, RoadType.None);
        map.SetRiver(tile, RiverType.Muddy);
        Assert.Empty(Grass(map, tile, Site(true)));
        Assert.Empty(Scatter(map, tile, Site(true)));
    }

    [Fact]
    public void Hills_ExposeStoneWhileHollowsShelterTallerGrass()
    {
        var map = new AdventureMap(16, 16);
        var hollow = new CoverSite { Relief = -0.11f };
        var crest = new CoverSite { Relief = 0.11f };
        var steep = new CoverSite { Slope = 1f, DownX = -1f };
        var tile = new MapPosition(2, 3);
        Assert.Equal(Habitat.Moss, PlantCommunities.At(map, tile, hollow).Habitat);
        Assert.Equal(Habitat.Dry, PlantCommunities.At(map, tile, crest).Habitat);
        Assert.Equal(Habitat.Gravel, PlantCommunities.At(map, tile, steep).Habitat);
        GrassBladePatch[] All(CoverSite site) => map.Positions(0).SelectMany(p => Grass(map, p, site)).ToArray();
        var low = All(hollow);
        var high = All(crest);
        Assert.Empty(All(steep));
        Assert.True(low.Length > high.Length);
        Assert.True(low.Average(g => g.Patch.Size) > high.Average(g => g.Patch.Size));
    }

    [Theory]
    [InlineData(TerrainType.Grass, GrassForm.Meadow)]
    [InlineData(TerrainType.ForestFloor, GrassForm.Woodland)]
    [InlineData(TerrainType.Highlands, GrassForm.Highland)]
    [InlineData(TerrainType.Swamp, GrassForm.Sedge)]
    [InlineData(TerrainType.Dirt, GrassForm.Dry)]
    [InlineData(TerrainType.Tundra, GrassForm.Tundra)]
    public void LocalBlades_AreRepeatableAndFitTheHabitat(TerrainType terrain, GrassForm expected)
    {
        var map = new AdventureMap(16, 16, fill: terrain);
        var roots = map.Positions(0).SelectMany(p => Grass(map, p, default)).ToArray();
        Assert.Equal(roots, map.Positions(0).SelectMany(p => Grass(map, p, default)));
        Assert.Contains(roots, g => g.Form == expected);
        Assert.All(roots, g =>
        {
            Assert.InRange(g.Patch.Shade, 0f, 1f);
            Assert.InRange(g.Patch.Size, 0.1f, 1.35f);
        });
    }

    [Fact]
    public void NamedColonies_StayInsideTheirHabitatAndFootprint()
    {
        CoverSite[] sites =
        [
            default, new() { North = CoverEdge.Woods }, new() { West = CoverEdge.Shore },
            new() { South = CoverEdge.Stone, Relief = 0.04f }, new() { Slope = 0.7f, DownY = 1 },
        ];
        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            var map = new AdventureMap(16, 16, fill: terrain);
            var pools = Enum.GetValues<ClutterKind>().ToDictionary(k => k, k => GroundCover.Models(terrain, k).ToHashSet());
            foreach (var site in sites)
            {
                foreach (var p in map.Positions(0).SelectMany(tile => Scatter(map, tile, site)))
                {
                    if (p.Model is not { } model)
                    {
                        continue;
                    }

                    Assert.InRange(p.Piece.X, -GroundClutter.Spread, GroundClutter.Spread);
                    Assert.InRange(p.Piece.Y, -GroundClutter.Spread, GroundClutter.Spread);
                    Assert.InRange(p.Piece.Scale, 0.45f, 1.65f);
                    if (terrain == TerrainType.Grass && model == "clutter_wood_fern")
                    {
                        Assert.True((site.Edges & CoverEdge.Woods) != 0);
                    }
                    else
                    {
                        Assert.Contains(model, pools[p.Piece.Kind]);
                    }
                }
            }
        }
    }
}
