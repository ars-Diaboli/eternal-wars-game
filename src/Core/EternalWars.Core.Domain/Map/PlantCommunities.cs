using EternalWars.Core.Domain.Common;
using static EternalWars.Core.Domain.Map.GroundClutter;

namespace EternalWars.Core.Domain.Map;

public enum GrassForm { Meadow, Tall, Woodland, Highland, Sedge, Dry, Tundra }

public readonly record struct GrassBladePatch(GrassPatch Patch, GrassForm Form);

/// <summary>Members of a colony share a named species. Unnamed pieces draw from the terrain's regular pool.</summary>
public readonly record struct CommunityPiece(ClutterPiece Piece, string? Model, LocalDetail? Detail = null);

public enum Habitat { Plain, Flowers, Ferns, Fungi, Dry, Brambles, Litter, Gravel, Bank, Moss, Frost }

/// <summary>A patch can straddle two rendering batches, with the same dominant species on both sides.</summary>
public readonly record struct Community(Habitat Habitat, float Strength)
{
    internal uint Variety { get; init; }
}

/// <summary>Local growth on open ground. Only the supplied site can convey information about neighbouring cells.</summary>
public static class PlantCommunities
{
    private const float Breeze = -0.422f;
    private const CoverEdge Water = CoverEdge.FreshWater | CoverEdge.Shore;

    public static Community At(AdventureMap map, MapPosition tile, CoverSite site)
    {
        if (!Open(map, tile, false))
        {
            return default;
        }

        var terrain = map.GetTerrain(tile);
        if (terrain is TerrainType.Rock or TerrainType.Water)
        {
            return default;
        }

        var colony = Colony(tile, terrain);
        var habitat = Margin(terrain, site, colony.Variety);
        if (habitat == Habitat.Plain)
        {
            return colony;
        }

        // A woodland rim or a stream can lead out of a patch across otherwise quiet ground.
        var strength = 0.46f + (0.26f * Unit(Seed(tile), 10)) + (0.28f * colony.Strength);
        return new Community(habitat, strength) { Variety = colony.Variety };
    }

    private static Habitat Margin(TerrainType terrain, CoverSite site, uint variety)
    {
        var edges = site.Edges;
        if (terrain == TerrainType.Beach && (edges & CoverEdge.Shore) != 0)
        {
            return Habitat.Bank;
        }

        if (terrain is not (TerrainType.Grass or TerrainType.ForestFloor or TerrainType.Highlands or TerrainType.Swamp or TerrainType.Dirt))
        {
            return Habitat.Plain;
        }

        if (site.Slope > 0.62f && terrain != TerrainType.Swamp)
        {
            return Habitat.Gravel;
        }

        if ((edges & Water) != 0)
        {
            return Habitat.Bank;
        }

        if ((edges & CoverEdge.Woods) != 0)
        {
            return Woodland(terrain, variety);
        }

        if ((edges & CoverEdge.Stone) != 0)
        {
            return terrain == TerrainType.Dirt || site.Relief > 0.03f ? Habitat.Gravel : Habitat.Moss;
        }

        if (site.Relief < -0.07f && terrain != TerrainType.Dirt)
        {
            return Habitat.Moss;
        }

        if (terrain is TerrainType.Grass or TerrainType.Dirt or TerrainType.Highlands)
        {
            if (site.Relief > 0.08f)
            {
                return Habitat.Dry;
            }

            if ((edges & CoverEdge.Road) != 0 && variety % 3 == 0)
            {
                return Habitat.Flowers;
            }
        }

        return Habitat.Plain;
    }

    private static Habitat Woodland(TerrainType terrain, uint variety) => terrain switch
    {
        TerrainType.ForestFloor => (variety % 3) switch { 0 => Habitat.Litter, 1 => Habitat.Fungi, _ => Habitat.Ferns },
        TerrainType.Grass => (variety % 3) switch { 0 => Habitat.Litter, 1 => Habitat.Brambles, _ => Habitat.Ferns },
        TerrainType.Dirt => Habitat.Litter,
        _ => Habitat.Ferns,
    };

