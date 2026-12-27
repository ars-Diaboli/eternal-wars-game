using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;
using Godot;
using static EternalWars.Godot.Shared.Map.PlaceholderLooks;
using static EternalWars.Godot.Shared.Map.SiteLooks;
using static EternalWars.Godot.Shared.Map.SceneryLooks;

namespace EternalWars.Godot.Shared.Map;

internal static class TownLooks
{
    // ---- Towns ----

    private enum KeepRoof
    {
        Pyramid,
        Dome,
        Spire,
    }

    /// <summary>What a wall's or a tower's top carries: square merlons, sharpened stakes or spikes, or rounded caps.</summary>
    private enum Crenel
    {
        Merlons,
        Stakes,
        Rounded,
    }

    /// <summary>A faction's town look: the walls' stone, the roofs' colour, the keep's roof, the towers' roofs (cone or dome) and the walls' tops.</summary>
    private sealed record TownStyle(Color Wall, Color Roof, KeepRoof Keep, bool DomedTowers, float SpireHeight, Crenel Top);

    // Positions in the individual town workshops, behind each gate.
    // Work entirely in the authored coordinates so every addition follows the fitted model.
    internal static void Courtyard(KnownObject known, Transform3D place, Action<Vector3, Basis, Vector3, Color> piece)
    {
        var stage = known.Look.Courtyard;
        var faction = known.Definition.Town?.Value;
        var style = TownLook(faction);
        var trim = new Color("b18b5d");
        var timber = new Color("563924");
        var cloth = style.Roof.Lerp(new Color("88694a"), .34f);
        void Box(Vector3 at, Vector3 size, Color paint, float tilt = 0) =>
            piece(size, place.Basis * new Basis(Vector3.Back, tilt), place * at, paint);

        // A cloth merchant, then a second covered counter on the opposite side.
        for (var side = -1; side <= (stage >= 2 ? 1 : -1); side += 2)
        {
            var left = side < 0;
            var (x, z) = faction switch
            {
                "academy" => (side * .64f, left ? 1.08f : .04f),
                "inferno" => left ? (-.68f, .8f) : (.43f, 1.08f),
                "dungeon" => (side * .6f, left ? 1.04f : .8f),
                "stronghold" => left ? (-.44f, .8f) : (.48f, .4f),
                "swamp-bestiary" => left ? (-.45f, 1.16f) : (.8f, .04f),
                _ => (side * .64f, .8f),
            };
            var baseY = faction == "swamp-bestiary" && left ? .26f : .13f;
            Box(new(x, baseY + .082f, z), new(.32f, .211f, .43f), timber);
            Box(new(x, baseY + .205f, z), new(.35f, .043f, .47f), trim);
            foreach (var end in new[] { -.19f, .19f })
            {
                Box(new(x - side * .14f, baseY + .33f, z + end), new(.032f, .35f, .032f), timber);
                Box(new(x + side * .14f, baseY + .39f, z + end), new(.032f, .47f, .032f), timber);
            }

            for (var k = -2; k <= 2; k++)
            {
                var colour = k % 2 == 0 ? cloth : style.Wall.Lerp(trim, .46f);
                Box(new(x, baseY + .56f, z + k * .105f), new(.45f, .033f, .106f), colour, side * .40f);
                Box(new(x - side * .199f, baseY + .43f, z + k * .105f), new(.028f, .093f, .106f), colour);
            }
        }

        if (stage >= 3)
        {
            // Step the runner down the sloping timber walks, clear of the inner landmarks.
            for (var i = 0; i < 4; i++)
            {
                var y = faction switch
                {
                    "sylvan" => .269f - i * .016f,
                    "swamp-bestiary" => .335f - i * .017f,
                    "inferno" => .211f,
                    _ => .196f,
                };
                var z = .867f + i * .17f;
                Box(new(0, y, z), new(.418f, .022f, .174f), cloth.Darkened(.16f));
                Box(new(-.185f, y+.014f, z), new(.025f, .012f, .17f), trim);
                Box(new(.185f, y+.014f, z), new(.025f, .012f, .17f), trim);
                piece(new(.096f, .016f, .096f), place.Basis * new Basis(Vector3.Up, Mathf.Pi / 4),
                    place * new Vector3(0, y+.014f, z), trim);
            }
        }
    }

