using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The nature catalog and the look it gives the scenery (ADR-554): every model made for several grounds and there on disk, every dressed row
/// drawn on each of its grounds, the same piece looking the same every time, each model within a tenth of its size and turned at random (one
/// made to be seen from the front within 45° of the way it lies, one larger than a tile along its footprint), woods mixed by stands.
/// </summary>
public class SceneryArtTests
{
    private static readonly SceneryArt Art = SceneryArt.Default;

    private static MapObjectDefinition Row(string id) => MapObjectCatalog.Default.Get(id);

    [Theory]
    [InlineData(BuiltInMapObjects.Arena)]
    [InlineData(BuiltInMapObjects.DragonCity)]
    public void LargerSitesLeaveTheOlderWalkInApproachClear(string id)
    {
        var current = Row(id);
        var legacy = BuiltInMapObjects.Legacy(current);
        Assert.True(current.Footprint.IsAdjacent);
        Assert.False(legacy.Footprint.IsAdjacent);
        Assert.Equal(1.1f, MapObjectScale.AfterFit(current));
        Assert.Equal(1f, MapObjectScale.AfterFit(legacy));
    }

    [Fact]
    public void ResourceSitesTurnBothWaysAndStayClearOfTheApproach()
    {
        var turns = Enumerable.Range(0, 20).Select(x => ResourceModelLayout.SiteDegrees(new MapPosition(x, 6))).ToHashSet();
        Assert.True(turns.SetEquals([-15f, 15f]));
        var body = BuiltInMapObjects.MineFootprint;
        Assert.True(body.IsAdjacent);
        Assert.Equal(BuiltInMapObjects.OutsideMineFootprint.Height - 1, body.Height);
        foreach (var turn in turns)
        {
            var (sin, cos) = MathF.SinCos(turn * MathF.PI / 180f);
            foreach (var x in new[] { -ResourceModelLayout.YardWidth / 2, ResourceModelLayout.YardWidth / 2 })
            {
                foreach (var z in new[] { -ResourceModelLayout.YardDepth / 2, ResourceModelLayout.YardDepth / 2 })
                {
                    Assert.True(MathF.Abs((x * cos) - (z * sin)) <= body.Width / 2f);
                    Assert.True(MathF.Abs((x * sin) + (z * cos)) <= body.Height / 2f);
                }
            }
        }
    }

    private static IReadOnlyList<DressedModel> Dress(AdventureMap map, string id, int x, int y, Orientation orientation = default)
    {
        var definition = Row(id);
        return SceneryDressing.Of(map, definition, new MapPosition(x, y), definition.Footprint.Oriented(orientation), orientation);
    }

    [Theory]
    [InlineData("scenery_landmark_cold_spring")]
    [InlineData("scenery_landmark_frost_hollow")]
    [InlineData("scenery_landmark_bearberry_bank")]
    [InlineData("scenery_landmark_sootthorn_brake")]
    [InlineData("scenery_landmark_burial_gate")]
    [InlineData("obstacle_cotton_hummock")]
    [InlineData("scenery_landmark_blister_field")]
    [InlineData("scenery_landmark_cave_pearls")]
    [InlineData("scenery_landmark_cinderwood_stump")]
    [InlineData("scenery_landmark_crows_nest")]
    [InlineData("scenery_landmark_hoarfrost_thicket")]
    [InlineData("scenery_landmark_red_winterberries")]
    [InlineData("obstacle_roped_lava")]
    [InlineData("obstacle_sea_cobbles")]
    [InlineData("scenery_landmark_blue_crystal_spray")]
    [InlineData("clutter_frost_rosette")]
    [InlineData("clutter_rubble_heath")]
    [InlineData("clutter_clay_scales")]
    [InlineData("clutter_halite_crust")]
    [InlineData("clutter_split_shale")]
    [InlineData("scenery_landmark_cairn_of_the_north")]
    [InlineData("scenery_landmark_three_sisters")]
    [InlineData("scenery_volcano_large_fire_caldera")]
    public void ReviewedOriginalsUseTheirOwnMeshes(string model)
    {
        Assert.Null(TerrainArt.For(model));
        Assert.Null(ScreeArt.For(model));
        Assert.Null(MaterialCatalog.Default.For(model));
        var folder = model.Split('_')[0] switch { "scenery" => "scenery", "clutter" => "clutter", _ => "nature" };
        var path = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models", folder);
        Assert.True(File.Exists(Path.Combine(path, model + ".glb")));
        if (folder != "scenery")
            Assert.True(File.Exists(Path.Combine(path, "256", model + ".glb")));
    }

    [Theory]
    [InlineData("obstacle_lichen_crown", "obstacle_riven_tor", "nature")]
    [InlineData("obstacle_moss_matriarch", "obstacle_bald_cypress", "nature")]
    [InlineData("clutter_ochre_gravel", "scenery_shingle", "scenery")]
    [InlineData("scenery_landmark_slack_mountain", "scenery_erratics", "scenery")]
    public void SharedModelsKeepTheirOwnFitAndFinish(string key, string mesh, string folder)
    {
        var art = Assert.IsType<ScreeArt>(ScreeArt.For(key));
        Assert.Equal(mesh, art.Mesh);
        Assert.True(art.Width > 0 && art.Height > 0 && art.Depth > 0);
        var path = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models", folder);
        Assert.True(File.Exists(Path.Combine(path, art.Mesh + ".glb")));
        var albedo = folder == "scenery" ? art.Texture : "textures/" + art.Texture + "_albedo.png";
        Assert.True(File.Exists(Path.Combine(path, albedo)));
    }

