using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Non-interactive architecture around the yard. All dimensions relative to the defender's edge.</summary>
internal partial class BattleTownscape : SiegeMasonry
{
    private Color Roof => Slate.Darkened(0.19f);
    private Color Facade => Stone.Darkened(0.24f);
    // Opaque masonry reserves the instance alpha for lamps and cloth.
    private Color Lit => Gold with { A = 0.25f };

    public void Bind(SiegeLayout layout, Material material)
    {
        Name = "Townscape";
        Configure(layout, material);
        Position = BattleSpace.ToWorld(BattleState.SiegeWidth, 0);
        var depth = BattleState.Height * BattleSpace.CellSize;
        var level = layout.FortLevel;
        // The near bank projects towards the final rank. Only a low terrace belongs here.
        Terrace(-3.28f, depth + 1.19f, 3.12f, -1);
        Gallery(level);
        if (level >= 2)
        {
            Landmark(-1.28f, -0.95f);
            Terrace(2.42f, 3.95f, 3.55f, 1);
            Terrace(2.82f, depth - 4.12f, 3.58f, -1);
            foreach (var rect in layout.Moat) Abutment(rect);
        }
        if (level == 3)
        {
            // A second row with a short return behind the market, visible when zooming out.
            Arcade(4.50f, -2.04f, 5);
            Arcade(5.62f, depth + 0.30f, 4);
        }
        Upload();
        if (OS.IsDebugBuild() && LaunchArguments.AutoInput is not null)
        {
            var triangles = GetChildren().OfType<MultiMeshInstance3D>().Sum(n =>
                n.Multimesh.InstanceCount * (n.Multimesh.Mesh.GetFaces().Length / 3));
            GD.Print($"Battle townscape: {triangles} triangles in {GetChildCount()} batches");
        }
    }

    private void Terrace(float x, float z, float length, int facing)
    {
        Part(Box, Shade, x, 0.08f, z, length, 0.16f, 0.30f);
        Part(Box, Facade, x, 0.20f, z, length, 0.15f, 0.34f);
        for (var i = -2; i <= 2; i++)
        {
            if (i >= 0)
            {
                var step = 0.075f * (3 - i);
                Part(Box, Facade, x, step / 2, z + facing * (0.25f + 0.13f * i), 0.87f, step, 0.15f);
            }
            if (i == 0) continue;
            var px = x + i * (length / 5);
            Part(Box, Stone, px, 0.30f, z, length / 5 - 0.02f, 0.065f, 0.40f);
        }
        foreach (var sign in new[] { -1, 1 })
        {
            var end = x + sign * (length / 2 - 0.17f);
            Part(Box, Facade, end, 0.235f, z, 0.34f, 0.47f, 0.39f);
            Part(Box, Stone, end, 0.49f, z, 0.38f, 0.08f, 0.43f);
            Lantern(end, 0.53f, z);
        }
    }

    private void Lantern(float x, float y, float z)
    {
        Part(Box, Shade, x, y + 0.09f, z, 0.14f, 0.18f, 0.14f);
        Part(Box, Lit, x, y + 0.19f, z, 0.12f, 0.16f, 0.12f);
        Part(Pyramid, Roof, x, y + 0.32f, z, 0.26f, 0.14f, 0.26f, Mathf.Pi / 4);
    }

    private void Gallery(int level)
    {
        var bays = level == 1 ? 3 : 5;
        var x = -4.7f + bays * 0.27f;
        Arcade(x, -1.02f, bays);
        if (level == 1) return;
        // An uncharged cloth on the street side. No player colour or hidden building information.
        Part(Box, Oak, -2.05f, 0.68f, -0.54f, 0.052f, 1.36f, 0.052f);
        Part(Box, Gold, -2.05f, 1.39f, -0.54f, 0.09f, 0.11f, 0.09f);
        Part(Box, Gold.Darkened(0.13f) with { A = 0.5f }, -2.34f, 1.18f, -0.54f, 0.58f, 0.26f, 0.033f);
    }