    private static TownStyle TownLook(string? town) => town switch
    {
        "haven" => new(new Color(0.64f, 0.62f, 0.58f), new Color(0.22f, 0.36f, 0.64f), KeepRoof.Pyramid, false, 0.8f, Crenel.Merlons),
        "sylvan" => new(new Color(0.58f, 0.52f, 0.40f), new Color(0.22f, 0.46f, 0.22f), KeepRoof.Spire, false, 1.1f, Crenel.Rounded),
        "academy" => new(new Color(0.84f, 0.82f, 0.76f), new Color(0.26f, 0.46f, 0.72f), KeepRoof.Dome, true, 0.6f, Crenel.Merlons),
        "necropolis" => new(new Color(0.32f, 0.32f, 0.34f), new Color(0.34f, 0.24f, 0.40f), KeepRoof.Spire, false, 1.4f, Crenel.Stakes),
        "inferno" => new(new Color(0.30f, 0.22f, 0.20f), new Color(0.66f, 0.20f, 0.10f), KeepRoof.Spire, false, 1.3f, Crenel.Stakes),
        "dungeon" => new(new Color(0.36f, 0.32f, 0.38f), new Color(0.44f, 0.24f, 0.52f), KeepRoof.Dome, true, 0.7f, Crenel.Merlons),
        "stronghold" => new(new Color(0.50f, 0.38f, 0.26f), new Color(0.62f, 0.44f, 0.22f), KeepRoof.Pyramid, false, 0.7f, Crenel.Stakes),
        "swamp-bestiary" => new(new Color(0.42f, 0.44f, 0.32f), new Color(0.38f, 0.46f, 0.24f), KeepRoof.Pyramid, false, 0.8f, Crenel.Rounded),
        _ => new(new Color(0.56f, 0.55f, 0.52f), new Color(0.45f, 0.45f, 0.45f), KeepRoof.Pyramid, false, 0.8f, Crenel.Merlons),
    };

