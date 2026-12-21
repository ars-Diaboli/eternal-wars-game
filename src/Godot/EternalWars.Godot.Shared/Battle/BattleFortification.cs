using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One target and shudder pivot per supplied rectangle. Only this target's batches change on damage.</summary>
internal partial class BattleFortification : SiegeMasonry
{
    private SiegeStructureInfo _info = null!;
    private int _level;
    private int _state = -1;
    internal bool IsBreach => _state == 0;
    internal Vector3 FiringPort => Position + (_info.Kind == SiegeStructureKind.Keep
        ? new Vector3(-0.49f, 1.30f, 0) : new Vector3(-0.35f, 0.98f, 0));

    public void Bind(SiegeStructureInfo info, SiegeLayout layout, Material material)
    {
        _info = info;
        Configure(layout, material);
        _level = layout.FortLevel;
        Name = $"{info.Kind}_{info.Structure}";
        Position = BattleSpace.Center(info.Rect);
        ShowHealth(info.Health);
    }

    public void ShowHealth(int health)
    {
        var full = _info.Kind switch
        {
            SiegeStructureKind.Wall => SiegeRules.WallHealth(_level),
            SiegeStructureKind.Gate => SiegeRules.GateHealth(_level),
            _ => SiegeRules.TowerHealth,
        };
        var state = health == 0 ? 0 : health < full ? 1 : 2;
        if (_state == state)
        {
            return;
        }

        _state = state;
        ClearParts();
        var depth = _info.Rect.Height * BattleSpace.CellSize;
        if (state == 0)
        {
            if (_info.Kind == SiegeStructureKind.Gate)
            {
                foreach (var sign in new[] { -1, 1 })
                {
                    var end = sign * (depth / 2 - 0.15f);
                    Part(Box, Oak, -0.07f, 0.058f, end, 0.74f, 0.09f, 0.11f, sign * 0.12f);
                    Part(Box, Cap, 0.15f, 0.047f, end - sign * 0.10f, 0.49f, 0.07f, 0.075f, -sign * 0.13f);
                    Part(Box, Shade, -0.21f, 0.10f, end, 0.075f, 0.06f, 0.15f);
                }
            }

            // Leave both the pick plane and the passage clear through the middle.
            for (var i = 0; i < 12; i++)
            {
                var size = 0.06f + (i % 3 * 0.04f);
                Part(Box, i % 3 == 0 ? Shade : Stone, ((i % 4) - 1.5f) * 0.10f, size * 0.3f,
                    (i % 2 == 0 ? 1 : -1) * ((depth * 0.5f) - 0.08f - (i / 4 * 0.10f)), size, size, size, i * 0.73f);
            }
        }
        else if (_info.Kind == SiegeStructureKind.Wall)
        {
            Wall(depth, state == 1);
        }
        else if (_info.Kind == SiegeStructureKind.Gate)
        {
            Gate(depth, state == 1);
        }
        else
        {
            var keep = _info.Kind == SiegeStructureKind.Keep;
            Tower(0, keep ? 1.02f : 0.72f, keep ? 1.54f : 1.16f, state == 1);
            if (keep)
            {
                Tower(-0.65f, 0.54f, 0.95f, false);
                Tower(0.65f, 0.54f, 0.95f, false);
            }
        }

        Upload();
    }

    private void Wall(float depth, bool damaged)
    {
        var h = _level == 3 ? 0.80f : 0.67f;
        if (Town == TownIds.Stronghold)
        {
            Palisade(depth, h, damaged);
            return;
        }

        Part(Box, Shade, 0, 0.10f, 0, 0.49f, 0.20f, depth);
        Part(Box, damaged ? Shade : Stone, 0, h / 2, 0, 0.40f, h, depth - 0.025f);
        if (!damaged)
        {
            Part(Box, Cap, 0, h, 0, 0.48f, 0.10f, depth - 0.02f);
            Part(Box, Oak, 0, h + 0.056f, 0, 0.25f, 0.02f, depth - 0.04f);
        }
        else
        {
            // Fractured coping above an exposed core.
            foreach (var end in new[] { -1, 1 })
            {
                Part(Box, Cap, 0, h, end * depth * 0.31f, 0.48f, 0.10f, depth * 0.37f);
                Part(Box, Oak, 0, h + 0.056f, end * depth * 0.31f, 0.25f, 0.02f, depth * 0.36f);
                Part(Box, Stone, 0, h + 0.025f, end * 0.18f, 0.40f, 0.09f, 0.19f, end * 0.37f);
            }
            Part(Box, Cap, -0.07f, h + 0.04f, 0.02f, 0.21f, 0.09f, 0.12f, -0.49f);
            Part(Box, Shade.Darkened(0.7f), 0.07f, h + 0.089f, 0.08f, 0.26f, 0.025f, 0.046f, 0.54f);
        }
        foreach (var side in new[] { -1, 1 })
        {
            Part(Box, Stone, 0, h / 2, side * ((depth / 2) - 0.09f), 0.48f, h + 0.16f, 0.15f);
            for (var i = -4; i <= 4; i++)
            {
                if (!damaged || Math.Abs(i) > 2)
                {
                    Merlon(side, i, h, i * depth / 10);
                }
            }
        }
    }