    private void Arcade(float x, float z, int bays)
    {
        var span = bays * 0.54f;
        var timber = Town is TownIds.Stronghold or TownIds.Sylvan or TownIds.SwampBestiary;
        Part(Box, Shade, x, 0.37f, z - 0.25f, span, 0.74f, 0.19f);
        Part(Box, Facade, x, 0.09f, z, span + 0.16f, 0.18f, 0.88f);
        for (var i = 0; i <= bays; i++)
        {
            var px = x - span / 2 + i * 0.54f;
            Part(timber ? Box : Round, timber ? Oak : Stone, px, 0.44f, z + 0.28f, 0.12f, 0.67f, 0.12f);
            Part(Box, Facade, px, 0.71f, z + 0.28f, 0.22f, 0.13f, 0.22f);
            if (i < bays)
                Part(Box, Lit, px + 0.27f, 0.44f, z - 0.14f, 0.15f, 0.23f, 0.035f);
        }
        Part(Box, Facade, x, 0.80f, z, span + 0.22f, 0.11f, 0.84f);
        foreach (var side in new[] { -1, 1 })
        {
            Part(Box, Roof, x, 0.96f, z + side * 0.24f, span + 0.32f, 0.105f, 0.61f, lean: side * 0.48f);
            Part(Box, Slate, x, 0.84f, z + side * 0.51f, span + 0.37f, 0.09f, 0.075f);
        }
        Part(Box, Oak, x, 1.11f, z, span + 0.36f, 0.09f, 0.10f);
    }

    private void Landmark(float x, float z)
    {
        Part(Box, Shade, x, 0.11f, z, 1.10f, 0.22f, 1.10f);
        Part(Box, Facade, x, 0.49f, z, 0.88f, 0.64f, 0.84f);
        Part(Box, Stone, x, 0.84f, z, 1.02f, 0.10f, 0.96f);
        switch (Town)
        {
            case TownIds.Haven:
                // Open bell loft and a hipped slate cap.
                foreach (var side in new[] { -1, 1 })
                    Part(Box, Oak, x + side * 0.32f, 1.09f, z, 0.12f, 0.48f, 0.59f);
                Part(Spire, Gold, x, 1.12f, z + 0.15f, 0.38f, 0.37f, 0.38f);
                Part(Round, Gold, x, 1.0f, z + 0.15f, 0.43f, 0.07f, 0.43f);
                Part(Pyramid, Roof, x, 1.54f, z, 1.56f, 0.54f, 1.56f, Mathf.Pi / 4);
                break;
            case TownIds.Academy:
            case TownIds.Conflux:
                Part(Round, Stone, x, 1.02f, z, 0.87f, 0.28f, 0.87f);
                Part(Dome, Roof, x, 1.16f, z, 1.08f, 0.91f, 1.08f);
                Part(Round, Oak, x, 1.14f, z, 1.11f, 0.08f, 1.11f);
                Part(Spire, Lit, x, 1.70f, z, 0.14f, 0.40f, 0.14f);
                break;
            case TownIds.Sylvan:
            case TownIds.SwampBestiary:
                Part(Round, Oak, x, 1.08f, z, 0.57f, 0.48f, 0.57f);
                Part(Spire, Roof, x, 1.30f, z, 1.52f, 0.62f, 1.52f);
                if (Town == TownIds.Sylvan)
                    Part(Spire, Slate, x, 1.61f, z, 1.05f, 0.60f, 1.05f);
                else
                    Part(Box, Gold, x, 1.27f, z + 0.46f, 0.12f, 0.97f, 0.12f);
                break;
            case TownIds.Stronghold:
                Part(Spire, Oak, x, 1.22f, z, 1.54f, 0.72f, 1.54f);
                foreach (var side in new[] { -1, 1 })
                    Part(Spire, Gold, x, 1.33f, z + side * 0.42f, 0.21f, 0.76f, 0.21f, lean: side * 0.54f);
                break;
            default:
                var fire = Town == TownIds.Inferno;
                Part(Pyramid, Roof, x, 1.31f, z, 1.20f, 1.05f, 1.20f, Mathf.Pi / 4);
                Part(Pyramid, Lit, x, 1.72f, z, 0.32f, 0.52f, 0.32f);
                if (fire || Town == TownIds.Dungeon)
                    foreach (var side in new[] { -1, 1 })
                        Part(Pyramid, fire ? Shade : Slate, x, 1.18f, z + side * 0.42f,
                            0.42f, fire ? 1.02f : 0.75f, 0.42f, lean: side * 0.38f);
                break;
        }
    }

    private void Abutment(CellRect rect)
    {
        var c = BattleSpace.CellSize;
        var z = rect.Y < SiegeRules.GateY ? (rect.Y + rect.Height) * c - 0.09f : rect.Y * c + 0.09f;
        for (var i = 0; i < rect.Width; i++)
        {
            var x = (rect.X - BattleState.SiegeWidth + i + 0.5f) * c;
            Part(Box, Shade, x, 0.035f, z, c - 0.01f, 0.07f, 0.16f);
            Part(Box, Stone, x, 0.082f, z, c - 0.02f, 0.05f, 0.17f);
        }
    }
}