    // Each four-cell square supplies one off-centre seed. Test the surrounding seeds against this
    // tile, with differently oriented elliptical footprints and a rough fringe. A seed needs no
    // information about its own cell, including whether the player has explored it.
    private static Community Colony(MapPosition tile, TerrainType terrain)
    {
        const int pitch = 4;
        var cell = new MapPosition(tile.X / pitch, tile.Y / pitch, tile.Level);
        var edge = (Unit(Seed(tile), 11) - 0.5f) * 0.36f;
        var best = default(Community);
        var most = float.NegativeInfinity;
        for (var y = -1; y <= 1; y++)
        {
            for (var x = -1; x <= 1; x++)
            {
                var anchor = cell.Offset(x, y);
                var seed = Seed(anchor) ^ 0x7B1D1EA837CBF163UL;
                var dx = tile.X - (pitch * (anchor.X + Unit(seed, 0)));
                var dy = tile.Y - (pitch * (anchor.Y + Unit(seed, 1)));
                var r2 = (dx * dx) + (dy * dy);
                if (r2 > pitch * pitch)
                {
                    continue;
                }

                var habitat = Growth(terrain, Unit(seed, 2));
                var radius = Radius(habitat) * (0.76f + (0.32f * Unit(seed, 3)));
                var (sin, cos) = MathF.SinCos(Unit(seed, 4) * MathF.PI);
                var across = ((dx * sin) - (dy * cos)) * (0.85f + (0.75f * Unit(seed, 5)));
                var score = 1.12f + edge - ((r2 + (across * across)) / (radius * radius));
                if (score > most)
                {
                    most = score;
                    var strength = habitat == Habitat.Plain ? 0f : Math.Clamp(score, 0f, 1f);
                    best = new Community(strength > 0 ? habitat : Habitat.Plain, strength) { Variety = (uint)Mix(seed) };
                }
            }
        }

        return best;
    }

    private static float Radius(Habitat habitat) => habitat switch
    {
        Habitat.Flowers or Habitat.Dry => 3.2f,
        Habitat.Fungi => 1.41f,
        Habitat.Brambles or Habitat.Moss => 1.95f,
        Habitat.Litter => 2.83f,
        _ => 2.36f,
    };

    private static Habitat Growth(TerrainType terrain, float draw) => terrain switch
    {
        TerrainType.Grass => draw switch { < 0.50f => Habitat.Flowers, < 0.75f => Habitat.Dry, < 0.89f => Habitat.Brambles, _ => Habitat.Moss },
        TerrainType.ForestFloor => draw switch { < 0.30f => Habitat.Ferns, < 0.59f => Habitat.Litter, < 0.85f => Habitat.Fungi, _ => Habitat.Brambles },
        TerrainType.Highlands => draw switch { < 0.32f => Habitat.Flowers, < 0.59f => Habitat.Gravel, < 0.84f => Habitat.Dry, _ => Habitat.Ferns },
        TerrainType.Swamp => draw switch { < 0.40f => Habitat.Bank, < 0.65f => Habitat.Ferns, < 0.85f => Habitat.Moss, _ => Habitat.Fungi },
        TerrainType.Dirt => draw switch { < 0.4f => Habitat.Dry, < 0.72f => Habitat.Flowers, _ => Habitat.Gravel },
        _ => SparseGrowth(terrain, draw),
    };

    private static Habitat SparseGrowth(TerrainType terrain, float draw) => terrain switch
    {
        TerrainType.RockyGround or TerrainType.Rough => draw < 0.26f ? Habitat.Flowers : Habitat.Gravel,
        TerrainType.Tundra => draw < 0.48f ? Habitat.Flowers : Habitat.Frost,
        TerrainType.ShallowWater => Habitat.Bank,
        TerrainType.Snow or TerrainType.Ice => Habitat.Frost,
        TerrainType.Subterranean => Habitat.Fungi,
        TerrainType.CursedLands => Habitat.Brambles,
        TerrainType.Sand or TerrainType.Wasteland => Habitat.Dry,
        _ => Habitat.Plain,
    };