    /// <summary>
    /// A town (7 × 7 with its corners cut, entered at the bottom middle): a curtain wall round the whole footprint, its corners cut on the
    /// diagonal, eight towers where it bends and a square tower on each side; a gatehouse set back between two great towers, so the hero stands
    /// in the gate's mouth; a citadel at the back on its platform (the keep with its turrets, the great tower and a second one, the great hall
    /// before them); the faction's landmark and a tall tower in the back corners; streets of houses on either side, a market square with a
    /// well and stalls on the road from the gate. Highest at the back, so the town stays readable from the strategy camera.
    /// </summary>
    internal static void Town(Kit kit, string? town)
    {
        var style = TownLook(town);
        // Drawn 7 % smaller about its middle, so no tower or wall reaches past the footprint's edge or into its cut corners (free cells).
        kit.ScaleAbout(new Vector3((kit.X0 + kit.X1) / 2f, 0, (kit.Z0 + kit.Z1) / 2f), TownScale);
        var (left, right, back, front) = (kit.X0 - 0.3f, kit.X1 + 0.3f, kit.Z0 - 0.3f, kit.Z1 + 0.3f);
        const float Cut = 1.1f;
        var gate = kit.Entrance?.X ?? (kit.X0 + kit.X1) / 2f;
        var centreX = (kit.X0 + kit.X1) / 2f;

        // The curtain wall, an octagon: the back and the sides higher than the front, which leaves the town in view.
        var bends = new[]
        {
            new Vector3(left, 0, back + Cut), new Vector3(left + Cut, 0, back), new Vector3(right - Cut, 0, back), new Vector3(right, 0, back + Cut),
            new Vector3(right, 0, front - Cut), new Vector3(right - Cut, 0, front), new Vector3(left + Cut, 0, front), new Vector3(left, 0, front - Cut),
        };
        var (gateLeft, gateRight) = (new Vector3(gate - 0.95f, 0, front - 0.22f), new Vector3(gate + 0.95f, 0, front - 0.22f));
        for (var i = 0; i < bends.Length; i++)
        {
            var (from, to) = (bends[i], bends[(i + 1) % bends.Length]);
            var height = Math.Max(from.Z, to.Z) >= front - 0.01f ? 0.75f : 0.95f;
            if (i == 5)
            {
                // The front, broken by the gate.
                TownWall(kit, from, new Vector3(gateRight.X, 0, front), height, style);
                TownWall(kit, new Vector3(gateLeft.X, 0, front), to, height, style);
            }
            else
            {
                TownWall(kit, from, to, height, style);
            }
        }

        for (var i = 0; i < bends.Length; i++)
        {
            var atFront = bends[i].Z >= front - 0.01f;
            var atBack = bends[i].Z <= back + 0.01f;
            TownTower(kit, bends[i], 0.36f, atBack ? 1.75f : atFront ? 1.35f : 1.55f, style, slits: !atBack);
        }

        // A square tower halfway along each side and behind the citadel.
        foreach (var at in new[] { new Vector3(left, 0, (back + front) / 2), new Vector3(right, 0, (back + front) / 2) })
        {
            kit.Box(new Vector3(0.62f, 1.35f, 0.62f), at, style.Wall.Darkened(0.05f));
            kit.Box(new Vector3(0.72f, 0.1f, 0.72f), at + new Vector3(0, 1.35f, 0), style.Wall.Darkened(0.15f));
            kit.Pyr(0.4f, 0.55f, at + new Vector3(0, 1.45f, 0), style.Roof);
            kit.Box(new Vector3(0.06f, 0.2f, 0.02f), at + new Vector3(0, 0.75f, 0.32f), Paint.Doorway);
        }

        Gatehouse(kit, gate, front, gateLeft, gateRight, style);
        Citadel(kit, new Vector3(centreX, 0, kit.Z0 + 1.15f), style);
        Landmark(kit, town, new Vector3(kit.X1 - 0.95f, 0, kit.Z0 + 1.0f), style);
        TownTower(kit, new Vector3(kit.X0 + 0.95f, 0, kit.Z0 + 1.05f), 0.32f, 2.5f, style with { Wall = style.Wall.Lightened(0.06f) }, slits: true);

        // The road from the gate to the hall, and the market square on it.
        var road = new Color(0.52f, 0.47f, 0.4f).Lerp(style.Wall, 0.3f);
        kit.Box(new Vector3(0.55f, 0.02f, front - 0.5f - (kit.Z0 + 2.6f)), new Vector3(gate, 0, (front - 0.5f + kit.Z0 + 2.6f) / 2), road);
        var square = new Vector3(gate, 0, kit.Z0 + 4.0f);
        kit.Box(new Vector3(1.5f, 0.025f, 1.2f), square, road.Lightened(0.08f));
        kit.Cyl(0.24f, 0.16f, square, Paint.Stone);
        kit.Cyl(0.19f, 0.17f, square, new Color(0.25f, 0.42f, 0.6f));
        kit.Cyl(0.05f, 0.42f, square, Paint.Stone.Lightened(0.1f));
        kit.Ball(0.08f, 0, square + new Vector3(0, 0.5f, 0), style.Roof.Lightened(0.2f));
        Stall(kit, square + new Vector3(-0.62f, 0, -0.1f), Paint.Awning);
        Stall(kit, square + new Vector3(0.62f, 0, 0.15f), Paint.Awning2);

        // The streets: two rows of houses on each side of the road, from the citadel to the front wall.
        var slot = 0;
        foreach (var x in new[] { kit.X0 + 0.7f, kit.X0 + 1.5f, kit.X1 - 1.5f, kit.X1 - 0.7f })
        {
            foreach (var z in new[] { kit.Z0 + 2.3f, kit.Z0 + 3.15f, kit.Z0 + 4.0f, kit.Z0 + 4.85f })
            {
                slot++;
                var inner = Math.Abs(x - centreX) < 2f;
                if (inner && z < kit.Z0 + 3f)
                {
                    continue; // beside the great hall
                }

                var at = new Vector3(x, 0, z) + new Vector3((kit.Noise(slot, 1, 31) - 0.5f) * 0.12f, 0, (kit.Noise(slot, 2, 31) - 0.5f) * 0.1f);
                var gap = kit.Noise(slot, 3, 31);
                if (town == "sylvan" && gap < 0.3f)
                {
                    Tree(kit, at, 0.9f + (0.4f * gap), pine: false);
                    continue;
                }

                if (gap < 0.1f)
                {
                    continue; // a yard
                }

                TownHouse(kit, at, slot, style);
            }
        }

        foreach (var at in new[] { new Vector3(kit.X0 + 1.15f, 0, kit.Z1 - 0.25f), new Vector3(kit.X1 - 1.15f, 0, kit.Z1 - 0.25f) })
        {
            TownHouse(kit, at, ++slot, style);
        }
    }

