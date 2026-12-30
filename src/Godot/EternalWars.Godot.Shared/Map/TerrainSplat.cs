using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The splat material of the adventure map's ground (ADR-183, <c>shaders/terrain_splat.gdshader</c>): every terrain's picture is a layer of
/// one texture array, built once and shared by every level and map; which terrain a tile has is read from a map-sized texture
/// (<see cref="TerrainNeighborhood"/>). Painting refreshes up to nine texels. A layer's alpha is its ground's height (bright = raised),
/// which the shader's height blend reads: from <c>&lt;terrain&gt;_height.png</c> when there is one, else from the picture's brightness.
/// A picture in <c>textures/terrain/adventure/</c> is used here instead of the shared one (the battlefield keeps that), and a picture with
/// <c>_normal</c>, <c>_roughness</c> or <c>_ao</c> maps beside it gets a layer of a second array: normal XY, roughness, ambient occlusion;
/// one with an <c>_emissive</c> map (lava's glowing cracks) a layer of a third, the light it gives off. The battlefield reads the same maps
/// with the same strengths (<see cref="AdventureMapView.TerrainMaterial"/>, ADR-473).
/// <para>
/// Under the water's surface (<see cref="WaterView"/>, ADR-478) deep water's tiles show its bed, <c>lake_bed.png</c> when there is one, else
/// shallow water's picture; the water's own picture is the surface's. Steep ground of any terrain shows the cliff picture from the side,
/// <c>cliff.png</c> when there is one, else rock's (<c>cliff_layer</c>, <c>cliff_detail</c>).
/// </para>
/// </summary>
internal static class TerrainSplat
{
    private static ImageTexture? _noise;

    internal static ImageTexture NoiseField => _noise ??= Noise();

    // Periodic lattice. R supplies value noise, GB jitter the patch cells, A supplies a second independent field.
    private static ImageTexture Noise()
    {
        const int side = 256;
        var bytes = new byte[side * side * 4];
        uint state = 0x9E3779B9;
        for (var i = 0; i < bytes.Length; i++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            bytes[i] = (byte)(state >> 24);
        }

        using var image = Image.CreateFromData(side, side, false, Image.Format.Rgba8, bytes);
        return ImageTexture.CreateFromImage(image);
    }

    public static Shader GroundShader(bool low) => GD.Load<Shader>(low
        ? "res://shared/shaders/terrain_splat_low.gdshader"
        : "res://shared/shaders/terrain_splat.gdshader");

    /// <summary>Pictures only the adventure map uses, in place of the shared ones of the same name.</summary>
    private const string AdventureFolder = "res://shared/textures/terrain/adventure/";

    /// <summary>The bed under deep water and the face of a cliff, each with its maps beside it (ADR-478).</summary>
    private const string LakeBedPath = "res://shared/textures/terrain/lake_bed.png";
    private const string CliffPath = "res://shared/textures/terrain/cliff.png";

    /// <summary>A flat normal, the ground's usual roughness (0.95) and no occlusion: the detail of a picture without maps.</summary>
    private static readonly Color FlatDetail = Color.Color8(128, 128, 242, 255);

    /// <summary>Every layer has this size (a texture array needs one size); other pictures are resized.</summary>
    private const int LayerSize = 1024;

    // Filter the packed lighting channels to 80 samples per tile before mipmapping.
    // Keep the full colour and height resolution for close views and biome edges.
    private const int DetailSize = 640;

    /// <summary>The shader's table size (<c>MAX_TERRAINS</c>).</summary>
    private const int MaxTerrains = 32;

    // Both sides of the seam use the same linear weights. The contact field also
    // accepts empty terrain bytes outside the map.
    internal static readonly Color[] Deposits = [.. Enumerable.Range(0, 256).Select(i =>
    {
        var (moss, silt, wet, snow) = SceneryContact.On((TerrainType)i);
        return new Color(moss, silt, wet, snow);
    })];

