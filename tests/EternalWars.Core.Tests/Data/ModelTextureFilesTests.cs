using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using System.Text.Json;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// The models' texture sets on disk (ADR-552) against what <c>tools/model-textures.py</c> makes: every picture of the full set at most 1024 px,
/// and every larger external picture paired with a light import. Only scenes with embedded texture references need a light GLB. A model
/// added or changed without running the tool fails here. Pictures beside the models are checked (as the scenery's and the objects' are).
/// </summary>
[Trait("Category", "Guard")]
public class ModelTextureFilesTests
{
    private const string Models = "src/Godot/EternalWars.Godot.Assets/models";

    [Theory]
    [InlineData("building_post_windmill", 0f, 5.691f)]
    [InlineData("building_brook_mill", 2.046f, -0.191f)]
    public void MillTrianglesHaveOneAxleOrAreEntirelyFixed(string model, float x, float y)
    {
        var path = Path.Combine(SourceTree.Root, Models, "nature", model + ".glb");
        using var json = Json(path);
        Assert.NotNull(json);

        var bytes = File.ReadAllBytes(path);
        var start = 28 + BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
        var glb = json.RootElement;
        var surface = Assert.Single(glb.GetProperty("meshes")[0].GetProperty("primitives").EnumerateArray());
        var accessors = glb.GetProperty("accessors");
        var uv = accessors[surface.GetProperty("attributes").GetProperty("TEXCOORD_1").GetInt32()];
        Assert.Equal(5126, uv.GetProperty("componentType").GetInt32());
        Assert.Equal("VEC2", uv.GetProperty("type").GetString());
        int Offset(JsonElement a) => start + glb.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()].GetProperty("byteOffset").GetInt32()
            + (a.TryGetProperty("byteOffset", out var extra) ? extra.GetInt32() : 0);