    [Fact]
    public void FittedFamiliesKeepDistinctFinishesAtBothResolutions()
    {
        var root = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models");
        var models = Art.Models.Select(m => m.Model).Concat(SceneryVariants.All.Select(v => v.Model)).Distinct();
        var fitted = models.Select(ScreeArt.For).OfType<ScreeArt>()
            .Where(a => a.Texture.EndsWith("_albedo.png", StringComparison.Ordinal)).GroupBy(a => a.Mesh);
        foreach (var group in fitted)
        {
            if (group.Key is not ("scenery_knolls" or "scenery_hummock"))
                Assert.True(group.Count() > 1, group.Key);
            Assert.Equal(group.Count(), group.Select(a => a.Texture).Distinct().Count());
            var folder = group.Key.StartsWith("tree_", StringComparison.Ordinal) ? "nature" : "scenery";
            var geometry = Path.Combine(root, folder, group.Key + ".glb");
            Assert.True(File.Exists(geometry), group.Key);
            Assert.Contains("import_script/path=\"res://shared/models/nature_tiers.gd\"", File.ReadAllLines(geometry + ".import"));
            Assert.False(File.Exists(Path.Combine(root, folder, "256", group.Key + ".glb")), group.Key);
            foreach (var tier in new[] { "", "256" })
            {
                foreach (var art in group)
                {
                    Assert.True(File.Exists(Path.Combine(root, "scenery", tier, art.Texture)), art.Texture);
                    Assert.True(art.Width > 0 && art.Height > 0 && art.Depth > 0);
                }
            }
        }
    }

    [Theory]
    [InlineData("scenery_landmark_glass_fault", "crag_deep")]
    [InlineData("scenery_landmark_glacial_stone_arch", "crag_cold")]
    [InlineData("scenery_landmark_first_dolmen", "crag_green")]
    [InlineData("scenery_landmark_rootbound_cairn", "drift_wet")]
    [InlineData("scenery_landmark_ore_loading_dock", "adit_slate")]
    [InlineData("scenery_landmark_timber_crib", "adit_rust")]
    [InlineData("scenery_landmark_blighted_cleft_boulders", "blighted_cleft_boulders_albedo")]
    [InlineData("scenery_ruins_small_fire", "crag_fire")]
    [InlineData("scenery_pillars_large_deep_crystals", "crag_deep_crystals")]
    [InlineData("scenery_pillars_large_fire_crystals", "crag_fire_crystals")]
    [InlineData("scenery_fissure_short_dry", "drift_dry")]
    [InlineData("scenery_crater_medium_deep_sinkhole", "crag_deep_crystals")]
    public void SharedFinishesMatchTheMeshTextureLayout(string name, string finish)
    {
        Assert.Equal($"textures/{finish}.png", TerrainArt.For(name)?.Texture);
    }

    [Fact]
    public void LavaRiftsAndBrokenCalderaUseTheirOwnGlowLayouts()
    {
        var mountain = TerrainArt.For("scenery_mountain_large_fire")!;
        Assert.Equal("textures/crag_fire.png", mountain.Texture);
        Assert.Null(mountain.EmissionTexture);
        foreach (var size in new[] { "short", "long", "down" })
        {
            var fissure = TerrainArt.For($"scenery_fissure_{size}_fire")!;
            Assert.Equal("textures/drift_fire.png", fissure.Texture);
            Assert.Equal(TerrainArt.FissureEmission, fissure.EmissionTexture);
        }

        var caldera = ScreeArt.For("scenery_landmark_broken_caldera")!;
        Assert.Equal("textures/wall_fire.png", caldera.Texture);
        Assert.Equal(TerrainArt.RiftEmission, caldera.EmissionTexture);
        Assert.NotEqual(TerrainArt.RiftEmission, TerrainArt.FissureEmission);
        var root = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models/scenery");
        Assert.True(File.Exists(Path.Combine(root, TerrainArt.RiftEmission)));
        Assert.True(File.Exists(Path.Combine(root, TerrainArt.FissureEmission)));
        Assert.False(File.Exists(Path.Combine(root, "textures/rift_fire.png")));
    }