    // Indices into the shader's patch palettes (ADR-589). Grass has its own meadow treatment.
    private static readonly int[] PatchPalettes = [.. Enumerable.Range(0, MaxTerrains)
        .Select(i => (TerrainType)i switch
        {
            TerrainType.Grass or TerrainType.Water or TerrainType.ShallowWater => 0,
            TerrainType.Snow or TerrainType.Ice => 1,
            TerrainType.Highlands or TerrainType.ForestFloor or TerrainType.Swamp => 2,
            TerrainType.Beach => 3,
            TerrainType.Sand => 4,
            _ => 5,
        })];

    /// <summary>How strongly the normal maps bend the light, here and on the battlefield: 1 is as painted (ADR-473).</summary>
    public const float NormalStrength = 1f;

    /// <summary>How much the occlusion maps darken the sun's light as well as the ambient light, here and on the battlefield.</summary>
    public const float OcclusionLightAffect = 1f;

    /// <summary>How bright a glow map (lava's cracks) shines, here and on the battlefield.</summary>
    public const float EmissionEnergy = 1f;

    private static Layers? _layers;

    // Sample the same mip chains as the ground, including when a map object's base
    // uses only a pair of materials. Zero in the terrain tables means no layer.
    internal static void BindCourt(ShaderMaterial material)
    {
        var layers = _layers ??= BuildLayers();
        material.SetShaderParameter("albedo_layers", layers.Textures);
        material.SetShaderParameter("detail_layers", layers.Details);
        material.SetShaderParameter("stone", Slots(TerrainType.RockyGround));
        material.SetShaderParameter("earth", Slots(TerrainType.Dirt));

        Vector2I Slots(TerrainType type) => new(layers.LayerOf[(int)type] - 1, layers.DetailOf[(int)type] - 1);
    }

    /// <summary>Each terrain's flat palette colour, which another level's ground mixes in where this level is ghosted through it (ADR-287).</summary>
    private static readonly Color[] GhostColours = [.. Enumerable.Range(0, MaxTerrains)
        .Select(i => Enum.IsDefined((TerrainType)i) ? Palette.ForTerrain((TerrainType)i) : Colors.Magenta)];

    /// <summary>
    /// The ground's material for one level: <paramref name="terrainMap"/> holds <see cref="TerrainNeighborhood"/> data and <paramref name="seaY"/> the water's
    /// surface in the mesh's height (ADR-478).
    /// </summary>
    public static ShaderMaterial Material(Texture2D terrainMap, int width, int height, float worldUnitsPerRepeat, float seaY, bool low)
    {
        var layers = _layers ??= BuildLayers();
        var material = new ShaderMaterial { Shader = GroundShader(low) };
        CloudShadows.Bind(material);
        material.SetShaderParameter("terrain_map", terrainMap);
        material.SetShaderParameter("noise_field", NoiseField);
        material.SetShaderParameter("map_size", new Vector2(width, height));
        material.SetShaderParameter("tile_size", MapSpace.TileSize);
        material.SetShaderParameter("albedo_layers", layers.Textures);
        material.SetShaderParameter("layer_of", layers.LayerOf);
        material.SetShaderParameter("tint_of", layers.TintOf);
        material.SetShaderParameter("grass_id", (int)TerrainType.Grass);
        material.SetShaderParameter("patch_palette", PatchPalettes);
        material.SetShaderParameter("deposit_of", Deposits[..MaxTerrains]);
        material.SetShaderParameter("detail_layers", layers.Details);
        material.SetShaderParameter("detail_of", layers.DetailOf);
        material.SetShaderParameter("glow_layers", layers.Glows);
        material.SetShaderParameter("glow_of", layers.GlowOf);
        material.SetShaderParameter("normal_strength", NormalStrength);
        material.SetShaderParameter("occlusion_light_affect", OcclusionLightAffect);
        material.SetShaderParameter("glow_energy", EmissionEnergy);
        material.SetShaderParameter("uv_scale", 1f / worldUnitsPerRepeat);
        material.SetShaderParameter("sea_y", seaY);
        material.SetShaderParameter("ghost_color_of", GhostColours);
        material.SetShaderParameter("water_terrains", new Vector2I((int)TerrainType.Water, (int)TerrainType.ShallowWater));
        material.SetShaderParameter("cliff_layer", layers.Cliff.Layer);
        material.SetShaderParameter("cliff_detail", layers.Cliff.Detail);
        return material;
    }