    /// <summary>How much smaller than its footprint's outline a town is drawn.</summary>
    private const float TownScale = 0.93f;

    /// <summary>A stretch of curtain wall from <paramref name="from"/> to <paramref name="to"/>, a piece per tile, its top crenellated.</summary>
    private static void TownWall(Kit kit, Vector3 from, Vector3 to, float height, TownStyle style)
    {
        const float Thick = 0.24f;
        var run = to - from;
        var length = run.Length();
        if (length < 0.05f)
        {
            return;
        }

        var turn = Mathf.RadToDeg(Mathf.Atan2(-run.Z, run.X));
        var pieces = Math.Max(1, (int)Math.Ceiling(length / 1.0f));
        var step = length / pieces;
        for (var p = 0; p < pieces; p++)
        {
            var centre = from + (run * ((p + 0.5f) / pieces));
            kit.Add(ModelShape.Box, new Vector3(step + 0.02f, height, Thick), centre + new Vector3(0, height / 2, 0), style.Wall, new Vector3(0, turn, 0));
            kit.Add(ModelShape.Box, new Vector3(step + 0.02f, 0.08f, Thick + 0.08f), centre + new Vector3(0, height - 0.04f, 0), style.Wall.Darkened(0.12f), new Vector3(0, turn, 0));
            kit.Add(ModelShape.Box, new Vector3(step + 0.02f, 0.12f, Thick + 0.06f), centre + new Vector3(0, 0.06f, 0), style.Wall.Darkened(0.2f), new Vector3(0, turn, 0));
        }

        var merlons = Math.Max(2, (int)(length / 0.3f));
        for (var m = 0; m < merlons; m++)
        {
            var at = from + (run * ((m + 0.5f) / merlons)) + new Vector3(0, height, 0);
            switch (style.Top)
            {
                case Crenel.Stakes:
                    kit.Pyr(0.07f, 0.2f, at, style.Wall.Darkened(0.1f), turn);
                    break;
                case Crenel.Rounded:
                    kit.Ball(0.08f, 0.07f, at + new Vector3(0, 0.03f, 0), style.Wall.Darkened(0.05f));
                    break;
                default:
                    kit.Add(ModelShape.Box, new Vector3(0.14f, 0.14f, Thick), at + new Vector3(0, 0.07f, 0), style.Wall, new Vector3(0, turn, 0));
                    break;
            }
        }
    }

    /// <summary>A round wall tower: a battered foot, the shaft, a corbelled parapet, then a cone (or a dome); arrow slits facing the viewer.</summary>
    private static void TownTower(Kit kit, Vector3 at, float radius, float height, TownStyle style, bool slits)
    {
        kit.Cyl(radius + 0.06f, 0.2f, at, style.Wall.Darkened(0.18f));
        kit.Cyl(radius, height, at, style.Wall);
        kit.Cyl(radius + 0.07f, 0.16f, at + new Vector3(0, height - 0.04f, 0), style.Wall.Darkened(0.12f));
        var top = at + new Vector3(0, height + 0.12f, 0);
        if (style.DomedTowers)
        {
            kit.Cyl(radius + 0.02f, 0.1f, top, style.Wall.Lightened(0.05f));
            kit.Ball(radius + 0.04f, radius * 0.9f, top + new Vector3(0, 0.1f, 0), style.Roof);
            kit.Cyl(0.02f, 0.25f, top + new Vector3(0, 0.1f + (radius * 0.85f), 0), Paint.Gold);
        }
        else
        {
            kit.Cone(radius + 0.1f, style.SpireHeight * (0.7f + radius), top, style.Roof);
        }

        if (slits)
        {
            foreach (var y in new[] { 0.45f * height, 0.75f * height })
            {
                kit.Box(new Vector3(0.05f, 0.18f, 0.02f), at + new Vector3(0, y, radius - 0.005f), Paint.Doorway);
            }
        }
    }