    [Fact]
    public void SharedLandmarks_KeepTheirFootprintsAndUseTerrainFinishes()
    {
        var folder = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models/scenery");
        var groups = SceneryVariants.All.Where(v => TerrainArt.For(v.Model) is not null)
            .GroupBy(v => TerrainArt.For(v.Model)!.Mesh).ToDictionary(g => g.Key, g => g.ToArray());
        Assert.Equal(10, groups["scenery_tor"].Length);
        Assert.Equal(8, groups["scenery_arch"].Length);
        Assert.Equal(8, groups["scenery_talus"].Length);
        Assert.Equal(9, groups["scenery_pillars_large_cold"].Length);
        Assert.Equal(5, groups["scenery_mire_medium_wet"].Length);
        Assert.Equal(5, groups["scenery_mire_large_wet"].Length);
        Assert.Equal(5, groups["scenery_pond_large_wet"].Length);
        Assert.Equal(4, groups["scenery_double_arch"].Length);
        Assert.Equal(8, groups["scenery_fins"].Length);
        Assert.Equal(2, groups["scenery_column_ring"].Length);
        Assert.Equal(4, groups["scenery_wave"].Length);
        Assert.Equal(5, groups["scenery_terrace"].Length);
        Assert.Equal(5, groups["scenery_ledges"].Length);
        Assert.Equal(4, groups["scenery_boulder"].Length);
        Assert.Equal(7, groups["scenery_cleft"].Length);
        Assert.Equal(2, groups["scenery_ore_crib"].Length);
        Assert.Equal(2, groups["scenery_dolmen"].Length);
        Assert.Equal(2, groups["scenery_windfall"].Length);
        Assert.Equal(5, groups["scenery_erratics"].Length);
        Assert.Equal(3, groups["scenery_river_stones"].Length);
        Assert.Equal(3, groups["scenery_river_sedge"].Length);
        Assert.Equal(10, groups["scenery_crater_medium_dead"].Length);
        Assert.Equal(10, groups["scenery_crater_large_dead"].Length);
        Assert.Equal(7, groups["scenery_ruins_small_cold"].Length);
        Assert.Equal(8, groups["scenery_ruins_medium_fire"].Length);
        Assert.Equal(8, groups["scenery_ruins_large_cold"].Length);
        Assert.Equal(7, groups["scenery_mound_large_cold"].Length);
        Assert.Equal(5, groups["scenery_lake_medium_wet"].Length);
        Assert.Equal(4, groups["scenery_fissure_down_fire"].Length);
        Assert.Equal(5, groups["scenery_mountain_medium_deep"].Length);
        Assert.Equal(4, groups["scenery_mountain_large_dry"].Length);
        Assert.Equal(3, groups["scenery_ruins_large_dry_tower"].Length);
        Assert.Equal(5, groups["scenery_fissure_short_fire"].Length);
        Assert.Equal(4, groups["scenery_pressure_ridge"].Length);
        Assert.Equal(6, groups["scenery_paired_stones"].Length);
        Assert.Single(groups["scenery_mineral_spring"]);
        Assert.Equal(3, groups["scenery_mine_portal"].Length);
        Assert.Equal(3, groups["scenery_erosion_arch"].Length);
        Assert.Single(groups["scenery_slab_cairn"]);
        Assert.Equal(4, groups["scenery_glacial_erratic"].Length);
        Assert.Equal(3, groups["scenery_shelf_rock"].Length);
        Assert.Equal(2, groups["scenery_ice_ravine"].Length);
        Assert.Single(groups["scenery_quartz_fan"]);
        Assert.Equal(3, groups["scenery_fungus_ring"].Length);
        Assert.Single(groups["scenery_stone_trio"]);
        Assert.Equal(3, groups["scenery_spring_basin"].Length);
        Assert.Equal(3, groups["scenery_spire_grove"].Length);
        Assert.Equal(3, groups["scenery_fault"].Length);
        Assert.Equal(5, groups["scenery_lake_large_wet"].Length);
        Assert.Equal(3, groups["scenery_mountain_medium_dry"].Length);
        Assert.Equal(3, groups["scenery_ruins_small_dry_tower"].Length);
        Assert.Equal(3, groups["scenery_ruins_medium_dry_tower"].Length);
        Assert.Equal(4, groups["scenery_mountain_large_fire"].Length);
        Assert.Equal(6, groups["scenery_mountain_small_dry"].Length);
        Assert.Equal(8, groups["scenery_fissure_long_fire"].Length);
        Assert.True(File.Exists(Path.Combine(folder, "textures/rift_emission.png")));
        foreach (var (mesh, variants) in groups)
        {
            Assert.True(File.Exists(Path.Combine(folder, mesh + ".glb")), mesh);
            var mask = variants[0].Definition.Footprint.Rows;
            var finishes = new HashSet<string>();
            foreach (var variant in variants)
            {
                var art = TerrainArt.For(variant.Model)!;
                Assert.True(File.Exists(Path.Combine(folder, art.Texture)), art.Texture);
                if (mesh.StartsWith("scenery_mountain_", StringComparison.Ordinal) ||
                    mesh.StartsWith("scenery_pillars_", StringComparison.Ordinal) ||
                    mesh.StartsWith("scenery_ruins_", StringComparison.Ordinal))
                    Assert.StartsWith("textures/crag_", art.Texture, StringComparison.Ordinal);
                if (mesh.StartsWith("scenery_fissure_", StringComparison.Ordinal) ||
                    mesh.StartsWith("scenery_mound_", StringComparison.Ordinal))
                    Assert.StartsWith("textures/drift_", art.Texture, StringComparison.Ordinal);
                if (art.Texture.StartsWith("textures/crag_", StringComparison.Ordinal) ||
                    art.Texture.StartsWith("textures/drift_", StringComparison.Ordinal))
                {
                    Assert.True(File.Exists(Path.Combine(folder, "256", art.Texture)), art.Texture);
                    if (art.Texture != "textures/drift_fire.png")
                        Assert.Null(art.EmissionTexture);
                }
                var footprint = variant.Definition.Footprint;
                Assert.Equal(mask, footprint.Rows);
                Assert.Equal(mask, footprint.Oriented(new Orientation(art.Degrees / 90, art.Mirror)).Rows);
                finishes.Add(art.Texture);
            }

            if (variants.Length > 1)
                Assert.True(finishes.Count > 1, mesh);
        }
    }