    private void Palisade(float depth, float h, bool damaged)
    {
        var pitch = depth / 12;
        for (var i = 0; i < 12; i++)
        {
            var z = ((i + 0.5f) * pitch) - (depth / 2);
            var height = damaged && i is >= 4 and <= 7 ? h / 2 : h + (i % 3 * 0.045f);
            Part(Round, i % 2 == 0 ? Stone : Oak, 0, height / 2, z, 0.33f, height, pitch);
            Part(Spire, Cap, 0, height + 0.10f, z, 0.33f, 0.20f, pitch);
        }

        foreach (var side in new[] { -1, 1 })
        {
            Part(Box, Shade, side * 0.16f, h * 0.4f, 0, 0.07f, 0.105f, depth);
            if (!damaged)
            {
                Part(Box, Oak, side * 0.16f, h * 0.85f, 0, 0.07f, 0.105f, depth);
            }
        }
    }

    private void Merlon(int side, int i, float h, float z)
    {
        switch (Town)
        {
            case TownIds.Inferno:
            case TownIds.Necropolis:
                var height = i % 2 == 0 ? 0.31f : 0.18f;
                Part(Pyramid, i % 2 == 0 ? Cap : Slate, side * 0.15f, h + (height / 2), z, 0.18f, height, 0.24f, Mathf.Pi / 4);
                break;
            case TownIds.Sylvan:
                Part(Spire, i % 2 == 0 ? Slate : Stone, side * 0.14f, h + 0.15f, z, 0.25f, 0.32f, 0.32f);
                break;
            case TownIds.SwampBestiary:
                Part(Dome, Cap, side * 0.15f, h + 0.05f, z, 0.19f, 0.27f, 0.25f);
                break;
            case TownIds.Dungeon:
            case TownIds.DragonUtopia:
                Part(Box, i % 3 == 0 ? Slate : Cap, side * 0.16f, h + 0.12f, z, 0.15f, 0.18f, 0.15f, Mathf.Pi / 4);
                break;
            default:
                Part(Box, Cap, side * 0.18f, h + 0.125f, z, 0.115f, 0.16f, 0.14f);
                break;
        }
    }

    private void Gate(float depth, bool damaged)
    {
        for (var i = 0; i < 12; i++)
        {
            var z = (((i + 0.5f) / 12) - 0.5f) * depth;
            var h = damaged && i is 4 or 5 or 7 ? 0.40f : 0.80f;
            Part(Box, i % 2 == 0 ? Oak : Oak.Darkened(0.12f), 0, h / 2, z, 0.28f, h, depth * 0.081f);
        }

        foreach (var sign in new[] { -1, 1 })
        {
            Tower(sign * ((depth / 2) - 0.23f), 0.47f, 1.04f, false);
            Part(Box, Shade, 0, 0.24f, sign * 0.38f, 0.33f, 0.09f, 0.72f);
            if (!damaged)
            {
                Part(Box, Gold, 0, 0.82f, sign * 0.38f, 0.38f, 0.06f, 0.71f);
            }
        }

        if (!damaged)
        {
            Part(Box, Slate, 0, 0.89f, 0, 0.47f, 0.08f, 0.63f);
            Crest();
        }
        else
        {
            Part(Box, Oak.Lightened(0.28f), 0.17f, 0.55f, -0.31f, 0.08f, 0.10f, 0.71f, lean: 0.62f);
            Part(Box, Shade, -0.17f, 0.55f, 0.29f, 0.08f, 0.10f, 0.63f, lean: -0.52f);
        }
    }

    private void Crest()
    {
        if (Town == TownIds.Haven)
        {
            Part(Round, Gold, 0, 0.95f, 0, 0.32f, 0.06f, 0.32f);
            for (var i = 0; i < 4; i++)
            {
                Part(Box, Gold, 0, 0.95f, 0, 0.05f, 0.04f, 0.48f, i * Mathf.Pi / 4);
            }
        }
        else if (Town is TownIds.Stronghold or TownIds.SwampBestiary or TownIds.DragonUtopia)
        {
            foreach (var sign in new[] { -1, 1 })
            {
                Part(Spire, Gold, 0, 1.10f, sign * 0.19f, 0.17f, 0.43f, 0.17f, lean: sign * 0.39f);
            }
        }
        else
        {
            Part(Pyramid, Gold, 0, 1.07f, 0, 0.39f, 0.31f, 0.51f);
        }
    }