    /// <summary>The gate: two great towers, the gatehouse set back between them with its arch and portcullis, short walls to the towers.</summary>
    private static void Gatehouse(Kit kit, float gate, float front, Vector3 towerLeft, Vector3 towerRight, TownStyle style)
    {
        TownTower(kit, towerLeft, 0.42f, 1.85f, style, slits: true);
        TownTower(kit, towerRight, 0.42f, 1.85f, style, slits: true);
        var house = new Vector3(gate, 0, front - 0.95f);
        kit.Box(new Vector3(1.25f, 1.25f, 0.6f), house, style.Wall.Lightened(0.04f));
        kit.Box(new Vector3(1.35f, 0.1f, 0.7f), house + new Vector3(0, 1.25f, 0), style.Wall.Darkened(0.12f));
        kit.Roof(1.3f, 0.7f, 0.45f, house + new Vector3(0, 1.35f, 0), style.Roof, alongX: true);
        kit.Box(new Vector3(0.6f, 0.78f, 0.04f), house + new Vector3(0, 0, 0.31f), Paint.Doorway);
        kit.Cyl(0.3f, 0.04f, house + new Vector3(0, 0.6f, 0.31f), Paint.Doorway); // the arch's head
        for (var b = -2; b <= 2; b++)
        {
            kit.Box(new Vector3(0.03f, 0.5f, 0.03f), house + new Vector3(b * 0.12f, 0.28f, 0.34f), Paint.Iron);
        }

        kit.Box(new Vector3(0.58f, 0.03f, 0.03f), house + new Vector3(0, 0.5f, 0.34f), Paint.Iron);
        kit.Box(new Vector3(0.36f, 0.24f, 0.02f), house + new Vector3(0, 0.92f, 0.31f), style.Roof.Lightened(0.15f)); // the arms over the gate
        foreach (var side in new[] { -1, 1 })
        {
            kit.Box(new Vector3(0.18f, 0.95f, 0.62f), new Vector3(gate + (side * 0.66f), 0, front - 0.45f), style.Wall.Darkened(0.05f));
        }
    }

    /// <summary>
    /// The citadel at the back: a platform, the keep with a turret at each corner under the faction's roof, the great tower behind on the
    /// left and a second tower on the right (the town's highest points), the great hall in front with its doors towards the square.
    /// </summary>
    private static void Citadel(Kit kit, Vector3 at, TownStyle style)
    {
        var stone = style.Wall.Lightened(0.05f);
        kit.Box(new Vector3(2.7f, 0.28f, 2.1f), at + new Vector3(0, 0, 0.15f), style.Wall.Darkened(0.15f));
        var floor = at + new Vector3(0, 0.28f, 0);
        kit.Box(new Vector3(1.7f, 1.45f, 1.4f), floor, stone);
        kit.Box(new Vector3(1.8f, 0.1f, 1.5f), floor + new Vector3(0, 1.45f, 0), style.Wall.Darkened(0.1f));
        for (var i = 0; i < 3; i++)
        {
            kit.Box(new Vector3(0.1f, 0.24f, 0.02f), floor + new Vector3(-0.5f + (i * 0.5f), 0.95f, 0.71f), Paint.Doorway);
        }

        var top = floor + new Vector3(0, 1.55f, 0);
        switch (style.Keep)
        {
            case KeepRoof.Dome:
                kit.Cyl(0.68f, 0.25f, top, stone);
                kit.Ball(0.72f, 0.62f, top + new Vector3(0, 0.25f, 0), style.Roof);
                kit.Cyl(0.03f, 0.45f, top + new Vector3(0, 0.82f, 0), Paint.Gold);
                break;
            case KeepRoof.Spire:
                kit.Pyr(0.82f, 1.6f, top, style.Roof);
                break;
            default:
                kit.Pyr(0.92f, 0.95f, top, style.Roof);
                break;
        }

        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            var turret = floor + new Vector3(sx * 0.85f, 0, sz * 0.7f);
            kit.Cyl(0.17f, 1.9f, turret, stone);
            kit.Cone(0.23f, 0.55f, turret + new Vector3(0, 1.9f, 0), style.Roof);
        }