    /// <summary>
    /// One-based slots keep zero available for a missing texture without allocating a placeholder layer.
    /// The shader translates the slots to zero-based array indices.
    /// </summary>
    private static Layers BuildLayers()
    {
        var images = new List<Image>();
        var details = new List<Image>();
        var glows = new List<Image>();
        var work = new List<Action>();
        var layerOfPath = new Dictionary<string, (int Layer, int Detail, int Glow)>(StringComparer.Ordinal);
        var layerOf = new int[MaxTerrains];
        var detailOf = new int[MaxTerrains];
        var glowOf = new int[MaxTerrains];
        var tintOf = Enumerable.Repeat(Colors.Magenta, MaxTerrains).ToArray();
        (int Layer, int Detail, int Glow) Add(string path)
        {
            if (!layerOfPath.TryGetValue(path, out var layer))
            {
                layer = (Slot(images, () => LayerImage(path)), 0, 0);
                if (DetailMaps.Any(map => ResourceLoader.Exists(Suffixed(path, map))))
                {
                    layer.Detail = Slot(details, () => DetailImage(path));
                }

                if (ResourceLoader.Exists(Suffixed(path, "emissive")))
                {
                    layer.Glow = Slot(glows, () => GlowImage(path));
                }

                layerOfPath[path] = layer;
            }

            return layer;
        }

        // A place for an image made later, by the work list.
        int Slot(List<Image> list, Func<Image> make)
        {
            var at = list.Count;
            list.Add(null!);
            work.Add(() => list[at] = make());
            return at + 1;
        }

        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            var path = terrain == TerrainType.Water ? WaterBedPath() : AdventurePath(AdventureMapView.TexturePath(terrain));
            if (!ResourceLoader.Exists(path))
            {
                tintOf[(int)terrain] = Palette.ForTerrain(terrain);
                continue;
            }

            var layer = Add(path);
            layerOf[(int)terrain] = layer.Layer;
            detailOf[(int)terrain] = layer.Detail;
            glowOf[(int)terrain] = layer.Glow;
            tintOf[(int)terrain] = terrain == TerrainType.Water ? Colors.White : AdventureMapView.Tint(terrain);
        }

        var cliffPath = ResourceLoader.Exists(CliffPath) ? CliffPath : AdventureMapView.TexturePath(TerrainType.Rock);
        var cliff = ResourceLoader.Exists(cliffPath) ? Add(cliffPath) : (Layer: 0, Detail: 0, Glow: 0);

        var sources = layerOfPath.Keys
            .SelectMany(path => (string[])[path, HeightPath(path), .. DetailMaps.Select(map => Suffixed(path, map)), Suffixed(path, "emissive")])
            .Where(path => ResourceLoader.Exists(path)).ToArray();
        var layout = string.Join("|", sources).Sha256Text();
        const string colour = AdventureFolder + "colour.res";
        const string lighting = AdventureFolder + "lighting.res";
        const string emission = AdventureFolder + "emission.res";
        var bake = OS.HasFeature("editor") && OS.GetEnvironment("EW_BAKE_TERRAIN") == "1";
        if (!bake && OS.HasFeature("s3tc") &&
            Cached(colour, images.Count) is { } rgb && Cached(lighting, details.Count) is { } normal &&
            Cached(emission, glows.Count) is { } light)
        {
            return Packed(rgb, normal, light);
        }

        _pictures = ReadPictures(sources);
        try
        {
            Parallel.ForEach(work, make => make());
            return Packed(Build(images, colour), Build(details, lighting), Build(glows, emission));
        }
        finally
        {
            foreach (var image in images.Concat(details).Concat(glows).Concat(_pictures.Values).Distinct())
            {
                image?.Dispose();
            }

            _pictures = null;
        }

        Layers Packed(Texture2DArray textures, Texture2DArray detailTextures, Texture2DArray glowTextures) =>
            new(textures, layerOf, tintOf, detailTextures, detailOf, glowTextures, glowOf, (cliff.Layer, cliff.Detail));

        Texture2DArray? Cached(string path, int count) =>
            ResourceLoader.Exists(path) && GD.Load<Texture2DArray>(path) is { } array &&
            array.ResourceName == layout && array.GetLayers() == count ? array : null;