    [Fact]
    public void WallVariants_ShareOneSegmentAlignedWithEveryBlockedCell()
    {
        var folder = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models/scenery");
        var walls = SceneryVariants.All.Where(v => v.Row.StartsWith("scenery.wall.", StringComparison.Ordinal)).ToList();
        Assert.Equal(80, walls.Count);
        Assert.True(File.Exists(Path.Combine(folder, WallArt.Segment + ".glb")));
        var textures = new HashSet<string>();
        foreach (var variant in walls)
        {
            var wall = Assert.IsType<WallArt>(WallArt.For(variant.Model));
            Assert.StartsWith("textures/crag_", wall.Texture, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(folder, "256", wall.Texture)), wall.Texture);
            Assert.True(File.Exists(Path.Combine(folder, wall.Texture)), wall.Texture);
            textures.Add(wall.Texture);
            Assert.Equal(variant.Definition.Footprint.OccupiedCells.Select(c => (c.Dx, c.Dy)), wall.Cells);
            foreach (var (a, b) in wall.Cells.Zip(wall.Cells.Skip(1)))
            {
                Assert.Equal(b.X - a.X, (int)MathF.Round(MathF.Cos(wall.Angle)));
                Assert.Equal(b.Z - a.Z, (int)MathF.Round(MathF.Sin(wall.Angle)));
                Assert.Equal(b.X - a.X, wall.SegmentLength * MathF.Cos(wall.Angle), 5);
                Assert.Equal(b.Z - a.Z, wall.SegmentLength * MathF.Sin(wall.Angle), 5);
            }
        }

