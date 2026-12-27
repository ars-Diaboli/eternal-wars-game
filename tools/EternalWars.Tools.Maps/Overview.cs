using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Tools.Maps;

/// <summary>A picture of a map from above, one square per tile, the levels side by side: the first look at a recipe.</summary>
internal static class Overview
{
    private const int Scale = 8;

    public static void Write(GameState state, string path)
    {
        var map = state.Map;
        var (width, height) = (map.Width * map.Levels * Scale, map.Height * Scale);
        var pixels = new byte[width * height * 3];

        void Square(MapPosition p, (int R, int G, int B) colour, int inset)
        {
            for (var y = inset; y < Scale - inset; y++)
            {
                for (var x = inset; x < Scale - inset; x++)
                {
                    var at = ((((p.Y * Scale) + y) * width) + (((p.Level * map.Width) + p.X) * Scale) + x) * 3;
                    (pixels[at], pixels[at + 1], pixels[at + 2]) = ((byte)colour.R, (byte)colour.G, (byte)colour.B);
                }
            }
        }

        for (var level = 0; level < map.Levels; level++)
        {
            foreach (var p in map.Positions(level))
            {
                Square(p, Ground(map.GetTerrain(p)), 0);
                if (map.GetRiver(p) != RiverType.None)
                {
                    Square(p, map.GetRiver(p) == RiverType.Lava ? (240, 90, 20) : (70, 130, 210), 1);
                }

                if (map.GetRoad(p) is not RoadType.None and var road)
                {
                    Square(p, road switch { RoadType.Dirt => (150, 110, 70), RoadType.Gravel => (190, 175, 150), _ => (225, 220, 210) }, 2);
                }
            }
        }

        foreach (var o in state.Objects)
        {
            foreach (var (p, cell) in o.OccupiedCells())
            {
                if (o.Kind == MapObjectKind.Scenery)
                {
                    var (r, g, b) = Ground(map.GetTerrain(p));
                    Square(p, (r * 11 / 20, g * 12 / 20, b * 11 / 20), o.Definition.Footprint.OccupiedCells.Count > 2 ? 0 : 1);
                    continue;
                }

                (int, int, int) colour = o switch
                {
                    Town { Owner: { } owner } => Owners[owner.Value],
                    Town => (250, 250, 250),
                    MonsterGuard => (220, 0, 0),
                    Mine => (120, 60, 160),
                    ResourcePile or TreasureChest => (255, 220, 60),
                    ArtifactPickup or PandorasBox => (255, 120, 220),
                    TwoWayGate => (0, 240, 240),
                    _ => o.Definition.Footprint.OccupiedCells.Count == 1 ? (255, 170, 40) : (240, 120, 40),
                };
                Square(p, cell is FootprintCell.Visit or FootprintCell.Adjacent && o.Definition.Footprint.OccupiedCells.Count > 1 ? (20, 20, 20) : colour, o.Definition.Footprint.OccupiedCells.Count == 1 ? 2 : 0);
            }
        }

        Png(path, width, height, pixels);
    }

    /// <summary>Writes the RGB pixels as a PNG file.</summary>
    private static void Png(string path, int width, int height, byte[] pixels)
    {
        using var file = File.Create(path);
        file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        (header[8], header[9]) = (8, 2);
        Chunk("IHDR", header);
        using var packed = new MemoryStream();
        using (var zip = new ZLibStream(packed, CompressionLevel.Optimal, leaveOpen: true))
        {
            for (var row = 0; row < height; row++)
            {
                zip.WriteByte(0);
                zip.Write(pixels, row * width * 3, width * 3);
            }
        }

        Chunk("IDAT", packed.ToArray());
        Chunk("IEND", []);

        void Chunk(string kind, byte[] data)
        {
            byte[] body = [.. Encoding.ASCII.GetBytes(kind), .. data];
            var number = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            file.Write(number);
            file.Write(body);
            var sum = 0xFFFFFFFFu;
            foreach (var part in body)
            {
                sum ^= part;
                for (var bit = 0; bit < 8; bit++)
                {
                    sum = (sum & 1) != 0 ? (sum >> 1) ^ 0xEDB88320u : sum >> 1;
                }
            }

            BinaryPrimitives.WriteUInt32BigEndian(number, ~sum);
            file.Write(number);
        }
    }

    private static readonly (int, int, int)[] Owners =
        [(40, 80, 255), (255, 40, 40), (250, 230, 40), (30, 170, 40), (255, 140, 0), (150, 50, 200), (0, 160, 160), (255, 130, 180)];

    private static (int R, int G, int B) Ground(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass => (110, 160, 70),
        TerrainType.Dirt => (165, 130, 90),
        TerrainType.Rough => (175, 145, 80),
        TerrainType.Highlands => (120, 150, 100),
        TerrainType.ForestFloor => (75, 120, 60),
        TerrainType.Wasteland => (160, 105, 75),
        TerrainType.Snow => (230, 238, 245),
        TerrainType.Lava => (85, 60, 58),
        TerrainType.Subterranean => (110, 95, 120),
        TerrainType.Sand => (225, 200, 130),
        TerrainType.Swamp => (85, 110, 85),
        TerrainType.Water => (30, 60, 120),
        TerrainType.Rock => (55, 50, 50),
        TerrainType.Beach => (240, 225, 170),
        TerrainType.Ice => (175, 215, 240),
        TerrainType.ShallowWater => (80, 160, 190),
        TerrainType.CursedLands => (115, 100, 105),
        TerrainType.RockyGround => (140, 135, 130),
        TerrainType.Tundra => (150, 100, 75),
        TerrainType.StoneCircles => (150, 155, 145),
        _ => (70, 70, 75),
    };
}