        var first = Offset(uv);
        var moving = new bool[uv.GetProperty("count").GetInt32()];
        for (var i = 0; i < moving.Length; i++)
        {
            var at = first + (8 * i);
            var hub = new Vector2(BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(at)), BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(at + 4)));
            moving[i] = hub != Vector2.Zero;
            if (moving[i])
            {
                Assert.Equal(new Vector2(x, y), hub);
            }
        }

        var indices = accessors[surface.GetProperty("indices").GetInt32()];
        var offset = Offset(indices);
        var count = indices.GetProperty("count").GetInt32();
        var wide = indices.GetProperty("componentType").GetInt32() == 5125;
        bool Moves(int i) => moving[wide ? BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset + (4 * i)))
            : BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(offset + (2 * i)))];
        var rotating = 0;
        for (var i = 0; i < count; i += 3)
        {
            var turns = Moves(i);
            Assert.Equal(turns, Moves(i + 1));
            Assert.Equal(turns, Moves(i + 2));
            if (turns)
            {
                rotating++;
            }
        }

        Assert.InRange(rotating, 1, (count / 3) - 1);
    }

    [Fact]
    public void VisitablesHaveMapArtAndTheirModelsLeaveRoomForTheRider()
    {
        var root = Path.Combine(Root(), Models, "objects");
        var issues = new List<string>();
        var sites = BuiltInMapObjects.All.Concat(RegionalArchitecture.NeutralTownArt())
            .Where(d => d.Footprint.HasVisit && d.Id != BuiltInMapObjects.Monster && !d.ArtifactTier.HasValue);
        foreach (var (name, site) in sites.SelectMany(ModelsOf))
        {
            var path = Path.Combine(root, name + ".glb");
            if (!File.Exists(path) || !File.Exists(path + ".import"))
            {
                issues.Add(name + " lacks its mesh or import settings");
                continue;
            }

            using var model = Json(path);
            if (model is null) continue; // Git LFS pointer
            var glb = model.RootElement;
            // The obelisk uses the mine workshop but shares the same visit and vertex layout.
            if (site.Id != BuiltInMapObjects.Obelisk &&
                glb.GetProperty("asset").GetProperty("generator").GetString() != "Eternal Wars site-models") continue;
            Assert.Equal(name, glb.GetProperty("nodes")[0].GetProperty("name").GetString());
            var slots = glb.GetProperty("materials").EnumerateArray().Select(m => m.GetProperty("name").GetString()).ToArray();
            Assert.InRange(slots.Length, 1, 5);
            foreach (var material in glb.GetProperty("materials").EnumerateArray())
            {
                var pbr = material.GetProperty("pbrMetallicRoughness");
                if (!pbr.TryGetProperty("baseColorTexture", out _) || !material.TryGetProperty("normalTexture", out _))
                {
                    issues.Add($"{name} has a site material without surface colour or relief");
                }
            }
            Assert.Equal(site.Id == BuiltInMapObjects.Windmill, slots.Contains("Sails"));
            Assert.Equal(site.Id == BuiltInMapObjects.WaterWheel, slots.Contains("Paddles"));
            Assert.Equal(site.Id == BuiltInMapObjects.TownGate || site.Id.StartsWith("monolith.", StringComparison.Ordinal),
                slots.Contains("Portal"));
            var points = SitePositions(glb, File.ReadAllBytes(path));
            var min = points.Aggregate(Vector3.Min);
            var max = points.Aggregate(Vector3.Max);
            // Art can be authored against either generation of the footprint.
            // Both placements below must fit their actual tiles after seating.
            var legacy = BuiltInMapObjects.Legacy(site);
            var footprint = legacy.Footprint;
            // Keep the settlement hierarchy legible even when a variant has a very different roof.
            if (site.Town.HasValue && max.Y < 3f)
            {
                issues.Add($"{name} is below the town skyline ({max.Y:F2})");
            }

            if (name.StartsWith("object_dwelling", StringComparison.Ordinal) ||
                name.StartsWith("object_tavern", StringComparison.Ordinal) ||
                name.StartsWith("object_marketplace", StringComparison.Ordinal))
            {
                Assert.InRange(max.Y, 1.5f, 2.5f);
            }

            if (max.X - min.X > Math.Max(footprint.Width, site.Footprint.Width) ||
                max.Z - min.Z > Math.Max(footprint.Height, site.Footprint.Height) || max.Y > (site.Town.HasValue ? 4.25f : 2.5f))
            {
                issues.Add($"{name} exceeds its footprint or skyline ({max - min})");
            }

            // Shrines and the town gate use the current entrance. Some older meshes still
            // use the legacy entrance. Check both fitted placements below.
            var centre = (max + min) * .5f;
            var currentApproach = site.Id == BuiltInMapObjects.TownGate ||
                name.StartsWith("object_shrine_", StringComparison.Ordinal);
            var authored = currentApproach ? site.Footprint : footprint;
            var (dx, dy) = authored.VisitOffset;
            var x = centre.X + dx - ((authored.Width - 1) * .5f);
            var z = centre.Z + dy - ((authored.Height - 1) * .5f);
            var clearance = authored.Width * authored.Height == 1 ? .19f : .45f;
            if (!site.Footprint.IsAdjacent && !footprint.IsAdjacent &&
                points.Any(p => p.Y > .11f && Math.Abs(p.X - x) < clearance && Math.Abs(p.Z - z) < clearance))
            {
                issues.Add(name + " obstructs its entrance");
            }

            CheckFit(site);
            if (legacy != site) CheckFit(legacy);

            void CheckFit(MapObjectDefinition placed)
            {
                var fp = placed.Footprint;
                var (vx, vy) = fp.VisitOffset;
                var halfX = fp.Width * .5f;
                var halfZ = fp.Height * .5f;
                var across = max.X - min.X;
                var along = max.Z - min.Z;
                var turns = BuildingLayout.Applies(placed);
                var limit = turns ? BuildingLayout.MaxDegrees : 0;
                for (var turn = -limit; turn <= limit; turn++)
                {
                    var fit = turns ? BuildingLayout.Fit(placed, across, along, turn)
                        : new BuildingLayout(0, Math.Min(1, Math.Min(fp.Width / across, fp.Height / along)), 0);
                    var (sin, cos) = MathF.SinCos(fit.Degrees * MathF.PI / 180);
                    var pass = placed.CanRotate ? .48f : fp.Width * fp.Height == 1 ? .19f : site.Footprint.IsAdjacent ? .5f : .29f;
                    if (currentApproach) pass = .45f;
                    if (site.Id == BuiltInMapObjects.TownGate && fp.Width == 3)
                    {
                        Assert.InRange(across * fit.Scale, 2.7f, 3f);
                    }
                    var occupied = false;
                    if (placed.CanRotate) Assert.InRange(across * fit.Scale * fit.StretchX, 2.5f, 3f);
                    foreach (var point in points)
                    {
                        var p = (point - centre) * fit.Scale;
                        p.X *= fit.MirrorArt ? -fit.StretchX : fit.StretchX;
                        p.Z *= fit.StretchZ;
                        var u = (p.X * cos) - (p.Z * sin) + fit.OffsetX + halfX;
                        var v = (p.X * sin) + (p.Z * cos) + fit.OffsetZ + halfZ;
                        if (point.Y * fit.Scale > .11f && Math.Abs(u - vx - .5f) < .45f && Math.Abs(v - vy - .5f) < .45f)
                        {
                            occupied = true;
                        }
                        var cell = fp.Rows[Math.Clamp((int)v, 0, fp.Height - 1)][Math.Clamp((int)u, 0, fp.Width - 1)];
                        if (site.Id == BuiltInMapObjects.TownGate && cell == 'V' && point.Y * fit.Scale > .07f)
                        {
                            issues.Add($"{name} has raised portal geometry on the walk-in tile at {u:F2}, {v:F2}");
                            return;
                        }
                        if (Math.Abs(u - halfX) > halfX + .0001f || Math.Abs(v - halfZ) > halfZ + .0001f || cell == '.' ||
                            (!fp.IsAdjacent && point.Y * fit.Scale > .11f && Math.Abs(u - vx - .5f) < pass && Math.Abs(v - vy - .5f) < pass))
                        {
                            issues.Add($"{name} ({string.Join('/', fp.Rows)}) at {fit.Degrees} degrees obstructs a free cell at {u:F2}, {v:F2}");
                            return;
                        }
                    }
                    if (fp.IsAdjacent && !occupied)
                    {
                        issues.Add($"{name} leaves its blocked interaction cell empty at {fit.Degrees} degrees");
                        return;
                    }
                }
            }
        }

        Assert.True(issues.Count == 0, string.Join(Environment.NewLine, issues));
    }

    private static IEnumerable<(string Name, MapObjectDefinition Site)> ModelsOf(MapObjectDefinition site)
    {
        var name = "object_" + site.Id.Replace('.', '_');
        yield return (name, site);
        foreach (var (style, variant) in RegionalArchitecture.VariantsOf(site))
        {
            yield return (name + "_" + style, variant);
        }
    }

    // The site exporter writes tightly packed, little-endian glTF vectors in one binary chunk.
    private static List<Vector3> SitePositions(JsonElement glb, byte[] bytes)
    {
        var start = 28 + BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
        var positions = new List<Vector3>();
        foreach (var surface in glb.GetProperty("meshes")[0].GetProperty("primitives").EnumerateArray())
        {
            var attributes = surface.GetProperty("attributes");
            Assert.True(attributes.TryGetProperty("COLOR_0", out _));
            var accessor = glb.GetProperty("accessors")[attributes.GetProperty("POSITION").GetInt32()];
            Assert.Equal(5126, accessor.GetProperty("componentType").GetInt32());
            var view = glb.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()];
            var offset = start + view.GetProperty("byteOffset").GetInt32();
            var count = accessor.GetProperty("count").GetInt32();
            for (var i = 0; i < count; i++, offset += 12)
            {
                positions.Add(new Vector3(BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(offset)),
                    BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(offset + 4)),
                    BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(offset + 8))));
            }
        }

        return positions;
    }

    [Fact]
    public void AdventureModelsHaveLevelResources()
    {
        var root = Path.Combine(Root(), Models);
        foreach (var family in new[] { "nature", "scenery", "objects", "creatures" })
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, family), "*.glb"))
            {
                CheckLevels(Path.GetFileNameWithoutExtension(file));
            }
        }

        // The small source GLBs in clutter/ are baked into this single runtime pack.
        using var pack = Json(Path.Combine(root, "ground_cover.glb"));
        if (pack is not null)
        {
            foreach (var node in pack.RootElement.GetProperty("nodes").EnumerateArray())
            {
                if (node.TryGetProperty("mesh", out _)) CheckLevels(node.GetProperty("name").GetString()!);
            }
        }

        void CheckLevels(string name)
        {
            var path = Path.Combine(root, "lods", name + ".res");
            Assert.True(File.Exists(path), Relative(path));
        }
    }

    [Fact]
    public void WalkablePackResolvesEveryFinishAtAllThreePresets()
    {
        var root = Path.Combine(Root(), Models);
        var path = Path.Combine(root, "ground_cover.glb");
        Assert.Contains("res://shared/models/cover_tiers.gd", File.ReadAllText(path + ".import"));
        using var pack = Json(path);
        if (pack is null) return;
        var glb = pack.RootElement;
        var used = new HashSet<string>();
        var relief = new HashSet<string>();
        foreach (var mesh in glb.GetProperty("meshes").EnumerateArray())
        {
            var name = mesh.GetProperty("name").GetString()!;
            var surface = Assert.Single(mesh.GetProperty("primitives").EnumerateArray());
            var original = glb.GetProperty("materials")[surface.GetProperty("material").GetInt32()];
            var texture = original.GetProperty("pbrMetallicRoughness").GetProperty("baseColorTexture").GetProperty("index").GetInt32();
            var image = glb.GetProperty("textures")[texture].GetProperty("source").GetInt32();
            var light = glb.GetProperty("images")[image].GetProperty("uri").GetString()!;
            var high = CoverFinish.For(name, light, GraphicsQuality.High);
            var medium = CoverFinish.For(name, light, GraphicsQuality.Medium);
            Assert.Equal(new CoverFinish(light, null, 0), CoverFinish.For(name, light, GraphicsQuality.Low));
            Assert.Equal(high.Strength, medium.Strength);
            Check(light, 256, false);
            Check(high.Albedo, 512, false);
            Check(medium.Albedo, 256, false);
            if (high.Strength > 0)
            {
                relief.Add(name);
                Assert.NotNull(high.Normal);
                Assert.NotNull(medium.Normal);
                Check(high.Normal, 512, true);
                Check(medium.Normal, 256, true);
            }
            else
            {
                Assert.Null(high.Normal);
                Assert.Null(medium.Normal);
            }
        }

        foreach (var key in new[] { "broken_birch", "cut_stump", "plantain", "white_water_lily", "red_caps", "shelf_fungi", "split_granite" })
            Assert.Contains("clutter_" + key, relief);
        Assert.DoesNotContain("clutter_meadow_grass", relief);
        Assert.DoesNotContain("clutter_rocky-ground_grit", relief);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "cover"), "*.png", SearchOption.AllDirectories))
            Assert.Contains(Path.GetRelativePath(root, file).Replace('\\', '/'), used);

        void Check(string file, int pixels, bool normal)
        {
            var texture = Path.Combine(root, file);
            Assert.True(File.Exists(texture), file);
            var side = Longest(texture);
            Assert.True(side == pixels || side == 0, $"{file}: {side} instead of {pixels}");
            if (!used.Add(file)) return;
            var settings = File.ReadAllLines(texture + ".import");
            Assert.Contains("mipmaps/generate=true", settings);
            if (normal) Assert.Contains("compress/normal_map=1", settings);
        }
    }

    [Fact]
    public void GuardPortraitAndWorldPaintShareSourceButKeepDistinctImports()
    {
        var assets = Path.GetFullPath(Path.Combine(Root(), Models, ".."));
        var ids = new HashSet<string>();
        foreach (var creature in CreatureCatalog.Default.All)
        {
            var id = creature.Id.Value;
            var folder = Path.Combine(assets, "models", "creatures") + "/";
            var portrait = Path.Combine(assets, "textures", "ui", "creatures", $"icon_creature_{id}.png");
            var full = ModelTextureSets.Guard(folder, id, ModelTextureSets.Full)!.Value.Paint;
            var light = ModelTextureSets.Guard(folder, id, ModelTextureSets.Light)!.Value.Paint;
            Assert.True(File.ReadAllBytes(portrait).AsSpan().SequenceEqual(File.ReadAllBytes(full)),
                $"{id} paint differs from its portrait. Run python tools/model-textures.py --guards-only");
            Check(portrait, compressed: false, mipmaps: false);
            Check(full, compressed: true, mipmaps: true);
            Check(light, compressed: false, mipmaps: true);
        }

        void Check(string path, bool compressed, bool mipmaps)
        {
            var lines = File.ReadAllLines(path + ".import");
            var file = Path.GetRelativePath(assets, path).Replace('\\', '/');
            Assert.Contains($"source_file=\"res://shared/{file}\"", lines);
            var uid = Assert.Single(lines, line => line.StartsWith("uid=", StringComparison.Ordinal));
            Assert.True(ids.Add(uid), $"Reused texture UID on {file}");
            Assert.Contains(compressed ? "compress/mode=2" : "compress/mode=0", lines);
            Assert.Contains(compressed ? "compress/high_quality=true" : "compress/high_quality=false", lines);
            Assert.Contains(mipmaps ? "mipmaps/generate=true" : "mipmaps/generate=false", lines);
        }
    }

    [Fact]
    public void GuardTiersShareUnpaintedGeometryAndSelectOnlyTheirWorldPaint()
    {
        var folder = Path.Combine(Root(), Models, "creatures") + "/";
        Assert.Null(ModelTextureSets.Guard(folder, "../unknown", ModelTextureSets.Light));
        foreach (var creature in CreatureCatalog.Default.All)
        {
            var id = creature.Id.Value;
            var full = ModelTextureSets.Guard(folder, id, ModelTextureSets.Full)!.Value;
            var light = ModelTextureSets.Guard(folder, id, ModelTextureSets.Light)!.Value;
            Assert.Equal(full.Mesh, light.Mesh);
            Assert.True(File.Exists(full.Mesh + ".import"), id);
            var duplicate = Path.Combine(folder, "256", Path.GetFileName(full.Mesh));
            Assert.False(File.Exists(duplicate) || File.Exists(duplicate + ".import"), id);
            foreach (var (paint, pixels) in new[] { (full.Paint, 512), (light.Paint, 256) })
            {
                if (Longest(paint) is > 0 and var side) Assert.Equal(pixels, side);
            }

            using var model = Json(full.Mesh);
            if (model is null) continue; // Git LFS pointer
            var glb = model.RootElement;
            Assert.False(glb.TryGetProperty("images", out _) || glb.TryGetProperty("textures", out _), id);
            var surface = Assert.Single(glb.GetProperty("meshes")[0].GetProperty("primitives").EnumerateArray());
            var slot = glb.GetProperty("materials")[surface.GetProperty("material").GetInt32()];
            Assert.Equal("Paint", slot.GetProperty("name").GetString());
            Assert.False(slot.GetProperty("pbrMetallicRoughness").TryGetProperty("baseColorTexture", out _));
            var attributes = surface.GetProperty("attributes");
            Assert.True(attributes.TryGetProperty("TEXCOORD_0", out _) && attributes.TryGetProperty("TEXCOORD_1", out _), id);
        }
    }

    [Fact]
    public void EveryArtifactHasItsOwnMapMeshAndMatchingPaint()
    {
        var root = Path.Combine(Root(), Models);
        foreach (var artifact in ArtifactCatalog.Default.All)
        {
            var id = artifact.Id.Value;
            var path = Path.Combine(root, "objects", $"object_artifact_{id}.glb");
            var paint = Path.Combine(root, "../textures/ui/icons/game/colour/artifacts", $"icon_artifact_{id}.png");
            Assert.True(File.Exists(paint), paint);
            Assert.Contains("mipmaps/generate=true", File.ReadAllLines(paint + ".import"));
            Assert.True(File.Exists(path), path);
            using var model = Json(path);
            if (model is null) continue; // Git LFS pointer
            var glb = model.RootElement;
            var mesh = Assert.Single(glb.GetProperty("meshes").EnumerateArray());
            var surface = Assert.Single(mesh.GetProperty("primitives").EnumerateArray());
            Assert.True(surface.GetProperty("attributes").TryGetProperty("TEXCOORD_0", out _), id);
            var material = glb.GetProperty("materials")[surface.GetProperty("material").GetInt32()];
            Assert.Equal("Artifact_" + id, material.GetProperty("name").GetString());
        }
    }

    [Fact]
    public void MineModelsKeepEquipmentInsideTheBodyAndTheFootingBelowTheFloor()
    {
        var root = Path.Combine(Root(), Models, "objects");
        foreach (var prefix in new[] { "mine", "mine_abandoned", "deposit" })
        {
            foreach (var resource in new[] { "lumber", "ore", "gold", "crystal", "mercury", "sulfur" })
            {
                using var site = Json(Path.Combine(root, $"object_{prefix}_{resource}.glb"));
                if (site is null) continue;
                var glb = site.RootElement;
                var surfaces = Assert.Single(glb.GetProperty("meshes").EnumerateArray()).GetProperty("primitives").EnumerateArray().ToArray();
                var saw = surfaces.Where(p => glb.GetProperty("materials")[p.GetProperty("material").GetInt32()]
                    .GetProperty("name").GetString() == "MillSaw");
                if (prefix == "mine" && resource == "lumber")
                {
                    var attributes = Assert.Single(saw).GetProperty("attributes");
                    Assert.True(attributes.TryGetProperty("TEXCOORD_0", out _));
                    Assert.True(attributes.TryGetProperty("COLOR_0", out _));
                }
                else
                {
                    Assert.Empty(saw);
                }

                var accessors = glb.GetProperty("accessors");
                var positions = surfaces.Select(p => accessors[p.GetProperty("attributes").GetProperty("POSITION").GetInt32()]).ToList();
                float Low(int axis) => positions.Min(p => p.GetProperty("min")[axis].GetSingle());
                float High(int axis) => positions.Max(p => p.GetProperty("max")[axis].GetSingle());
                Assert.InRange(High(0) - Low(0), 0f, 3f);
                Assert.InRange(High(2) - Low(2), 0f, 2f);
                Assert.InRange(High(1), 0f, 1.6f);
                Assert.True(Low(1) < 0);
                Assert.InRange(surfaces.Sum(p => accessors[p.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32()) / 3, 4000, 10000);
            }
        }
    }

    [Theory]
    [InlineData("ore", "Pickup_metal")]
    [InlineData("gold", "Pickup_coins")]
    [InlineData("crystal", "Pickup_crystal")]
    [InlineData("mercury", "Pickup_metal")]
    [InlineData("sulfur", "MineAir")]
    public void MineAnimationSurfacesHavePartNumbersAndMatchTheSiteState(string resource, string mineral)
    {
        foreach (var prefix in new[] { "mine", "mine_abandoned", "deposit" })
        {
            using var site = Json(Path.Combine(Root(), Models, "objects", $"object_{prefix}_{resource}.glb"));
            if (site is null) continue;
            var glb = site.RootElement;
            var surfaces = Assert.Single(glb.GetProperty("meshes").EnumerateArray()).GetProperty("primitives").EnumerateArray()
                .ToDictionary(p => glb.GetProperty("materials")[p.GetProperty("material").GetInt32()].GetProperty("name").GetString()!,
                              p => p.GetProperty("attributes"), StringComparer.Ordinal);
            var active = prefix == "mine";
            Assert.Equal(prefix != "deposit", surfaces.ContainsKey("MineMotion"));
            Assert.Equal(resource == "sulfur" || (active && resource is "ore" or "mercury"), surfaces.ContainsKey("MineAir"));
            Assert.Equal(active && resource == "sulfur", surfaces.ContainsKey("MineHeat"));
            Assert.Contains(mineral, surfaces.Keys);
            foreach (var (name, attributes) in surfaces.Where(pair => pair.Key == mineral || pair.Key.StartsWith("Mine", StringComparison.Ordinal)))
            {
                Assert.True(attributes.TryGetProperty("TEXCOORD_1", out var tag), $"{prefix}_{resource} / {name}");
                var accessors = glb.GetProperty("accessors");
                var tags = accessors[tag.GetInt32()];
                Assert.Equal("VEC2", tags.GetProperty("type").GetString());
                Assert.Equal(accessors[attributes.GetProperty("POSITION").GetInt32()].GetProperty("count").GetInt32(), tags.GetProperty("count").GetInt32());
            }
        }
    }

    [Fact]
    public void ChestReflectionsAreSeparateFromTheFittingsAndSpilledCoins()
    {
        using var chest = Json(Path.Combine(Root(), Models, "objects", "object_chest.glb"));
        if (chest is null) return; // Git LFS pointer
        var glb = chest.RootElement;
        var surfaces = Assert.Single(glb.GetProperty("meshes").EnumerateArray()).GetProperty("primitives").EnumerateArray()
            .ToDictionary(p => glb.GetProperty("materials")[p.GetProperty("material").GetInt32()].GetProperty("name").GetString()!);
        JsonElement Positions(string name) =>
            glb.GetProperty("accessors")[surfaces[name].GetProperty("attributes").GetProperty("POSITION").GetInt32()];

        var metal = Positions("Pickup_metal");
        foreach (var name in new[] { "Pickup_coins", "Pickup_jewels" })
        {
            var contents = Positions(name);
            Assert.True(contents.GetProperty("min")[1].GetSingle() > metal.GetProperty("min")[1].GetSingle());
            Assert.True(contents.GetProperty("max")[1].GetSingle() < metal.GetProperty("max")[1].GetSingle());
            Assert.True(surfaces[name].GetProperty("attributes").TryGetProperty("COLOR_0", out _));
        }
    }

    [Theory]
    [InlineData("gold", "Pickup_coins")]
    [InlineData("crystal", "Pickup_crystal")]
    [InlineData("sulfur", "Pickup_matte")]
    [InlineData("ore", "Pickup_metal")]
    [InlineData("mercury", "Pickup_metal")]
    [InlineData("lumber", "Pickup_timber")]
    public void ResourceFragmentsUsePileMaterialsOnlyOnProductSurfaces(string resource, string signature)
    {
        var root = Path.Combine(Root(), Models, "objects");
        using var pile = Json(Path.Combine(root, $"object_pile_{resource}.glb"));
        if (pile is null) return; // Git LFS pointer
        var finishes = pile.RootElement.GetProperty("materials").EnumerateArray()
            .ToDictionary(m => m.GetProperty("name").GetString()!, StringComparer.Ordinal);
        foreach (var prefix in new[] { "mine", "mine_abandoned", "deposit" })
        {
            using var site = Json(Path.Combine(root, $"object_{prefix}_{resource}.glb"));
            if (site is null) continue;
            var glb = site.RootElement;
            var surfaces = Assert.Single(glb.GetProperty("meshes").EnumerateArray()).GetProperty("primitives").EnumerateArray()
                .Select(p => glb.GetProperty("materials")[p.GetProperty("material").GetInt32()]).ToList();
            Assert.Contains(surfaces, m => m.GetProperty("name").GetString() == signature);
            Assert.Contains(surfaces, m => m.GetProperty("name").GetString() == "Weathered");
            foreach (var material in surfaces)
            {
                var name = material.GetProperty("name").GetString()!;
                if (name.StartsWith("Pickup_", StringComparison.Ordinal))
                {
                    Assert.True(JsonElement.DeepEquals(finishes[name], material), $"{prefix}_{resource} / {name}");
                }
            }
        }
    }

    [Fact]
    public void DeclaredVariantsHaveOneMeshAndBothFinishTiers()
    {
        var root = Path.Combine(Root(), Models);
        var catalog = MaterialCatalog.Default;
        foreach (var (variant, binding) in catalog.Bindings)
        {
            Assert.Contains(SceneryArt.Default.Models, m => m.Model == variant);
            Assert.Equal(ScreeArt.For(variant)?.Mesh ?? variant, binding.Mesh);
            var file = binding.Mesh + ".glb";
            using var model = Json(Path.Combine(root, "nature", file));
            Assert.NotNull(model);
            var glb = model.RootElement;
            Assert.False(glb.TryGetProperty("images", out _));
            Assert.False(glb.TryGetProperty("textures", out _));
            var extras = glb.GetProperty("asset").GetProperty("extras");
            Assert.Matches("^[a-f0-9]{40}$", extras.GetProperty("normalizedFrom").GetString());
            Assert.Matches("^[a-f0-9]{64}$", extras.GetProperty("convertedFrom").GetString());
            var mesh = Assert.Single(glb.GetProperty("meshes").EnumerateArray());
            var surfaces = mesh.GetProperty("primitives").EnumerateArray().ToArray();
            binding.ValidateSlots(surfaces.Select(p => glb.GetProperty("materials")[p.GetProperty("material").GetInt32()]
                .GetProperty("name").GetString()!));
            foreach (var (surface, slot) in surfaces.Zip(binding.Slots))
            {
                Assert.True(surface.GetProperty("attributes").TryGetProperty("TEXCOORD_0", out _));
                Assert.Equal(slot.Finish.VertexTint, surface.GetProperty("attributes").TryGetProperty("COLOR_0", out _));
            }

            Assert.False(File.Exists(Path.Combine(root, "nature", "256", file)));
        }

        foreach (var tier in ModelTextureSets.Sizes)
        {
            foreach (var material in catalog.Finishes.Values)
            {
                var finish = File.ReadAllText(Path.Combine(root, material.PathFor(tier)));
                Assert.Equal(material.Detailed ? 3 : 1, finish.Split("[ext_resource", StringSplitOptions.None).Length - 1);
                Assert.Equal(material.Detailed, finish.Contains("metallic_texture_channel = 2", StringComparison.Ordinal));
                Assert.Equal(material.Detailed, finish.Contains("roughness_texture_channel = 1", StringComparison.Ordinal));
                Assert.Equal(material.Cutout, finish.Contains("alpha_scissor_threshold = 0.39", StringComparison.Ordinal));
                Assert.Equal(material.DoubleSided, finish.Contains("cull_mode = 2", StringComparison.Ordinal));
                foreach (var (stem, id) in new[] { (material.Albedo, "1_color"), (material.Normal, "3_normal"), (material.Orm, "2_data") })
                {
                    if (stem == "-")
                    {
                        continue;
                    }

                    var path = MaterialFinish.MapPath(stem, tier);
                    Assert.Contains($"res://shared/models/{path}\" id=\"{id}\"", finish, StringComparison.Ordinal);
                    Assert.InRange(Longest(Path.Combine(root, path)), 1, tier);
                }
            }
        }
    }

    [Fact]
    public void EveryFullModel_HasPicturesOfAtMost1024Px()
    {
        var over = FullModels().SelectMany(m => m.Pictures.Where(p => Longest(p) > ModelTextureSets.Full).Select(p => $"{m.Path} → {p}")).ToList();

        Assert.True(over.Count == 0, $"Pictures over {ModelTextureSets.Full} px (run tools/model-textures.py): {string.Join(", ", over)}");
    }

    [Fact]
    public void FoliageSharesIdenticalMapsAndKeepsSeparateLightCutouts()
    {
        var root = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models");
        var pairs = JsonSerializer.Deserialize<Dictionary<string, string[]>>(
            File.ReadAllText(Path.Combine(root, "nature_foliage.json")))!;
        Assert.NotEmpty(pairs);
        foreach (var (original, pair) in pairs)
        {
            Assert.Equal(2, pair.Length);
            foreach (var (tier, name) in new[] { ("", pair[0]), ("256", pair[1]) })
            {
                var folder = Path.Combine(root, "nature", tier, "textures");
                Assert.True(File.Exists(Path.Combine(folder, name)), name);
                var retired = Path.Combine(folder, original);
                if (original != name) Assert.False(File.Exists(retired) || File.Exists(retired + ".import"), retired);
            }

            if (!original.EndsWith("_albedo.png", StringComparison.Ordinal)) continue;
            Assert.Equal(original, pair[1]);
            Assert.NotEqual(pair[0], pair[1]);
            var light = Path.Combine(root, "nature/256/textures");
            Assert.True(File.Exists(Path.Combine(light, pair[0])));
            Assert.False(LeafMipCoverage.Scales("textures/" + pair[0], 0.39f).IsEmpty);
            Assert.True(LeafMipCoverage.Scales("textures/" + pair[0], 0.38f).IsEmpty);
        }
    }

    [Fact]
    public void ModelsWithLargePicturesHaveLightTexturesAndOnlyBoundScenesHaveLightGeometry()
    {
        var wrong = new List<string>();
        var assets = Path.Combine(Root(), "src/Godot/EternalWars.Godot.Assets/models");
        var aliases = JsonSerializer.Deserialize<Dictionary<string, string[]>>(
            File.ReadAllText(Path.Combine(assets, "nature_foliage.json")))!;
        var lightNames = aliases.Values.ToDictionary(pair => pair[0], pair => pair[1], StringComparer.Ordinal);
        foreach (var (path, pictures) in FullModels())
        {
            var light = Path.Combine(Path.GetDirectoryName(path)!, $"{ModelTextureSets.Light}", Path.GetFileName(path));
            var tiered = Path.GetFileName(Path.GetDirectoryName(path)) is "nature" or "scenery" or "clutter";
            var shared = tiered &&
                File.ReadAllLines(path + ".import").Contains("import_script/path=\"res://shared/models/nature_tiers.gd\"");
            var wanted = pictures.Any(p => Longest(p) > ModelTextureSets.Light);
            var stem = Path.GetFileNameWithoutExtension(path);
            if (tiered && wanted)
            {
                var protectedOriginal = stem is "obstacle_cotton_hummock" or "obstacle_roped_lava" or "obstacle_sea_cobbles"
                    or "clutter_frost_rosette" or "clutter_rubble_heath" or "clutter_clay_scales" or "clutter_halite_crust" or "clutter_split_shale";
                Assert.True(shared != protectedOriginal, Relative(path));
            }
            if (shared)
            {
                Assert.NotEmpty(pictures);
                Assert.False(File.Exists(light) || File.Exists(light + ".import"), Relative(path));
            }
            else if (wanted != File.Exists(light))
            {
                wrong.Add(wanted ? $"{Relative(path)} has no light copy" : $"{Relative(light)} copies a model whose pictures are small already");
                continue;
            }

            if (!wanted && !shared)
            {
                continue;
            }

            if (!shared && !File.ReadAllBytes(light).AsSpan().SequenceEqual(File.ReadAllBytes(path)))
            {
                wrong.Add($"{Relative(light)} is not its full file's copy");
            }

            foreach (var picture in pictures)
            {
                var small = Path.Combine(Path.GetDirectoryName(light)!, Path.GetRelativePath(Path.GetDirectoryName(path)!, picture));
                if (shared && stem.StartsWith("obstacle_", StringComparison.Ordinal) &&
                    lightNames.TryGetValue(Path.GetFileName(picture), out var lightName))
                    small = Path.Combine(Path.GetDirectoryName(small)!, lightName);
                if (!File.Exists(small) || !File.Exists(small + ".import") || Longest(small) > ModelTextureSets.Light)
                {
                    wrong.Add($"{Relative(small)} is missing or over {ModelTextureSets.Light} px");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"The light texture set is out of date (run tools/model-textures.py): {string.Join("; ", wrong)}");
    }

    /// <summary>The full set's models (outside the light folders) that are files, not Git LFS pointers, with the pictures beside them.</summary>
    private static IEnumerable<(string Path, List<string> Pictures)> FullModels()
    {
        var root = Path.Combine(Root(), Models);
        foreach (var path in Directory.GetFiles(root, "*.glb", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(Path.GetDirectoryName(path)) == $"{ModelTextureSets.Light}" || Json(path) is not { } json)
            {
                continue;
            }

            var pictures = json.RootElement.TryGetProperty("images", out var images)
                ? images.EnumerateArray().Where(i => i.TryGetProperty("uri", out _))
                    .Select(i => Path.Combine(Path.GetDirectoryName(path)!, i.GetProperty("uri").GetString()!.Replace("%20", " ", StringComparison.Ordinal)))
                    .ToList()
                : [];
            yield return (path, pictures);
        }
    }

    /// <summary>A glTF binary's JSON chunk, or null for a Git LFS pointer not fetched.</summary>
    private static JsonDocument? Json(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 20 || Encoding.ASCII.GetString(bytes, 0, 4) != "glTF")
        {
            return null;
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
        return JsonDocument.Parse(bytes.AsMemory(20, length));
    }

    /// <summary>A PNG's longer side in pixels (0 for another format or a pointer: not checked).</summary>
    private static int Longest(string picture)
    {
        var head = new byte[24];
        using (var file = File.OpenRead(picture))
        {
            if (file.Read(head) < 24 || head[1] != 'P' || head[2] != 'N' || head[3] != 'G')
            {
                return 0;
            }
        }

        return Math.Max(BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(head.AsSpan(20)));
    }

    private static string Relative(string path) => Path.GetRelativePath(Root(), path).Replace('\\', '/');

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