        Assert.Equal(8, textures.Count);
    }

    [Theory]
    [InlineData("haven", TerrainType.Grass)]
    [InlineData("inferno", TerrainType.Lava)]
    [InlineData("academy", TerrainType.Snow)]
    [InlineData("stronghold", TerrainType.Rough)]
    [InlineData("sylvan", TerrainType.ForestFloor)]
    [InlineData("swamp-bestiary", TerrainType.ShallowWater)]
    [InlineData("dungeon", TerrainType.Subterranean)]
    [InlineData("necropolis", TerrainType.CursedLands)]
    public void RegionalVillagesKeepTheirSilhouetteWhenRotated(string faction, TerrainType ground)
    {
        var id = "scenery.hamlet.faction-" + faction;
        var map = new AdventureMap(12, 12, fill: ground);
        Assert.Contains(ground, Row(id).Terrains);
        Assert.Equal(9, Row(id).Footprint.OccupiedCells.Count);
        var piece = Assert.Single(Dress(map, id, 3, 3, new Orientation(1)));
        Assert.Equal("village_" + faction.Replace('-', '_'), piece.Model.Model);
        Assert.Equal((1f, 1f), (piece.X, piece.Y));
        Assert.InRange(Math.Abs(piece.Turn - .25f) * 360, 2.99f, BuildingLayout.MaxDegrees + .001f);
        Assert.Equal(ground == TerrainType.ShallowWater ? ScenerySeat.Waterline : ScenerySeat.Ground, piece.Model.Seat);
        Assert.False(piece.Model.Sways);
    }

    [Fact]
    public void EveryWalkableGroundHasAnOutcropAndAnOrientedMountain()
    {
        var formations = Art.Models.Where(m => m.Row?.Contains(".authored-", StringComparison.Ordinal) == true).ToArray();
        foreach (var ground in Enum.GetValues<TerrainType>().Where(t => TerrainCatalog.Default.IsPassable(t)))
        {
            var choices = formations.Where(m => m.Suits(ground)).ToArray();
            Assert.Contains(choices, m => m.Model.StartsWith("tor_", StringComparison.Ordinal));
            Assert.Contains(choices, m => m.Model.StartsWith("peak_", StringComparison.Ordinal));
        }

        foreach (var model in formations)
        {
            var def = Row(model.Row!);
            Assert.Equal(model.Model is "wild_pine_black" or "wild_pine_gale" or "wild_pine_young" or "wild_pine_rime"
                or "wild_under_bracken" or "wild_under_fern" or "wild_under_stool"
                or "cropland_bloom" or "cropland_pear" or "cropland_russet" or "cropland_split"
                or "cropland_shoots" or "cropland_rye" or "cropland_lodged", model.Sways);
            Assert.Equal(model.Suits(TerrainType.ShallowWater) ? ScenerySeat.Waterline : ScenerySeat.Ground, model.Seat);
            if (!model.Model.StartsWith("peak_", StringComparison.Ordinal)) continue;
            Assert.Equal(["BBB", "BBB", "BB."], def.Footprint.Rows);
            var map = new AdventureMap(9, 9, fill: model.Terrains[0]);
            for (var turn = 0; turn < 4; turn++)
            {
                var placed = Assert.Single(Dress(map, def.Id, 3, 3, new Orientation(turn, mirrored: true)));
                Assert.True(placed.Mirrored);
                Assert.Equal(model, placed.Model);
                var delta = placed.Turn - turn * .25f;
                Assert.InRange(Math.Abs(delta - MathF.Round(delta)), 0f, SceneryDressing.LyingJitter + .0001f);
            }
        }
    }

    [Theory]
    [InlineData("ice", TerrainType.Ice, 6)]
    [InlineData("moot", TerrainType.StoneCircles, 4)]
    [InlineData("coal", TerrainType.CoalMine, 4)]
    [InlineData("lava", TerrainType.Lava, 4)]
    [InlineData("shore", TerrainType.Beach, 4)]
    public void RegionalObstacles_KeepTheirOwnArtOnEachCompatibleGround(string region, TerrainType home, int count)
    {
        var models = Art.Models.Where(m => m.Model.StartsWith($"regional_{region}_", StringComparison.Ordinal)).ToArray();
        Assert.Equal(count, models.Length);
        foreach (var model in models)
        {
            var definition = Row(model.Row!);
            Assert.Contains(home, definition.Terrains);
            Assert.False(definition.Footprint.HasVisit);
            foreach (var ground in definition.Terrains)
            {
                var map = new AdventureMap(9, 9, fill: ground);
                var piece = Assert.Single(Dress(map, definition.Id, 3, 3, new Orientation(1, mirrored: true)));
                Assert.Equal(model, piece.Model);
                Assert.Equal(definition.Footprint.OccupiedCells.Count > 1, piece.Mirrored);
                Assert.Equal(ScenerySeat.Ground, piece.Model.Seat);
            }
        }
    }

    [Fact]
    public void WildDetailsKeepTheirOwnArtAndTurnWithTheirBlockedCells()
    {
        var models = Art.Models.Where(m => m.Model.StartsWith("wild_", StringComparison.Ordinal)).ToArray();
        Assert.Equal(39, models.Length);
        foreach (var model in models)
        {
            var definition = Row(model.Row!);
            Assert.False(definition.Footprint.HasVisit);
            var longPiece = definition.Footprint.OccupiedCells.Count > 1;
            Assert.Equal(longPiece ? SceneryFacing.Front : SceneryFacing.Any, model.Facing);
            foreach (var ground in definition.Terrains)
            {
                var map = new AdventureMap(9, 9, fill: ground);
                var piece = Assert.Single(Dress(map, definition.Id, 3, 3, new Orientation(1, mirrored: true)));
                Assert.Equal(model, piece.Model);
                Assert.Equal(longPiece, piece.Mirrored);
                if (longPiece) Assert.InRange(Math.Abs(piece.Turn - .25f), 0, SceneryDressing.LyingJitter);
            }
        }
    }

    [Fact]
    public void SeasonalPlotsKeepTheOriginalBlockedCellsWhenTurned()
    {
        var models = Art.Models.Where(m => m.Model.StartsWith("cropland_", StringComparison.Ordinal)).ToArray();
        Assert.Equal(10, models.Length);
        foreach (var model in models)
        {
            var original = model.Model is "cropland_pear" or "cropland_russet" or "cropland_bloom" or "cropland_split"
                ? "scenery.farmyard.harvest-apple-tree" : "scenery.farmyard.harvest-wheat";
            var definition = Row(model.Row!);
            Assert.False(definition.Footprint.HasVisit);
            Assert.Equal(Row(original).Footprint.Rows, definition.Footprint.Rows);
            Assert.Equal(definition.Footprint.Width == 3, SceneryContact.IsField(definition.Id));
            Assert.Equal(definition.Footprint.Width == 2, SceneryContact.IsOrchard(definition.Id));
            foreach (var ground in definition.Terrains)
            {
                var map = new AdventureMap(9, 9, fill: ground);
                var piece = Assert.Single(Dress(map, definition.Id, 3, 3, new Orientation(1, mirrored: true)));
                Assert.Equal(model, piece.Model);
                Assert.True(piece.Mirrored);
                Assert.Equal(ScenerySeat.Ground, piece.Model.Seat);
            }
        }
    }

    [Fact]
    public void OnlyFreeStandingPlantsSwayInFarmyards()
    {
        var crops = Art.Models.Where(m => m.Model.StartsWith("farm_", StringComparison.Ordinal)).ToList();
        Assert.Equal(11, crops.Count);
        Assert.Equal(["farm_apple_tree", "farm_cherry_tree", "farm_sunflowers", "farm_wheat"],
            crops.Where(m => m.Sways).Select(m => m.Model).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void EveryModel_SuitsTwoGroundsOrMore_AndItsFileIsThere()
    {
        Assert.NotEmpty(Art.Models);
        var root = Root();
        Assert.All(Art.Models, m =>
        {
            Assert.True(m.Terrains.Count >= 2, $"{m.Model} suits {m.Terrains.Count} ground");
            var mesh = ScreeArt.For(m.Model)?.Mesh ?? m.Model;
            var folder = mesh.StartsWith("scenery_", StringComparison.Ordinal) ? "scenery" : m.Folder;
            Assert.True(File.Exists(Path.Combine(root, "src/Godot/EternalWars.Godot.Assets/models", folder, mesh + ".glb")), $"{mesh}.glb is missing");
        });
    }

    [Fact]
    public void EveryRowOfItsOwn_IsARow_AndEveryDressedRow_IsDrawnOnEachOfItsGrounds()
    {
        Assert.All(Art.Models.Where(m => m.Row is not null), m => Assert.True(MapObjectCatalog.Default.TryGet(m.Row!, out _), m.Row));
        foreach (var definition in MapObjectCatalog.Default.OfKind(MapObjectKind.Scenery).Where(d => SceneryDressing.Dresses(d)))
        {
            foreach (var terrain in definition.Terrains)
            {
                var map = new AdventureMap(12, 12, fill: terrain);
                Assert.True(SceneryDressing.Of(map, definition, new MapPosition(3, 3), definition.Footprint, default).Count > 0, $"{definition.Id} on {terrain}");
            }
        }
    }

    [Fact]
    public void APiece_LooksTheSameEveryTime_EachModelWithinATenthOfItsSize()
    {
        var map = new AdventureMap(20, 20, fill: TerrainType.ForestFloor);

        var first = Dress(map, "scenery.forest.large", 4, 4);
        Assert.Equal(first, Dress(map, "scenery.forest.large", 4, 4));
        Assert.NotEqual(first, Dress(map, "scenery.forest.large", 9, 4));
        Assert.True(first.Count >= Row("scenery.forest.large").Footprint.OccupiedCells.Count); // a tree a cell, and more where four meet
        Assert.All(first.Where(m => m.Model.Role == SceneryRole.Tree), m => Assert.InRange(m.Size, 0.85f * 0.9f, 1.1f));

        var mushrooms = Enumerable.Range(0, 40).SelectMany(i => Dress(map, "scenery.mushrooms.small", i % 20, i / 20)).ToList();
        Assert.All(mushrooms, m => Assert.InRange(m.Size, 1 - SceneryDressing.SizeJitter, 1 + SceneryDressing.SizeJitter));
        Assert.All(mushrooms, m => Assert.Equal(1f, m.Brightness));
        Assert.True(mushrooms.Select(m => m.Size).Distinct().Count() > 20);
        Assert.True(mushrooms.Select(m => (int)(m.Turn * 8)).Distinct().Count() >= 6, "turned every way");
    }

    [Fact]
    public void TheGroveFixture_HasStableContrastingTreeValues()
    {
        var map = new AdventureMap(24, 20, fill: TerrainType.Grass);
        float Tree(int x, int y) => Dress(map, "scenery.tree.small", x, y).First(m => m.Model.Role == SceneryRole.Tree).Brightness;
        Assert.Equal(0.951016f, Tree(7, 9), 5);
        Assert.Equal(1.041619f, Tree(12, 11), 5);
    }

    [Theory]
    [InlineData("scenery.tree.small", SceneryRole.Tree)]
    [InlineData("scenery.bush.small", SceneryRole.Shrub)]
    [InlineData("scenery.dead-tree.small", SceneryRole.DeadTree)]
    public void WoodyScenery_HasBoundedPerPlacementBrightness_InEitherLoadOrder(string row, SceneryRole role)
    {
        var map = new AdventureMap(20, 20, fill: TerrainType.ForestFloor);
        float Brightness(int i) => Dress(map, row, i % 20, i / 20).First(m => m.Model.Role == role).Brightness;

        var values = Enumerable.Range(0, 400).Select(Brightness).ToArray();
        for (var i = values.Length - 1; i >= 0; i--)
        {
            Assert.Equal(values[i], Brightness(i));
        }

        Assert.All(values, value => Assert.InRange(value, 0.95f, 1.05f));
        Assert.Contains(values, value => value < 0.955f);
        Assert.Contains(values, value => value > 1.045f);
    }

    [Fact]
    public void AFrontFacingModel_TurnsWithin45Degrees_OfTheWayItsPieceLies()
    {
        var map = new AdventureMap(30, 30, fill: TerrainType.Highlands);
        var front = Art.Models.Single(m => m.Model == "rural_warp_loom");

        foreach (var turns in new[] { 0, 1, 3 })
        {
            var drawn = Enumerable.Range(0, 60).Select(i => Assert.Single(Dress(map, front.Row!, i % 30, i / 30, new Orientation(turns)))).ToList();
            Assert.All(drawn, d => Assert.True(Off(d.Turn, turns / 4f) <= SceneryDressing.FrontJitter + 1e-4f, $"{d.Turn} for {turns}"));
            Assert.All(drawn, d => Assert.Equal(1f, d.Brightness));
            Assert.True(drawn.Max(d => Off(d.Turn, turns / 4f)) > SceneryDressing.FrontJitter / 2, "not all the same way");
        }
    }

    [Fact]
    public void LivingTrees_GrowAfterFittingIncludingObstacleArt()
    {
        Assert.All(Art.Models.Where(m => m.Role == SceneryRole.Tree), m => Assert.Equal(1.1f, m.TreeGrowth));
        Assert.All(Art.Models.Where(m => m.Role is SceneryRole.DeadTree or SceneryRole.Shrub or SceneryRole.Clutter),
            m => Assert.Equal(1f, m.TreeGrowth));
        foreach (var name in new[] { "wild_pine_black", "farm_apple_tree", "cropland_pear", "obstacle_flat_top", "obstacle_date_palm" })
            Assert.Equal(1.1f, Art.Models.Single(m => m.Model == name).TreeGrowth);
    }

    [Fact]
    public void HamletYards_KeepTheirFacingAndClearance()
    {
        var map = new AdventureMap(32, 32);
        var workshops = Art.Models.Where(m => m.Model.StartsWith("workshop_", StringComparison.Ordinal) && m.Scale > 0.9f).ToArray();
        Assert.Equal(8, workshops.Length);
        foreach (var workshop in workshops)
        {
            Assert.Equal(4, Row(workshop.Row!).Footprint.OccupiedCells.Count);
            for (var x = 0; x < 30; x++)
            {
                var piece = Assert.Single(Dress(map, workshop.Row!, x, 5, new Orientation(1, true)));
                Assert.True(piece.Mirrored);
                Assert.InRange(piece.Size, 0.96f, 1.04f);
                Assert.InRange(Off(piece.Turn, 0.25f) * 360, 0f, 6.001f);
            }
        }

        foreach (var id in new[] { "scenery.hamlet.charcoal-hut", "scenery.hamlet.woodcutter-lodge" })
        {
            Assert.Single(Row(id).Footprint.OccupiedCells);
            for (var x = 0; x < 30; x++)
            {
                var hut = Assert.Single(Dress(map, id, x, 5));
                Assert.InRange(Off(hut.Turn, 0f) * 360, 2.99f, BuildingLayout.MaxDegrees + 0.001f);
            }
        }
    }

    [Fact]
    public void AModelLargerThanATile_LiesAlongItsFootprint()
    {
        var map = new AdventureMap(40, 40, fill: TerrainType.Sand);
        var whale = Enumerable.Range(0, 30).Select(i => Assert.Single(Dress(map, "scenery.skeleton.leviathan", i, 5))).ToList();
        Assert.All(whale, d => Assert.True(Math.Min(Off(d.Turn, 0), Off(d.Turn, 0.5f)) <= SceneryDressing.LyingJitter + 1e-4f, $"{d.Turn}"));
        Assert.Contains(whale, d => Off(d.Turn, 0.5f) < 0.1f); // end for end now and then
        Assert.All(whale, d => Assert.Equal((2f, 1f), (d.X, d.Y))); // the middle of its 5 × 3 footprint

        var grass = new AdventureMap(40, 40, fill: TerrainType.Grass);
        var cottage = Enumerable.Range(0, 30).Select(i => Assert.Single(Dress(grass, "scenery.hamlet.hearth-cottage", i, 5, new Orientation(1)))).ToList();
        Assert.All(cottage, d => Assert.InRange(Off(d.Turn, 0.25f) * 360, 2.99f, BuildingLayout.MaxDegrees + 1e-4f));
        Assert.Contains(cottage, d => d.Turn > .25f);
        Assert.Contains(cottage, d => d.Turn < .25f);
        Assert.True(cottage.Max(d => Off(d.Turn, .25f)) * 360 > 12);
    }

    [Fact]
    public void Woods_AreMostlyTheirStandsSpecies_YetMixed()
    {
        var map = new AdventureMap(SceneryDressing.StandTiles * 2, SceneryDressing.StandTiles, fill: TerrainType.Grass);
        var trees = Enumerable.Range(0, SceneryDressing.StandTiles * SceneryDressing.StandTiles)
            .Select(i => Dress(map, "scenery.tree.small", i % SceneryDressing.StandTiles, i / SceneryDressing.StandTiles)
                .First(m => m.Model.Role == SceneryRole.Tree).Model.Model)
            .ToList();
        var counts = trees.GroupBy(t => t).Select(g => g.Count()).OrderDescending().ToList();

        Assert.True(counts[0] * 10 >= trees.Count * 4, $"the stand's first species: {counts[0]} of {trees.Count}");
        Assert.True(counts.Count >= 3, $"{counts.Count} species");
    }

    [Fact]
    public void SnowFollowsEachTreeAcrossTheEdgeOfAWood()
    {
        var map = new AdventureMap(10, 10, fill: TerrainType.Grass);
        map.SetTerrain(new MapPosition(3, 3), TerrainType.Snow);
        var trees = Dress(map, "scenery.tree.pair", 3, 3).Where(m => m.Model.Role == SceneryRole.Tree).OrderBy(m => m.X).ToArray();
        Assert.True(trees[0].SnowCovered);
        Assert.Contains(SceneryArt.Pine, trees[0].Model.Dresses);
        Assert.False(trees[1].SnowCovered);
        map.SetTerrain(new MapPosition(3, 3), TerrainType.Ice);
        var ice = Dress(map, "scenery.tree.small", 3, 3)[0];
        Assert.True(ice.SnowCovered);
        Assert.Contains(ice.Model, Art.Dressing(SceneryArt.Pine, TerrainType.Snow));
        Assert.True(Assert.Single(Dress(map, "scenery.treeline.pine-scour", 3, 3)).SnowCovered);
        map.SetTerrain(new MapPosition(3, 3), TerrainType.Tundra);
        Assert.False(Assert.Single(Dress(map, "scenery.treeline.pine-scour", 3, 3)).SnowCovered);
    }

    [Fact]
    public void APineRow_DrawsConifersWhereThereAreAny_ElseOtherTrees()
    {
        foreach (var terrain in Row("scenery.tree.pine-1").Terrains)
        {
            var map = new AdventureMap(10, 10, fill: terrain);
            var drawn = Dress(map, "scenery.tree.pine-1", 3, 3).First(m => m.Model.Role == SceneryRole.Tree).Model;
            Assert.Equal(Art.Dressing(SceneryArt.Pine, terrain).Count > 0, drawn.Dresses.Contains(SceneryArt.Pine));
        }
    }

    [Fact]
    public void TheCatalog_RefusesAModelForOneGround_AnUnknownRow_AnUnknownDressWord_AndAModelListedTwice()
    {
        var header = string.Join(",", SceneryArt.Columns);
        var scenery = MapObjectCatalog.Default.OfKind(MapObjectKind.Scenery);

        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tree,grass,,10,,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\nobstacle_x,obstacle,scenery.rock.nothing,,,,10,,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tree,grass; dirt,,10,,,\ntree_x,tree,,tree,grass; dirt,,10,,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tree,grass; dirt,,10,-1,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tre,grass; dirt,,10,,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\nclutter_x,clutter,,bones,grass; dirt,,10,,,\n", scenery));
        Assert.Equal(0.5f, SceneryArt.Parse($"{header}\ntree_x,tree,,tree,grass; dirt,,10,0.5,,\n", scenery).Models[0].Scale);
    }

    /// <summary>
    /// A model of shallow water stands by its waterline (ADR-561), and the catalog's stones are clutter of every ground they suit that stays
    /// still in the wind; a seat the table does not know is refused.
    /// </summary>
    [Fact]
    public void TheCatalog_ReadsASeat_AndStonyClutter_ItsWaterPiecesStandByTheirWaterline()
    {
        var header = string.Join(",", SceneryArt.Columns);
        var scenery = MapObjectCatalog.Default.OfKind(MapObjectKind.Scenery);

        Assert.Equal(ScenerySeat.Waterline, SceneryArt.Parse($"{header}\ntree_x,tree,,tree,swamp; shallow-water,,10,,waterline,\n", scenery).Models[0].Seat);
        Assert.Equal(ScenerySeat.Ground, SceneryArt.Parse($"{header}\ntree_x,tree,,tree,swamp; shallow-water,,10,,,\n", scenery).Models[0].Seat);
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tree,swamp; shallow-water,,10,,afloat,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\nclutter_x,clutter,,reed,swamp; shallow-water,,10,,waterline,\n", scenery));
        Assert.False(SceneryArt.Parse($"{header}\nclutter_x,clutter,,pebbles,tundra; snow,,10,,,\n", scenery).Models[0].Sways);

        var water = Art.Models.Where(m => m.Row?.StartsWith("scenery.backwater.", StringComparison.Ordinal) == true).ToList();
        Assert.NotEmpty(water);
        Assert.All(water, m => Assert.Equal(ScenerySeat.Waterline, m.Seat));
        Assert.All(Art.Models.Where(m => m.Seat == ScenerySeat.Waterline), m => Assert.Contains(TerrainType.ShallowWater, m.Terrains));
        Assert.True(Art.Dressing(SceneryArt.Pebbles, TerrainType.Tundra).Count >= 8);
    }

    /// <summary>
    /// A catalog clutter piece is drawn as its ground's tufts, flowers, reeds or stones (ADR-561, ADR-562), so each ground it lists draws one of
    /// those kinds: a desert poppy or a corpse fungus listed for ground without flowers would never show.
    /// </summary>
    [Fact]
    public void EveryCatalogClutterPiece_IsDrawnOnEachGroundItLists()
    {
        var kinds = new Dictionary<string, ClutterKind>
        {
            [SceneryArt.Tuft] = ClutterKind.Tuft, [SceneryArt.Flower] = ClutterKind.Flower, [SceneryArt.Reed] = ClutterKind.Reed,
            [SceneryArt.Pebbles] = ClutterKind.Pebbles,
        };
        var missing = Art.Models.Where(m => m.Role == SceneryRole.Clutter)
            .SelectMany(m => m.Terrains.Where(t =>
                GroundClutter.Look(t) is not { } look || !m.Dresses.Any(d => kinds.TryGetValue(d, out var k) && look.Kinds.Any(c => c.Kind == k)))
                .Select(t => $"{m.Model} on {t}"))
            .ToList();

        Assert.True(missing.Count == 0, string.Join(", ", missing));
    }

    /// <summary>How far apart two turns are, either way round, in turns.</summary>
    private static float Off(float turn, float from)
    {
        var d = Math.Abs(turn - from) % 1f;
        return Math.Min(d, 1 - d);
    }

    [Theory]
    [InlineData("pool_ice", "lake_cold")]
    [InlineData("adit", "adit_coal adit_rust adit_slate")]
    [InlineData("outcrop", "outcrop_cold outcrop_deep outcrop_fire outcrop_moor outcrop_wet")]
    [InlineData("spring_fire", "spring_fire")]
    [InlineData("terrace", "terrace_coal terrace_deepwater terrace_sulphur")]
    [InlineData("wall", "wall_cold wall_dead wall_fire wall_moor wall_wet")]
    [InlineData("wave", "wave_cooled wave_ice wave_molten")]
    public void AlternateFinishesHaveReliefAndBothTextureTiers(string family, string paints)
    {
        var root = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models/scenery");
        foreach (var paint in paints.Split(' '))
        {
            var albedo = $"textures/{paint}.png";
            var relief = TerrainArt.ReliefFor(albedo);
            Assert.Equal($"textures/{family}", relief);
            foreach (var tier in new[] { "", "256" })
            {
                foreach (var image in new[] { albedo, relief + "_normal.png", relief + "_orm.png" })
                {
                    var file = Path.Combine(root, tier, image);
                    Assert.True(File.Exists(file) && File.Exists(file + ".import"), file);
                }
            }
        }
    }

    [Theory]
    [InlineData("scenery_lake_medium_cold", "textures/pool_ice")]
    [InlineData("scenery_lake_medium_green", null)]
    [InlineData("scenery_landmark_broken_caldera", "textures/wall")]
    [InlineData("scenery_landmark_slack_mountain", "textures/adit")]
    [InlineData("scenery_landmark_ochre_erratic_field", null)]
    [InlineData("scenery_landmark_glacial_stone_arch", null)]
    public void ReliefFollowsThePlacementEvenWhenMeshesAreShared(string variant, string? expected)
    {
        var texture = ScreeArt.For(variant)?.Texture ?? TerrainArt.For(variant)?.Texture;
        Assert.NotNull(texture);
        Assert.Equal(expected, TerrainArt.ReliefFor(texture));
    }

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("EternalWars.sln not found above the test output.");
    }
}