    /// <summary>Choose a silhouette for each root, sheltering the grass in hollows and thinning it on steep faces.</summary>
    public static int Grass(AdventureMap map, MapPosition tile, CoverSite site, Community community, Span<GrassBladePatch> output)
    {
        Span<GrassPatch> roots = stackalloc GrassPatch[GroundCover.MaxGrass];
        var count = GroundCover.Grass(map, tile, false, roots);
        if (count == 0)
        {
            return 0;
        }

        var terrain = map.GetTerrain(tile);
        var seed = Seed(tile) ^ 0x65BDDBE18D2C7F39UL;
        var keep = Math.Clamp(1f - (site.Slope * 1.2f) - Math.Max(0, site.Relief), 0f, 1f);
        var growth = Math.Clamp(1f - (site.Relief * 1.65f) - (0.33f * site.Slope), 0.5f, 1.23f);
        var placed = 0;
        for (var i = 0; i < count; i++)
        {
            var patch = roots[i];
            var draw = Mix(seed + (uint)i);
            var x = patch.X - tile.X;
            var y = patch.Y - tile.Y;
            var clearance = Distance(site, x, y, CoverEdge.Closed | CoverEdge.Road);
            if (clearance < 0.09f || Unit(draw, 0) >= keep)
            {
                continue;
            }

            var verge = Distance(site, x, y, CoverEdge.Road);
            var form = Silhouette(terrain, community, verge, Unit(draw, 1));
            var jitter = form is GrassForm.Highland or GrassForm.Dry or GrassForm.Tall ? 1.08f : 3.35f;
            var turn = Breeze + (0.36f * MathF.Sin((patch.Y * 0.9f) + (patch.X * 0.58f))) + (jitter * (Unit(draw, 2) - 0.5f));
            var size = patch.Size * growth * Math.Min(1f, 0.27f + (1.55f * clearance));
            var shade = patch.Shade + (0.12f * (growth - 1f)) - (0.24f * Math.Max(0, 0.5f - verge));
            output[placed++] = new(patch with { Size = Math.Min(1.34f, size), Turn = turn, Shade = Math.Clamp(shade, 0f, 1f) }, form);
        }

        return placed;
    }

    private static float Distance(CoverSite site, float x, float y, CoverEdge mask)
    {
        var across = Math.Min((site.East & mask) != 0 ? 0.5f - x : 1f, (site.West & mask) != 0 ? 0.5f + x : 1f);
        var along = Math.Min((site.South & mask) != 0 ? 0.5f - y : 1f, (site.North & mask) != 0 ? 0.5f + y : 1f);
        return Math.Min(across, along);
    }

    private static GrassForm Silhouette(TerrainType terrain, Community community, float verge, float draw)
    {
        var strong = draw < community.Strength * 0.89f;
        if (strong && community.Habitat == Habitat.Bank)
        {
            return GrassForm.Sedge;
        }

        if (strong && community.Habitat == Habitat.Dry)
        {
            return GrassForm.Dry;
        }

        return terrain switch
        {
            TerrainType.ForestFloor => draw < 0.86f ? GrassForm.Woodland : GrassForm.Meadow,
            TerrainType.Highlands => draw < 0.81f ? GrassForm.Highland : GrassForm.Meadow,
            TerrainType.Swamp => draw < 0.79f ? GrassForm.Sedge : GrassForm.Woodland,
            TerrainType.Tundra => GrassForm.Tundra,
            TerrainType.Grass when strong && community.Habitat is Habitat.Ferns or Habitat.Litter or Habitat.Brambles => GrassForm.Woodland,
            TerrainType.Grass when verge > 0.37f && draw < (community.Habitat == Habitat.Flowers ? 0.55f : 0.13f) => GrassForm.Tall,
            TerrainType.Grass => GrassForm.Meadow,
            _ => GrassForm.Dry,
        };
    }

    /// <summary>A group replaces pieces of the ordinary scatter. Bare intervals between colonies keep the ground legible.</summary>
    public static int Scatter(AdventureMap map, MapPosition tile, CoverSite site, Community community, Span<CommunityPiece> output)
    {
        if (!Open(map, tile, false))
        {
            return 0;
        }

        var terrain = map.GetTerrain(tile);
        var seed = Seed(tile) ^ 0xCDB47C86534A9E9BUL;
        if ((terrain == TerrainType.Beach && (site.Edges & CoverEdge.Shore) != 0) ||
            (terrain == TerrainType.ShallowWater && (site.Edges & CoverEdge.Beach) != 0))
        {
            return Tides(terrain, site, seed, output);
        }

        var strength = community.Strength;
        var keep = Math.Clamp(1.12f - site.Slope, 0f, 1f);
        if (Unit(seed, 0) >= keep)
        {
            return 0;
        }

        var (rate, background) = Rates(terrain);
        if (Unit(seed, 1) < rate * strength)
        {
            var count = Unit(seed, 2) < 0.36f * strength ? 2 : 1;
            for (var i = 0; i < count; i++)
            {
                var draw = Mix(seed + (uint)i);
                var variety = Unit(draw, 0) < 0.12f ? (uint)draw : community.Variety;
                var (kind, model) = Species(terrain, community.Habitat, variety);
                var piece = Member(kind, site, community, seed, draw, i);
                output[i] = new CommunityPiece(piece, model);
            }

            return count;
        }

        if (Unit(seed, 3) >= background)
        {
            return 0;
        }

        var pieces = On(map, tile);
        for (var i = 0; i < pieces.Count; i++)
        {
            output[i] = new CommunityPiece(pieces[i], null);
        }

        return pieces.Count;
    }

