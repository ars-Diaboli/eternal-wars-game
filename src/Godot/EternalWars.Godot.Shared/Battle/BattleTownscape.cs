using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Non-interactive architecture around the yard. All dimensions relative to the defender's edge.</summary>
internal partial class BattleTownscape : SiegeMasonry
{
    private Color Roof => Town == TownIds.Necropolis ? new("302f39") : Slate.Darkened(0.19f);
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
        // The two pockets beside the houses stay clear of both the last column and the keep.
        Forecourt(0.72f, 1.27f, false);
        Forecourt(1.05f, depth - 1.18f, true);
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

    private void Forecourt(float x, float z, bool near)
    {
        switch (Town)
        {
            case TownIds.Haven:
                Supplies(x, z);
                break;
            case TownIds.Sylvan:
                // A braced sapling, with an amber lantern on the overhanging bough.
                Part(Round, Oak, x, 0.46f, z, 0.16f, 0.96f, 0.18f, lean: 0.13f);
                foreach (var side in new[] { -1, 1 })
                {
                    var px = x + side * 0.21f;
                    Part(Box, Oak.Lightened(0.15f), px, 0.31f, z, 0.08f, 0.77f, 0.10f, Mathf.Pi / 2, -side * 0.55f);
                    Part(Box, Oak, px, 0.96f, z + 0.09f, 0.14f, 0.61f, 0.13f, Mathf.Pi / 2, side * 1.10f);
                    Part(Dome, side > 0 ? Roof : Slate, px, 1.17f + side * 0.12f, z + 0.10f, 0.76f, 0.48f, 0.75f);
                }
                Lantern(x - 0.36f, 0.65f, z + 0.14f);
                break;
            case TownIds.Academy:
                // Stepped marble basin around a bronze jet.
                Part(Box, Facade, x, 0.08f, z, 0.88f, 0.16f, 0.88f);
                Part(Round, Stone, x, 0.22f, z, 0.86f, 0.15f, 0.86f);
                Part(Round, Slate, x, 0.30f, z, 0.73f, 0.025f, 0.73f);
                Part(Round, Oak, x, 0.46f, z, 0.16f, 0.30f, 0.16f);
                Part(Dome, new Color("8ad7ed") with { A = 0.25f }, x, 0.64f, z, 0.22f, 0.22f, 0.22f);
                break;
            case TownIds.Necropolis:
                for (var i = 0; i < (near ? 3 : 2); i++)
                {
                    var px = x + i * 0.41f;
                    var pz = z + i * 0.12f;
                    Part(Box, Stone, px, 0.09f, pz, 0.36f, 0.18f, 0.75f);
                    Part(Box, Cap, px, 0.19f, pz, 0.32f, 0.06f, 0.70f);
                    Part(Box, Facade, px, 0.32f, pz - 0.32f, 0.35f, 0.64f, 0.13f);
                    Part(Pyramid, Stone, px, 0.74f, pz - 0.32f, 0.55f, 0.23f, 0.25f);
                    Part(Box, Oak, px, 0.47f, pz - 0.25f, 0.065f, 0.19f, 0.03f);
                }
                break;
            case TownIds.Inferno:
            case TownIds.Dungeon:
                // Ore stockpile or hot ingots on a cooling grate.
                var hot = Town == TownIds.Inferno;
                Part(Box, Shade, x, 0.12f, z, 0.90f, 0.24f, 0.72f);
                Part(Box, hot ? Lit : Oak, x, 0.25f, z, 0.77f, 0.04f, 0.58f);
                for (var i = -2; i <= 2; i++)
                {
                    var px = x + i * 0.16f;
                    Part(Box, Stone, px, 0.29f, z, 0.095f, 0.09f, 0.74f);
                    if (hot)
                        Part(Box, i % 2 == 0 ? Cap : Slate, px, 0.40f, z + i * 0.06f, 0.13f, 0.15f, 0.32f);
                    else
                        Part(Pyramid, i == 0 ? Lit : Slate.Lightened(0.22f), px, 0.46f, z + i % 2 * 0.16f,
                            0.36f, 0.87f - Math.Abs(i) * 0.18f, 0.35f, Mathf.Pi / 2, i * 0.21f);
                }
                break;
            case TownIds.Stronghold:
                // Stacked palisade timber. Expose the pale cut ends towards the camera.
                for (var i = 0; i < (near ? 5 : 3); i++)
                {
                    var px = x + (i < 3 ? i - 1 : i - 3.5f) * 0.28f;
                    var py = i < 3 ? 0.14f : 0.38f;
                    var end = z + i % 3 * 0.06f + 0.36f;
                    Part(Round, Facade, px, py, end - 0.38f, 0.28f, 0.76f, 0.28f, lean: Mathf.Pi / 2);
                    Part(Round, Oak, px, py, end, 0.22f, 0.02f, 0.22f, lean: Mathf.Pi / 2);
                }
                break;
            case TownIds.SwampBestiary:
                // Eggs in a reed-lined nest on the stilt walk.
                for (var i = -2; i <= 2; i++)
                    Part(Box, i % 2 == 0 ? Facade : Oak, x, 0.09f, z + i * 0.17f, 0.93f, 0.18f, 0.15f);
                Part(Round, Roof, x, 0.26f, z, 0.79f, 0.19f, 0.75f);
                Part(Round, Shade, x, 0.36f, z, 0.69f, 0.035f, 0.65f);
                for (var i = -1; i <= 1; i++)
                    Part(Dome, i == 0 ? new Color("55d5bc") with { A = 0.25f } : Cap, x + i * 0.21f, 0.48f,
                        z + (i == 0 ? -0.10f : 0.10f), 0.24f, 0.37f, 0.24f, Mathf.Pi / 2, i * 0.26f);
                break;
        }
    }