    private void Tower(float z, float d, float h, bool damaged)
    {
        Part(Round, damaged ? Shade : Stone, 0, h / 2, z, d, h, d);
        Part(Round, Shade, 0, 0.10f, z, d * 1.1f, 0.20f, d * 1.1f);
        Part(Round, Cap, 0, h * 0.68f, z, d * 1.06f, 0.065f, d * 1.06f);
        Part(Round, Cap, 0, h, z, d * 1.12f, 0.13f, d * 1.12f);
        for (var i = 0; i < 6; i++)
        {
            var turn = (i + 0.5f) * Mathf.Pi / 3;
            Part(Box, Shade, Mathf.Sin(turn) * d * 0.48f, h * 0.84f, z + (Mathf.Cos(turn) * d * 0.48f),
                d * 0.12f, 0.18f, 0.045f, turn);
        }

        if (!damaged)
        {
            Roof(z, d, h);
        }
        else
        {
            Part(Round, Shade, 0, h + 0.075f, z, d * 0.84f, 0.038f, d * 0.84f);
            Part(Box, Oak, 0, h + 0.12f, z, d * 0.76f, 0.075f, 0.10f, 0.62f);
            Part(Box, Slate, -d * 0.15f, h + 0.13f, z + d * 0.23f, d * 0.44f, 0.11f, d * 0.18f, -0.3f);
        }
    }

    private void Roof(float z, float d, float h)
    {
        var y = h + 0.11f;
        Part(Round, Slate.Darkened(0.3f), 0, y, z, d * 1.21f, 0.07f, d * 1.21f);
        switch (Look.Roofs)
        {
            case RoofShape.Spikes:
                // The furnace has a hollow crown. The necropolis has a taller central needle.
                var inferno = Town == TownIds.Inferno;
                Part(Round, inferno ? Gold : Shade, 0, y + 0.044f, z, d * 0.72f, 0.05f, d * 0.72f);
                for (var i = 0; i < 6; i++)
                {
                    var angle = i * Mathf.Pi / 3;
                    var spike = d * (inferno ? 0.89f : 0.49f);
                    Part(Spire, i % 2 == 0 ? Stone : Slate, Mathf.Sin(angle) * d * 0.42f, y + (spike / 2),
                        z + (Mathf.Cos(angle) * d * 0.42f), d * 0.30f, spike, d * 0.30f, angle, inferno ? 0.27f : 0);
                }

                if (!inferno)
                {
                    Part(Spire, Slate, 0, y + (d * 0.56f), z, d * 0.75f, d * 1.12f, d * 0.75f);
                    Part(Spire, Gold, 0, y + d, z, d * 0.17f, d * 0.34f, d * 0.17f);
                }

                break;
            case RoofShape.Dome:
                Part(Dome, Slate, 0, y + (d * 0.12f), z, d * 1.13f, d * 0.92f, d * 1.13f);
                Part(Round, Gold, 0, y + (d * 0.20f), z, d * 1.14f, 0.045f, d * 1.14f);
                Part(Spire, Gold, 0, y + (d * 0.64f), z, d * 0.22f, d * 0.49f, d * 0.22f);
                break;
            case RoofShape.Pyramid:
                Part(Pyramid, Slate, 0, y + (d * 0.44f), z, d * 1.48f, d * 0.88f, d * 1.48f, Mathf.Pi / 4);
                Part(Pyramid, Gold, 0, y + (d * 0.94f), z, d * 0.38f, d * 0.6f, d * 0.38f);
                break;
            case RoofShape.Battlements:
                for (var i = 0; i < 8; i++)
                {
                    var angle = i * Mathf.Pi / 4;
                    Part(Box, Cap, Mathf.Sin(angle) * d * 0.47f, y + 0.10f, z + (Mathf.Cos(angle) * d * 0.47f),
                        d * 0.19f, 0.22f, d * 0.20f, angle);
                }

                break;
            default:
                var height = Town == TownIds.SwampBestiary ? d * 0.58f : d * 1.04f;
                Part(Spire, Slate, 0, y + (height / 2), z, d * 1.22f, height, d * 1.22f);
                if (Town == TownIds.Sylvan)
                {
                    Part(Spire, Slate.Lightened(0.14f), 0, y + (height * 0.81f), z, d * 0.9f, height * 0.76f, d * 0.9f);
                }

                Part(Spire, Gold, 0, y + height, z, d * 0.19f, d * 0.36f, d * 0.19f);
                break;
        }
    }
}