    // Let wrack strand in short broken rows parallel to the bank. The first stretch of coastal
    // shallows carries intertidal species instead of the lilies and rushes of a freshwater pond.
    private static int Tides(TerrainType terrain, CoverSite site, ulong seed, Span<CommunityPiece> output)
    {
        var beach = terrain == TerrainType.Beach;
        var facing = beach ? CoverEdge.Shore : CoverEdge.Beach;
        var roll = Unit(seed, 8);
        if (roll > (beach ? 0.68f : 0.44f) || site.Slope > 0.85f)
        {
            return 0;
        }

        var x = ((site.East & facing) != 0 ? 1 : 0) - ((site.West & facing) != 0 ? 1 : 0);
        var y = ((site.South & facing) != 0 ? 1 : 0) - ((site.North & facing) != 0 ? 1 : 0);
        var turn = ((x == 0 ? 0.5f : 0.25f) + (Unit(seed, 9) * 0.16f) - 0.08f) % 1;
        var count = roll < 0.24f ? 2 : 1;
        for (var i = 0; i < count; i++)
        {
            var draw = Mix(seed + (uint)i);
            var along = i == 0 ? -0.19f : 0.22f;
            var bias = 0.08f + (0.18f * Unit(draw, 1));
            var soaked = Unit(draw, 0) < 0.57f;
            var piece = new ClutterPiece(soaked ? ClutterKind.Tuft : ClutterKind.Pebbles,
                Math.Clamp((bias * x) - (along * y), -Spread, Spread), Math.Clamp((bias * y) + (along * x), -Spread, Spread),
                (turn + (0.47f * i)) % 1f, 0.89f + (0.61f * Unit(draw, 2)) - (0.24f * i), Unit(draw, 3));
            output[i] = beach
                ? new CommunityPiece(piece, null, soaked ? LocalDetail.Kelp : LocalDetail.ShellDrift)
                : new CommunityPiece(piece, soaked ? "clutter_bladderwrack" : "clutter_mussel_bed");
        }

        return count;
    }

    private static (float Rate, float Background) Rates(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass => (0.54f, 0.37f),
        TerrainType.ForestFloor or TerrainType.Swamp => (0.62f, 0.45f),
        TerrainType.Highlands => (0.48f, 0.41f),
        TerrainType.Dirt or TerrainType.Rough or TerrainType.RockyGround => (0.33f, 0.46f),
        TerrainType.ShallowWater or TerrainType.Beach => (0.25f, 0.48f),
        TerrainType.Tundra => (0.38f, 0.59f),
        TerrainType.CursedLands or TerrainType.Subterranean => (0.33f, 0.72f),
        _ => (0f, 0.88f),
    };

    // Pairs are staggered around the centre of a tile. Drift towards the edge that favours the
    // patch. Turn broken stones along the fall of the ground, with the finer chips further down.
    private static ClutterPiece Member(ClutterKind kind, CoverSite site, Community community, ulong seed, ulong draw, int index)
    {
        var (sin, cos) = MathF.SinCos(Unit(seed, 4) * MathF.Tau);
        var radius = (0.13f + (0.15f * Unit(draw, 1))) * (index == 0 ? 1f : -1f);
        var x = Math.Clamp((radius * cos) + Pull(site.East) - Pull(site.West), -Spread, Spread);
        var y = Math.Clamp((radius * sin) + Pull(site.South) - Pull(site.North), -Spread, Spread);
        var scale = 0.68f + (0.56f * Unit(draw, 2)) + (0.28f * community.Strength) - (0.21f * index);
        var turn = Unit(draw, 3);
        if (community.Habitat == Habitat.Gravel && site.Slope > 0)
        {
            scale -= 0.86f * ((x * site.DownX) + (y * site.DownY));
            turn = (1f - (MathF.Atan2(site.DownY, site.DownX) / MathF.Tau) + (0.26f * (turn - 0.5f))) % 1f;
        }

        return new ClutterPiece(kind, x, y, turn, Math.Clamp(scale, 0.45f, 1.65f), Unit(draw, 4));

        static float Pull(CoverEdge side) => (side & (Water | CoverEdge.Woods | CoverEdge.Stone)) != 0 ? 0.17f
            : (side & CoverEdge.Closed) != 0 ? -0.07f : 0f;
    }