    private void Supplies(float x, float z)
    {
        for (var i = 0; i < 3; i++)
        {
            var px = x + (i % 2) * 0.38f;
            var pz = z + (i / 2) * 0.40f;
            var height = 0.46f - i * 0.065f;
            Part(Round, Oak, px, height / 2, pz, 0.32f, height, 0.32f);
            // Only the front keg exposes its foot hoop from the battle camera.
            if (i == 2)
                Part(Round, Shade, px, height * 0.17f, pz, 0.35f, 0.048f, 0.35f);
            Part(Round, Shade, px, height * 0.80f, pz, 0.35f, 0.048f, 0.35f);
            Part(Round, Oak.Lightened(0.28f), px, height, pz, 0.28f, 0.025f, 0.28f);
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
        GalleryRoof(x, -1.02f, bays);
        if (level == 1) return;
        // An uncharged cloth on the street side. No player colour or hidden building information.
        Part(Box, Oak, -2.05f, 0.68f, -0.54f, 0.052f, 1.36f, 0.052f);
        Part(Box, Gold, -2.05f, 1.39f, -0.54f, 0.09f, 0.11f, 0.09f);
        Part(Box, Gold.Darkened(0.13f) with { A = 0.5f }, -2.34f, 1.18f, -0.54f, 0.58f, 0.26f, 0.033f);
    }

    // Break the far roofline above the front arcade. Leave the two distant rows quieter.
    private void GalleryRoof(float x, float z, int bays)
    {
        switch (Town)
        {
            case TownIds.Sylvan:
                // A second open gallery with an overhanging canopy and amber pendants.
                Part(Box, Oak, x, 1.15f, z, 1.57f, 0.10f, 0.76f);
                foreach (var side in new[] { -1, 1 })
                {
                    var px = x + side * 0.58f;
                    Part(Box, Oak, px, 1.39f, z, 0.14f, 0.52f, 0.47f, Mathf.Pi / 2, side * 0.21f);
                    Part(Spire, Slate, px, 1.61f, z, 1.18f, 0.51f, 1.25f);
                    Part(Box, Oak, px, 1.20f, z + 0.44f, 0.04f, 0.41f, 0.04f);
                    Part(Dome, Lit, px, 0.95f, z + 0.44f, 0.14f, 0.21f, 0.14f);
                }
                Part(Spire, Roof, x, 1.78f, z, 1.39f, 0.64f, 1.30f);
                Part(Box, Oak, x, 1.46f, z, 1.43f, 0.09f, 0.42f);
                break;
            case TownIds.Academy:
                // Two bronze meridians sit in intersecting vertical planes on a stone drum.
                Part(Round, Stone, x, 1.08f, z, 0.85f, 0.35f, 0.85f);
                Part(Round, Oak, x, 1.24f, z, 0.97f, 0.08f, 0.97f);
                Part(Dome, Lit, x, 1.57f, z, 0.26f, 0.26f, 0.26f);
                foreach (var turn in new[] { 0.26f, 1.83f })
                {
                    for (var i = 0; i < 10; i++)
                    {
                        var a = i * Mathf.Tau / 10;
                        var r = 0.40f * Mathf.Cos(a);
                        Part(Box, Gold, x + r * Mathf.Sin(turn), 1.57f + 0.40f * Mathf.Sin(a), z + r * Mathf.Cos(turn),
                            0.053f, 0.28f, 0.055f, turn, -a);
                    }
                }
                break;
            case TownIds.Inferno:
                // The foundry stacks open to the glow of the furnace below.
                for (var i = -1; i <= 1; i++)
                {
                    var px = x + i * 0.52f;
                    var h = i == 0 ? 1.89f : 1.43f - i * 0.12f;
                    Part(Box, Stone, px, (h + 0.88f) / 2, z, 0.36f, h - 0.88f, 0.41f);
                    Part(Box, Cap, px, h - 0.17f, z, 0.39f, 0.07f, 0.44f);
                    Part(Box, Oak, px, h, z, 0.48f, 0.13f, 0.52f);
                    Part(Box, Lit, px, h + 0.07f, z, 0.27f, 0.018f, 0.30f);
                }
                break;
            case TownIds.Necropolis:
            case TownIds.Dungeon:
                var crypt = Town == TownIds.Necropolis;
                for (var i = -1; i <= 1; i++)
                {
                    var px = x + i * 0.59f;
                    var height = i == 0 ? 0.88f : 0.58f;
                    Part(Box, Stone, px, 0.67f, z + 0.44f, 0.43f, 0.80f, 0.36f);
                    Part(Box, Shade, px, 0.63f, z + 0.63f, 0.27f, 0.63f, 0.06f);
                    Part(Box, Lit, px, 0.66f, z + 0.67f, 0.073f, 0.32f, 0.04f);
                    Part(Pyramid, crypt ? Stone : Slate, px, 1.05f + height / 2, z + 0.40f,
                        0.81f, height, 0.94f, Mathf.Pi / 4, crypt ? 0 : i * 0.39f);
                    Part(Box, Cap, px, 1.04f, z + 0.40f, 0.58f, 0.06f, 0.68f);
                }
                break;
            case TownIds.Stronghold:
            case TownIds.SwampBestiary:
                // Hide tents and layered reed shelters follow the spacing of the posts.
                var hide = Town == TownIds.Stronghold;
                var count = bays == 3 ? 1 : 2;
                for (var i = 0; i < count; i++)
                {
                    var px = x + (i * 2 - count + 1) * 0.63f;
                    Part(Round, Facade, px, 1.08f, z, 0.96f, 0.43f, 0.92f);
                    Part(Spire, hide ? Oak : Slate, px, 1.48f, z, 1.60f, hide ? 0.72f : 0.53f, 1.53f);
                    if (hide)
                    {
                        Part(Round, Facade, px, 1.74f, z, 0.44f, 0.09f, 0.43f);
                        foreach (var side in new[] { -1, 1 })
                            Part(Spire, Gold, px + side * 0.42f, 1.44f, z + 0.40f, 0.18f, 0.63f, 0.21f,
                                Mathf.Pi / 2, side * 0.53f);
                    }
                    else
                    {
                        Part(Spire, Cap, px, 1.74f, z, 1.15f, 0.54f, 1.12f);
                        Part(Box, Oak, px, 1.94f, z, 0.11f, 0.40f, 0.12f);
                    }
                }
                break;
        }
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
                Part(Round, Oak, x, 1.08f, z, 0.57f, 0.48f, 0.57f);
                Part(Spire, Roof, x, 1.30f, z, 1.52f, 0.62f, 1.52f);
                Part(Spire, Slate, x, 1.61f, z, 1.05f, 0.60f, 1.05f);
                break;
            case TownIds.SwampBestiary:
                // A serpentine stone totem with shell eyes, rising out of the ruined plinth.
                for (var i = 0; i < 3; i++)
                    Part(Round, i == 1 ? Stone : Facade, x, 0.95f + i * 0.20f, z, 0.85f, 0.25f, 0.78f,
                        i, i == 1 ? 0.20f : -0.13f);
                Part(Dome, Stone, x, 1.58f, z + 0.19f, 0.78f, 0.50f, 0.78f);
                foreach (var side in new[] { -1, 1 })
                {
                    Part(Dome, Cap, x + side * 0.23f, 1.75f, z + 0.39f, 0.27f, 0.24f, 0.25f);
                    Part(Box, Shade, x + side * 0.23f, 1.77f, z + 0.50f, 0.06f, 0.13f, 0.05f);
                    Part(Spire, Cap, x + side * 0.42f, 1.28f, z + 0.27f, 0.22f, 0.78f, 0.22f,
                        Mathf.Pi / 2, side * 0.31f);
                }
                break;
            case TownIds.Stronghold:
                Part(Spire, Oak, x, 1.22f, z, 1.54f, 0.72f, 1.54f);
                foreach (var side in new[] { -1, 1 })
                    Part(Spire, Gold, x, 1.33f, z + side * 0.42f, 0.21f, 0.76f, 0.21f, lean: side * 0.54f);
                break;
            case TownIds.Inferno:
                for (var i = 0; i < 3; i++)
                {
                    var size = 1.03f - i * 0.18f;
                    var y = 0.97f + i * 0.20f;
                    Part(Box, Stone, x, y, z, size, 0.20f, size);
                    Part(Box, Shade, x, y + 0.08f, z, size + 0.06f, 0.07f, size + 0.06f);
                }
                Part(Box, Lit, x, 1.50f, z, 0.49f, 0.04f, 0.49f);
                Part(Pyramid, Lit, x, 1.66f, z, 0.38f, 0.44f, 0.34f, lean: 0.24f);
                Part(Box, Lit, x, 0.51f, z + 0.43f, 0.43f, 0.42f, 0.03f);
                break;
            case TownIds.Necropolis:
                Part(Box, Facade, x, 1.12f, z, 0.59f, 0.52f, 0.59f);
                Part(Box, Cap, x, 1.32f, z, 0.63f, 0.075f, 0.63f);
                Part(Pyramid, Roof, x, 1.62f, z, 0.84f, 0.56f, 0.84f, Mathf.Pi / 4);
                Part(Pyramid, Lit, x, 1.88f, z, 0.24f, 0.35f, 0.24f);
                break;
            default:
                Part(Pyramid, Roof, x, 1.31f, z, 1.20f, 1.05f, 1.20f, Mathf.Pi / 4);
                Part(Pyramid, Lit, x, 1.72f, z, 0.32f, 0.52f, 0.32f);
                if (Town == TownIds.Dungeon)
                    foreach (var side in new[] { -1, 1 })
                        Part(Pyramid, Slate, x, 1.18f, z + side * 0.42f,
                            0.42f, 0.75f, 0.42f, lean: side * 0.38f);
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