        TownTower(kit, floor + new Vector3(-1.05f, 0, -0.75f), 0.44f, 3.2f, style with { Wall = stone }, slits: true);
        TownTower(kit, floor + new Vector3(1.05f, 0, -0.7f), 0.3f, 2.5f, style with { Wall = stone }, slits: true);

        var hall = at + new Vector3(0, 0, 1.45f);
        House(kit, hall, 2.0f, 0.75f, 0.85f, stone.Darkened(0.05f), style.Roof.Darkened(0.08f), 0.5f, alongX: true);
        kit.Box(new Vector3(0.4f, 0.52f, 0.04f), hall + new Vector3(0, 0, 0.385f), Paint.Doorway);
        foreach (var x in new[] { -0.65f, -0.38f, 0.38f, 0.65f })
        {
            kit.Box(new Vector3(0.1f, 0.22f, 0.02f), hall + new Vector3(x, 0.42f, 0.385f), Paint.Doorway);
        }
    }

    private static readonly float[] HouseWidths = [0.64f, 0.72f, 0.8f];

    private static readonly float[] HouseHeights = [0.5f, 0.65f, 0.8f];

    /// <summary>A town house: plastered walls, a timber band, a gable roof, sometimes a chimney or a second storey; sized and turned by its slot.</summary>
    private static void TownHouse(Kit kit, Vector3 at, int slot, TownStyle style)
    {
        var alongX = kit.Noise(slot, 4, 31) < 0.5f;
        // A few sizes only: the map batches its pieces by shape and size.
        var (width, depth) = (HouseWidths[(int)(kit.Noise(slot, 5, 31) * HouseWidths.Length)], 0.58f);
        if (!alongX)
        {
            (width, depth) = (depth, width);
        }

        var tall = (int)(kit.Noise(slot, 7, 31) * HouseHeights.Length) / (float)(HouseHeights.Length - 1);
        var height = HouseHeights[(int)(tall * (HouseHeights.Length - 1))];
        var wall = Paint.Plaster.Lerp(style.Wall, 0.25f + (0.3f * kit.Noise(slot, 8, 31)));
        var roof = kit.Noise(slot, 9, 31) < 0.6f ? style.Roof.Darkened(0.12f * kit.Noise(slot, 10, 31)) : Paint.BrownRoof.Lerp(style.Roof, 0.3f);
        House(kit, at, width, depth, height, wall, roof, 0.3f + (0.08f * tall), alongX);
        kit.Box(new Vector3(width + 0.01f, 0.05f, depth + 0.01f), at + new Vector3(0, height * 0.55f, 0), Paint.DarkTimber);
        kit.Box(new Vector3(0.14f, 0.26f, 0.02f), at + new Vector3(0, 0, (depth / 2) + 0.005f), Paint.Doorway);
        if (kit.Noise(slot, 11, 31) < 0.55f)
        {
            kit.Box(new Vector3(0.1f, 0.32f, 0.1f), at + new Vector3(width * 0.28f, height + 0.08f, depth * 0.2f), Paint.Stone.Darkened(0.1f));
        }
    }

    /// <summary>The faction's landmark in the town's back right corner.</summary>
    private static void Landmark(Kit kit, string? town, Vector3 at, TownStyle style)
    {
        switch (town)
        {
            case "haven": // a cathedral: the nave and its tall belfry
                House(kit, at + new Vector3(0.1f, 0, 0.2f), 0.6f, 1.2f, 0.95f, Paint.Marble, style.Roof, 0.45f, alongX: false);
                kit.Box(new Vector3(0.5f, 2.2f, 0.5f), at + new Vector3(0.1f, 0, -0.55f), Paint.Marble);
                kit.Pyr(0.3f, 1.1f, at + new Vector3(0.1f, 2.2f, -0.55f), style.Roof);
                kit.Box(new Vector3(0.18f, 0.3f, 0.02f), at + new Vector3(0.1f, 0.25f, 0.81f), Paint.Doorway);
                kit.Ball(0.12f, 0, at + new Vector3(0.1f, 0.62f, 0.81f), new Color(0.5f, 0.6f, 0.9f));
                break;
            case "academy": // a domed hall on its drum and a slender minaret
                kit.Cyl(0.55f, 0.9f, at, Paint.Marble);
                kit.Ball(0.58f, 0.5f, at + new Vector3(0, 0.9f, 0), style.Roof);
                kit.Cyl(0.03f, 0.35f, at + new Vector3(0, 1.38f, 0), Paint.Gold);
                kit.Cyl(0.12f, 2.6f, at + new Vector3(-0.55f, 0, -0.45f), Paint.Marble);
                kit.Ball(0.16f, 0, at + new Vector3(-0.55f, 2.7f, -0.45f), style.Roof);
                break;
            case "necropolis": // a mausoleum under a black obelisk
                kit.Box(new Vector3(1.0f, 0.75f, 0.9f), at, style.Wall.Darkened(0.1f));
                kit.Pyr(0.55f, 0.45f, at + new Vector3(0, 0.75f, 0), style.Roof);
                kit.Box(new Vector3(0.24f, 2.4f, 0.24f), at + new Vector3(0.1f, 0, -0.6f), new Color(0.12f, 0.12f, 0.14f));
                kit.Pyr(0.12f, 0.3f, at + new Vector3(0.1f, 2.4f, -0.6f), new Color(0.35f, 0.8f, 0.45f));
                kit.Box(new Vector3(0.3f, 0.45f, 0.02f), at + new Vector3(0, 0, 0.46f), Paint.Doorway);
                break;
            case "inferno": // a forge of jagged spires round a fire pit
                foreach (var (dx, dz, h) in new[] { (-0.35f, -0.3f, 2.4f), (0.35f, -0.35f, 1.9f), (0f, 0.3f, 1.5f), (0.45f, 0.25f, 1.2f) })
                {
                    kit.Cone(0.22f, h, at + new Vector3(dx, 0, dz), style.Wall.Darkened(0.1f));
                }

                kit.Cyl(0.32f, 0.12f, at + new Vector3(-0.2f, 0, 0.3f), Paint.DarkStone);
                kit.Ball(0.26f, 0.12f, at + new Vector3(-0.2f, 0.14f, 0.3f), new Color(1.0f, 0.42f, 0.08f));
                break;
            case "dungeon": // a dark dome among crystal spikes
                kit.Ball(0.62f, 0.55f, at, style.Wall.Darkened(0.15f));
                foreach (var (dx, dz, h, tilt) in new[] { (-0.5f, -0.35f, 1.4f, 15f), (0.45f, -0.4f, 1.1f, -18f), (0.5f, 0.4f, 0.8f, -10f) })
                {
                    kit.Add(ModelShape.Cone, new Vector3(0.13f, h, 0), at + new Vector3(dx, h / 2, dz), new Color(0.62f, 0.36f, 0.85f), new Vector3(0, 0, tilt));
                }

                break;
            case "stronghold": // the great hut and a totem
                kit.Cyl(0.6f, 0.65f, at, Paint.Timber);
                kit.Cone(0.75f, 0.9f, at + new Vector3(0, 0.65f, 0), Paint.Thatch);
                kit.Cyl(0.08f, 2.1f, at + new Vector3(-0.55f, 0, -0.5f), Paint.DarkTimber);
                kit.Box(new Vector3(0.45f, 0.1f, 0.08f), at + new Vector3(-0.55f, 1.7f, -0.5f), Paint.DarkTimber);
                kit.Ball(0.13f, 0, at + new Vector3(-0.55f, 2.2f, -0.5f), Paint.Bone);
                break;
            case "sylvan": // the town's great tree
                Tree(kit, at, 2.1f, pine: false);
                break;
            case "swamp-bestiary": // a hall on stilts over a pool
                kit.Ball(0.62f, 0.04f, at + new Vector3(0, 0.02f, 0), new Color(0.24f, 0.32f, 0.22f));
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                {
                    kit.Cyl(0.05f, 0.5f, at + new Vector3(sx * 0.35f, 0, sz * 0.3f), Paint.DarkTimber);
                }

                House(kit, at + new Vector3(0, 0.5f, 0), 0.9f, 0.8f, 0.5f, Paint.Timber, Paint.Thatch, 0.55f, alongX: true);
                Tree(kit, at + new Vector3(-0.5f, 0, -0.55f), 1.5f, pine: false);
                break;
            default:
                TownTower(kit, at, 0.4f, 2.2f, style, slits: true);
                break;
        }
    }
}