    // A little woodland growth can extend onto an adjoining grass tile. All other species are
    // local to their catalogue terrain. Use the existing meshes and the same per-cell triangle cap.
    private static (ClutterKind Kind, string Model) Species(TerrainType terrain, Habitat habitat, uint variety) => habitat switch
    {
        Habitat.Flowers => (ClutterKind.Flower, Flower(terrain, variety)),
        Habitat.Ferns => (ClutterKind.Tuft, "clutter_wood_fern"),
        Habitat.Fungi => (ClutterKind.Flower, terrain == TerrainType.Swamp || variety % 2 == 0 ? "clutter_honey_caps" : "clutter_chanterelles"),
        Habitat.Litter => (ClutterKind.Tuft, terrain == TerrainType.Dirt || variety % 2 == 0 ? "clutter_oak_litter" : "clutter_maple_drift"),
        Habitat.Brambles => (ClutterKind.Tuft, terrain == TerrainType.Grass ? "clutter_trailing_ivy" : "clutter_bramble_runner"),
        Habitat.Gravel => (ClutterKind.Pebbles, Gravel(terrain)),
        Habitat.Bank => Bank(terrain, variety),
        Habitat.Frost => (variety % 3) switch
        {
            0 => (ClutterKind.Pebbles, "clutter_lichen_plates"),
            1 => (ClutterKind.Tuft, "clutter_silver_lichen"),
            _ => (ClutterKind.Tuft, "clutter_creeping_juniper"),
        },
        Habitat.Moss when terrain == TerrainType.Highlands => (ClutterKind.Pebbles, "clutter_moss_talus"),
        Habitat.Moss => (ClutterKind.Pebbles, "clutter_moss_cobbles"),
        Habitat.Dry when terrain == TerrainType.Dirt => (ClutterKind.Tuft, "clutter_dry_grass"),
        _ => (ClutterKind.Tuft, "clutter_seed_grass"),
    };

    private static string Flower(TerrainType terrain, uint variety) => terrain switch
    {
        TerrainType.Tundra => "clutter_heather",
        TerrainType.RockyGround => "clutter_saxifrage",
        TerrainType.Rough => "clutter_wild_thyme",
        TerrainType.Highlands => variety % 2 == 0 ? "clutter_heather" : "clutter_daisies",
        _ => (variety % 4) switch
        {
            0 => "clutter_cornflower",
            1 => "clutter_field_poppy",
            2 => "clutter_buttercups",
            _ => "clutter_daisies",
        },
    };

    private static string Gravel(TerrainType terrain) => terrain switch
    {
        TerrainType.ForestFloor => "clutter_moss_talus",
        TerrainType.Swamp => "clutter_rill_shingle",
        TerrainType.RockyGround or TerrainType.Rough or TerrainType.Highlands => "clutter_shale_fan",
        _ => "clutter_field_flint",
    };

    private static (ClutterKind Kind, string Model) Bank(TerrainType terrain, uint variety) => terrain switch
    {
        TerrainType.ShallowWater => (ClutterKind.Reed, (variety % 3) switch
        {
            0 => "clutter_white_water_lily",
            1 => "clutter_duckweed",
            _ => "clutter_cattails",
        }),
        TerrainType.Swamp => (ClutterKind.Reed, variety % 2 == 0 ? "clutter_soft_rush" : "clutter_yellow_iris"),
        TerrainType.Beach => (ClutterKind.Tuft, "clutter_bladderwrack"),
        TerrainType.Highlands => (ClutterKind.Tuft, "clutter_cottongrass"),
        TerrainType.Dirt => (ClutterKind.Tuft, "clutter_wild_mint"),
        _ => (ClutterKind.Tuft, "clutter_sedge"),
    };
}