        Texture2DArray Build(List<Image> layers, string path)
        {
            if (bake)
            {
                Parallel.ForEach(layers, image =>
                {
                    var mode = path == emission ? Image.CompressMode.S3Tc : Image.CompressMode.Bptc;
                    if (image.Compress(mode) != Error.Ok)
                    {
                        throw new InvalidOperationException($"Could not compress {path}");
                    }
                });
            }

            global::Godot.Collections.Array<Image> data = [.. layers];
            var array = new Texture2DArray { ResourceName = layout };
            if (array.CreateFromImages(data) != Error.Ok || (bake && ResourceSaver.Save(array, path) != Error.Ok))
            {
                throw new InvalidOperationException($"Could not build {path}");
            }

            return array;
        }
    }

    /// <summary>The maps beside a picture that make a layer of the detail array.</summary>
    private static readonly string[] DetailMaps = ["normal", "roughness", "ao"];

    /// <summary>The pictures the layers are made from while they are made, by path.</summary>
    private static Dictionary<string, Image>? _pictures;

    /// <summary>
    /// Reads <paramref name="paths"/>: each imported picture's own file decoded side by side on the thread pool (<see cref="ImportedPictures"/>),
    /// and any it cannot read loaded as a texture on Godot's loading threads and taken back from it, which goes through video memory.
    /// </summary>
    private static Dictionary<string, Image> ReadPictures(IEnumerable<string> paths)
    {
        var all = paths.Distinct(StringComparer.Ordinal).ToList();
        var read = new Image?[all.Count];
        Parallel.For(0, all.Count, i => read[i] = ImportedPictures.Read(all[i], out _));
        var unread = Enumerable.Range(0, all.Count).Where(i => read[i] is null).ToList();
        foreach (var i in unread)
        {
            ResourceLoader.LoadThreadedRequest(all[i]);
        }

        foreach (var i in unread)
        {
            using var texture = (Texture2D)ResourceLoader.LoadThreadedGet(all[i]);
            read[i] = texture.GetImage(); // the texture let go at once, so it does not wait in video memory for the collector
        }

        return Enumerable.Range(0, all.Count).ToDictionary(i => all[i], i => read[i]!, StringComparer.Ordinal);
    }

    /// <summary>The picture in RGB and its height in A.</summary>
    private static Image LayerImage(string path)
    {
        var albedo = Square(Picture(path)!).GetData();
        var height = Picture(HeightPath(path)) is { } heightPicture ? Grey(Square(heightPicture).GetData()) : Grey(albedo);
        Stretch(height);

        var rgba = new byte[LayerSize * LayerSize * 4];
        for (var i = 0; i < height.Length; i++)
        {
            rgba[i * 4] = albedo[i * 3];
            rgba[(i * 4) + 1] = albedo[(i * 3) + 1];
            rgba[(i * 4) + 2] = albedo[(i * 3) + 2];
            rgba[(i * 4) + 3] = height[i];
        }

        var image = Image.CreateFromData(LayerSize, LayerSize, false, Image.Format.Rgba8, rgba);
        image.GenerateMipmaps();
        return image;
    }

    /// <summary>
    /// Normal XY in RG, roughness in B, ambient occlusion in A, from <c>&lt;picture&gt;_normal</c>, <c>_roughness</c> and <c>_ao</c>; a missing
    /// one is flat, 0.95 and none (made only for a picture with at least one of them).
    /// </summary>
    private static Image DetailImage(string path)
    {
        var normal = Load(Suffixed(path, "normal"));
        var roughness = Load(Suffixed(path, "roughness"));
        var occlusion = Load(Suffixed(path, "ao"));
        var rgba = new byte[LayerSize * LayerSize * 4];
        for (var i = 0; i < LayerSize * LayerSize; i++)
        {
            rgba[i * 4] = normal?[i * 3] ?? (byte)FlatDetail.R8;
            rgba[(i * 4) + 1] = normal?[(i * 3) + 1] ?? (byte)FlatDetail.G8;
            rgba[(i * 4) + 2] = roughness?[i * 3] ?? (byte)FlatDetail.B8;
            rgba[(i * 4) + 3] = occlusion?[i * 3] ?? (byte)FlatDetail.A8;
        }

        var image = Image.CreateFromData(LayerSize, LayerSize, false, Image.Format.Rgba8, rgba);
        image.Resize(DetailSize, DetailSize, Image.Interpolation.Cubic);
        image.GenerateMipmaps();
        return image;

        static byte[]? Load(string path) => Picture(path) is { } picture ? Square(picture).GetData() : null;
    }

    /// <summary>The light a ground gives off, from <c>&lt;picture&gt;_emissive</c> (made only for a picture with one).</summary>
    private static Image GlowImage(string path)
    {
        var image = Square(Picture(Suffixed(path, "emissive"))!);
        image.GenerateMipmaps();
        return image;
    }

    /// <summary>Deep water's bed under the surface (ADR-478): the lake bed's picture, else shallow water's.</summary>
    private static string WaterBedPath() => ResourceLoader.Exists(LakeBedPath) ? LakeBedPath : AdventureMapView.TexturePath(TerrainType.ShallowWater);

    /// <summary><c>textures/terrain/grass.png</c> → <c>textures/terrain/adventure/grass.png</c> when that exists.</summary>
    private static string AdventurePath(string path)
    {
        var adventure = AdventureFolder + path[(path.LastIndexOf('/') + 1)..];
        return ResourceLoader.Exists(adventure) ? adventure : path;
    }

    /// <summary><c>textures/terrain/sand.png</c> → <c>textures/terrain/sand_height.png</c>.</summary>
    private static string HeightPath(string albedoPath) => Suffixed(albedoPath, "height");

    /// <summary><c>textures/terrain/sand.png</c> and <c>normal</c> → <c>textures/terrain/sand_normal.png</c>.</summary>
    internal static string Suffixed(string albedoPath, string map) => $"{albedoPath[..^".png".Length]}_{map}.png";

    /// <summary>A picture read for the layers being made, or null when there is no such file.</summary>
    private static Image? Picture(string path) => _pictures!.GetValueOrDefault(path);

    /// <summary><paramref name="image"/> (one read picture, changed in place) as RGB8 at the layers' size.</summary>
    private static Image Square(Image image)
    {
        if (image.IsCompressed())
        {
            image.Decompress();
        }

        image.Convert(Image.Format.Rgb8);
        if (image.GetWidth() != LayerSize || image.GetHeight() != LayerSize)
        {
            image.Resize(LayerSize, LayerSize, Image.Interpolation.Lanczos);
        }

        return image;
    }

    /// <summary>The brightness of each RGB8 pixel.</summary>
    private static byte[] Grey(byte[] rgb)
    {
        var grey = new byte[rgb.Length / 3];
        for (var i = 0; i < grey.Length; i++)
        {
            grey[i] = (byte)(((rgb[i * 3] * 77) + (rgb[(i * 3) + 1] * 150) + (rgb[(i * 3) + 2] * 29)) >> 8);
        }

        return grey;
    }

    /// <summary>
    /// Spreads the heights over the whole 0–255 range (the darkest and brightest 2 % clipped), so every ground's relief counts alike in the
    /// blend whether its picture is dull or contrasty.
    /// </summary>
    private static void Stretch(byte[] height)
    {
        var histogram = new int[256];
        foreach (var value in height)
        {
            histogram[value]++;
        }

        var clip = height.Length / 50;
        int low = 0, high = 255;
        for (int seen = 0; low < 255 && (seen += histogram[low]) < clip; low++)
        {
        }

        for (int seen = 0; high > 0 && (seen += histogram[high]) < clip; high--)
        {
        }

        if (high <= low)
        {
            return;
        }

        for (var i = 0; i < height.Length; i++)
        {
            height[i] = (byte)Math.Clamp((height[i] - low) * 255 / (high - low), 0, 255);
        }
    }

    private sealed record Layers(
        Texture2DArray Textures, int[] LayerOf, Color[] TintOf, Texture2DArray Details, int[] DetailOf, Texture2DArray Glows, int[] GlowOf,
        (int Layer, int Detail) Cliff);
}
