using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The stand-in looks of the map objects without art (<see cref="PlaceholderModel"/>), built of simple shapes on their footprint: a town
/// filling its 7 × 7 footprint, walled on the cut-cornered outline with towers and a gatehouse, a citadel, its faction's landmark, streets
/// of houses and a market square, in its faction's colours; a mine's hill and timbered adit with its resource heaped in front (the
/// sawmill, the alchemist's lab and the sulfur dune their own); a dwelling's lodge; the other buildings each a shape that tells them apart
/// (a fountain, a windmill, a tower, a temple, tents, a ring of stones); and the scenery kinds (peaks for a mountain, water for a lake, trees,
/// walls, ruins, rocks). Every piece stands on the tile of the footprint nearest it, so the map puts it on that tile's ground. Variation is
/// drawn from the definition's id, so a look is the same every time.
/// </summary>
internal static class PlaceholderLooks
{
    /// <summary>Adds <paramref name="definition"/>'s look to <paramref name="parts"/>; false when it has none (it keeps the blocks).</summary>
    public static bool Add(MapObjectDefinition definition, Footprint footprint, List<ModelPart> parts)
    {
        var kit = new Kit(footprint, parts, definition.Id);
        if (kit.Cells.Count == 0)
        {
            return false;
        }

        var tint = definition.Colour is { } colour ? Palette.ForColour(colour) : Palette.ForObject(definition.Kind);
        switch (definition.Kind)
        {
            case MapObjectKind.Town:
                Town(kit, definition.Town?.Value);
                return true;
            case MapObjectKind.Mine:
                Mine(kit, definition.Resource, definition.Id.Contains("abandoned", StringComparison.Ordinal));
                return true;
            case MapObjectKind.Deposit:
                Deposit(kit, definition.Resource);
                return true;
            case MapObjectKind.Dwelling:
                Lodge(kit, tint);
                return true;
            case MapObjectKind.Scenery:
                Scenery(kit, SceneryTable.KindOf(definition), definition.Id);
                return true;
            case MapObjectKind.ResourceProvider:
                Provider(kit, definition.Provider, definition.Resource);
                return true;
            case MapObjectKind.Buff:
                Buff(kit, definition.Buff, tint);
                return true;
            case MapObjectKind.Training:
                Training(kit, definition.Training, tint);
                return true;
            case MapObjectKind.CreatureBank:
                Bank(kit, definition.Bank, tint);
                return true;
            case MapObjectKind.TwoWayGate or MapObjectKind.OneWayGateEntrance or MapObjectKind.OneWayGateExit or MapObjectKind.TownGate:
                Portal(kit, tint);
                return true;
            case MapObjectKind.Loot when kit.Blocked.Count > 0:
                Tomb(kit);
                return true;
            default:
                return Building(kit, definition, tint);
        }
    }

    /// <summary>The buildings a visit trades, teaches or rewards at.</summary>
    private static bool Building(Kit kit, MapObjectDefinition definition, Color tint)
    {
        switch (definition.Kind)
        {
            case MapObjectKind.Marketplace:
                Hall(kit, Paint.Plaster, Paint.RedRoof);
                Stall(kit, kit.FrontLeft, Paint.Awning);
                Stall(kit, kit.FrontRight, Paint.Awning2);
                return true;
            case MapObjectKind.MapTavern:
                Hall(kit, Paint.Timber, Paint.BrownRoof);
                Barrels(kit, kit.FrontLeft);
                SignBoard(kit, kit.FrontRight);
                return true;
            case MapObjectKind.ArtifactMerchant:
                Hall(kit, Paint.Stone, new Color(0.45f, 0.28f, 0.58f), towerRight: true);
                return true;
            case MapObjectKind.WarMachineFactory:
                Hall(kit, Paint.DarkStone, Paint.Slate);
                kit.Cyl(0.09f, 0.75f, kit.Back + new Vector3(-0.35f * kit.BackWidth, 0.5f, -0.1f), Paint.DarkStone);
                Cannon(kit, kit.FrontRight);
                return true;
            case MapObjectKind.HillFort:
                HillFort(kit);
                return true;
            case MapObjectKind.Sanctuary:
                Temple(kit, kit.Back + new Vector3(0, 0, 0.1f), 0.8f * kit.BackWidth, 0.85f, Paint.Marble, Paint.Marble.Darkened(0.15f));
                return true;
            case MapObjectKind.SkillSchool:
                Hall(kit, Paint.Stone, definition.Id.Contains("war", StringComparison.Ordinal) ? Paint.RedRoof : Paint.BlueRoof, towerRight: true);
                return true;
            case MapObjectKind.Sphinx:
                Sphinx(kit);
                return true;
            case MapObjectKind.DenOfThieves:
                Hall(kit, Paint.DarkTimber, Paint.Slate.Darkened(0.3f));
                return true;
            case MapObjectKind.Cartographer:
                Hall(kit, Paint.Plaster, Paint.BrownRoof, towerRight: true);
                kit.Ball(0.16f, 0, kit.Back + new Vector3((0.4f * kit.BackWidth) - 0.05f, 1.38f, 0.1f), new Color(0.25f, 0.5f, 0.8f));
                return true;
            case MapObjectKind.RefugeeCamp:
                Tents(kit, Paint.Canvas);
                return true;
            case MapObjectKind.AstrologersTower:
                Tower(kit, kit.Mid, 0.3f, 1.4f, Paint.DarkStone, new Color(0.25f, 0.28f, 0.5f), 0.55f);
                kit.Add(ModelShape.Cylinder, new Vector3(0.05f, 0.5f, 0), kit.Mid + new Vector3(0.2f, 1.6f, 0.1f), Paint.Brass, new Vector3(50, 0, -30));
                return true;
            case MapObjectKind.Observatory:
                kit.Cyl(0.42f, 0.8f, kit.Mid, Paint.Stone);
                kit.Ball(0.44f, 0.36f, kit.Mid + new Vector3(0, 0.8f, 0), Paint.Marble);
                kit.Add(ModelShape.Cylinder, new Vector3(0.06f, 0.5f, 0), kit.Mid + new Vector3(0.15f, 1.15f, 0.15f), Paint.Brass, new Vector3(45, 0, -20));
                return true;
            case MapObjectKind.WitchHut:
                WitchHut(kit);
                return true;
            case MapObjectKind.KeymasterTent:
                kit.Pyr(0.55f, 0.85f, kit.Mid, tint, 10);
                kit.Cyl(0.03f, 1.15f, kit.Mid, Paint.Timber);
                kit.Box(new Vector3(0.28f, 0.17f, 0.02f), kit.Mid + new Vector3(0.15f, 0.95f, 0), tint.Lightened(0.2f));
                return true;
            case MapObjectKind.BorderPost:
                BorderPost(kit, tint, definition.Stays);
                return true;
            case MapObjectKind.MagiWindow:
                kit.Box(new Vector3(0.9f, 0.12f, 0.5f), kit.Mid, Paint.Stone);
                kit.Add(ModelShape.Cylinder, new Vector3(0.45f, 0.12f, 0), kit.Mid + new Vector3(0, 0.6f, 0), Paint.Stone, new Vector3(90, 0, 0));
                kit.Add(ModelShape.Cylinder, new Vector3(0.33f, 0.14f, 0), kit.Mid + new Vector3(0, 0.6f, 0), tint, new Vector3(90, 0, 0));
                return true;
            case MapObjectKind.MagiEye:
                kit.Cyl(0.11f, 0.6f, kit.Mid, Paint.Stone);
                kit.Ball(0.17f, 0, kit.Mid + new Vector3(0, 0.75f, 0), tint);
                return true;
            case MapObjectKind.Shrine:
                Shrine(kit, definition.Amount);
                return true;
            case MapObjectKind.SacrificialAltar:
                kit.Box(new Vector3(1.2f, 0.14f, 1.0f), kit.Mid, Paint.DarkStone);
                kit.Box(new Vector3(0.85f, 0.14f, 0.7f), kit.Mid + new Vector3(0, 0.14f, 0), Paint.Stone);
                kit.Box(new Vector3(0.6f, 0.2f, 0.35f), kit.Mid + new Vector3(0, 0.28f, 0), Paint.DarkStone);
                kit.Ball(0.12f, 0, kit.Mid + new Vector3(0, 0.6f, 0), new Color(0.8f, 0.1f, 0.08f));
                return true;
            default:
                return Small(kit, definition, tint);
        }
    }

    /// <summary>The small sites: markers, posts, altars, a guard's prison or garrison.</summary>
    private static bool Small(Kit kit, MapObjectDefinition definition, Color tint)
    {
        switch (definition.Kind)
        {
            case MapObjectKind.Obelisk:
                kit.Box(new Vector3(0.5f, 0.14f, 0.5f), kit.Mid, Paint.Sandstone.Darkened(0.2f));
                kit.Box(new Vector3(0.24f, 1.1f, 0.24f), kit.Mid + new Vector3(0, 0.14f, 0), Paint.Sandstone);
                kit.Pyr(0.12f, 0.22f, kit.Mid + new Vector3(0, 1.24f, 0), Paint.Gold);
                return true;
            case MapObjectKind.Sign:
                kit.Cyl(0.04f, 0.65f, kit.Mid, Paint.Timber);
                kit.Box(new Vector3(0.45f, 0.26f, 0.04f), kit.Mid + new Vector3(0, 0.38f, 0.04f), Paint.Timber.Lightened(0.15f));
                return true;
            case MapObjectKind.CombatPlace:
                kit.Ball(0.35f, 0.06f, kit.Mid, Paint.DarkStone);
                kit.Add(ModelShape.Box, new Vector3(0.06f, 0.75f, 0.04f), kit.Mid + new Vector3(0, 0.4f, 0), Paint.Steel, new Vector3(0, 0, 30));
                kit.Add(ModelShape.Box, new Vector3(0.06f, 0.75f, 0.04f), kit.Mid + new Vector3(0, 0.4f, 0), Paint.Steel, new Vector3(0, 0, -30));
                kit.Ball(0.16f, 0.06f, kit.Mid + new Vector3(0, 0.42f, 0.05f), tint);
                return true;
            case MapObjectKind.Prison:
                Prison(kit);
                return true;
            case MapObjectKind.Garrison:
                Garrison(kit);
                return true;
            case MapObjectKind.SeerHut:
                kit.Cyl(0.45f, 0.5f, kit.Mid, Paint.Timber); // its roof and lamp are the quest look's (PlaceholderModel)
                return true;
            default:
                return false;
        }
    }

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
    private static void Town(Kit kit, string? town)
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

    // ---- Mines and deposits ----

    /// <summary>A resource's colour on a mine's heap, a deposit's veins or a warehouse's crates.</summary>
    private static Color ResourceColour(ResourceType? resource) => resource switch
    {
        ResourceType.Gold => new Color(0.95f, 0.78f, 0.22f),
        ResourceType.Ore => new Color(0.34f, 0.32f, 0.32f),
        ResourceType.Crystal => new Color(0.92f, 0.36f, 0.56f),
        ResourceType.Mercury => new Color(0.80f, 0.82f, 0.88f),
        ResourceType.Sulfur => new Color(0.92f, 0.85f, 0.22f),
        ResourceType.Lumber => new Color(0.55f, 0.36f, 0.20f),
        _ => new Color(0.6f, 0.6f, 0.6f),
    };

    /// <summary>A mine: a cave mine's hill and timbered adit with its resource in front; the sawmill, alchemist's lab and sulfur dune their own.</summary>
    private static void Mine(Kit kit, ResourceType? resource, bool abandoned)
    {
        var ore = ResourceColour(resource);
        switch (resource)
        {
            case ResourceType.Lumber:
                House(kit, kit.Back + new Vector3(0, 0, 0.05f), 0.8f * kit.BackWidth, 0.85f, 0.5f, Paint.Timber, Paint.BrownRoof, 0.4f, alongX: true);
                Logs(kit, kit.FrontLeft);
                kit.Cyl(0.16f, 0.22f, kit.FrontRight, Paint.Timber.Darkened(0.2f)); // a stump
                break;
            case ResourceType.Mercury:
                House(kit, kit.Back + new Vector3(0, 0, 0.05f), 0.8f * kit.BackWidth, 0.85f, 0.55f, Paint.Stone, Paint.Slate, 0.4f, alongX: true);
                kit.Cyl(0.08f, 0.5f, kit.Back + new Vector3(0.3f * kit.BackWidth, 0.6f, -0.1f), Paint.DarkStone); // the furnace's chimney
                kit.Box(new Vector3(0.4f, 0.22f, 0.3f), kit.FrontLeft, Paint.Timber);
                kit.Ball(0.13f, 0, kit.FrontLeft + new Vector3(0, 0.35f, 0), ore);
                kit.Add(ModelShape.Cone, new Vector3(0.07f, 0.3f, 0), kit.FrontLeft + new Vector3(0.1f, 0.5f, 0), ore, new Vector3(0, 0, -40));
                break;
            case ResourceType.Sulfur:
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Ball(0.62f, 0.25f + (0.15f * kit.Noise(dx, dy, 2)), new Vector3(dx, 0, dy), new Color(0.80f, 0.72f, 0.32f));
                }

                kit.Cone(0.26f, 0.4f, kit.Back + new Vector3(0, 0.2f, 0), new Color(0.32f, 0.28f, 0.2f)); // a fuming vent
                kit.Ball(0.1f, 0, kit.Back + new Vector3(0, 0.62f, 0), ore);
                kit.Pyr(0.2f, 0.28f, kit.FrontRight, ore, 20);
                break;
            default:
                Hill(kit, abandoned ? Paint.Rock.Darkened(0.25f) : Paint.Rock);
                Adit(kit, abandoned);
                kit.Box(new Vector3(0.34f, 0.16f, 0.24f), kit.FrontLeft, Paint.Timber); // a cart
                kit.Ball(0.13f, 0.08f, kit.FrontLeft + new Vector3(0, 0.16f, 0), ore);
                kit.Pyr(0.22f, 0.3f, kit.FrontRight, ore, 20);
                if (resource == ResourceType.Crystal)
                {
                    Crystals(kit, kit.Back + new Vector3(0, 0.62f, -0.4f), ore);
                }

                break;
        }
    }

    /// <summary>A deposit: a hill with the resource's veins showing, no adit yet.</summary>
    private static void Deposit(Kit kit, ResourceType? resource)
    {
        Hill(kit, Paint.Rock.Lightened(0.05f));
        Crystals(kit, kit.Back + new Vector3(0, 0.62f, -0.3f), ResourceColour(resource));
    }

    /// <summary>A rocky hill over the footprint's back row.</summary>
    private static void Hill(Kit kit, Color rock)
    {
        var back = kit.Back;
        kit.Ball(0.85f, 0.8f, back + new Vector3(0, 0, -0.35f), rock);
        kit.Ball(0.62f, 0.5f, back + new Vector3(-0.42f * kit.BackWidth, 0, -0.1f), rock.Lightened(0.06f));
        kit.Ball(0.58f, 0.45f, back + new Vector3(0.42f * kit.BackWidth, 0, -0.12f), rock.Darkened(0.06f));
    }

    /// <summary>A mine's adit: a dark opening framed in timber, boarded up when abandoned.</summary>
    private static void Adit(Kit kit, bool abandoned)
    {
        var at = new Vector3(kit.Entrance?.X ?? kit.Back.X, 0, kit.Z0 + 0.42f);
        kit.Box(new Vector3(0.5f, 0.56f, 0.08f), at - new Vector3(0, 0, 0.05f), Paint.Doorway);
        kit.Box(new Vector3(0.09f, 0.62f, 0.09f), at + new Vector3(-0.3f, 0, 0), Paint.Timber);
        kit.Box(new Vector3(0.09f, 0.62f, 0.09f), at + new Vector3(0.3f, 0, 0), Paint.Timber);
        kit.Add(ModelShape.Box, new Vector3(0.78f, 0.11f, 0.13f), at + new Vector3(0, 0.67f, 0), Paint.Timber, new Vector3(0, 0, abandoned ? 10 : 0));
        if (abandoned)
        {
            kit.Add(ModelShape.Box, new Vector3(0.62f, 0.07f, 0.03f), at + new Vector3(0, 0.3f, 0.02f), Paint.Timber.Lightened(0.1f), new Vector3(0, 0, 35));
            kit.Add(ModelShape.Box, new Vector3(0.62f, 0.07f, 0.03f), at + new Vector3(0, 0.3f, 0.02f), Paint.Timber.Lightened(0.1f), new Vector3(0, 0, -35));
        }
    }

    /// <summary>Three crystals growing out of a hill at <paramref name="at"/>.</summary>
    private static void Crystals(Kit kit, Vector3 at, Color colour)
    {
        kit.Add(ModelShape.Pyramid, new Vector3(0.1f, 0.55f, 0), at + new Vector3(0, 0.28f, 0), colour, new Vector3(0, 20, 8));
        kit.Add(ModelShape.Pyramid, new Vector3(0.08f, 0.42f, 0), at + new Vector3(-0.28f, 0.16f, 0.05f), colour.Lightened(0.15f), new Vector3(0, 0, 25));
        kit.Add(ModelShape.Pyramid, new Vector3(0.08f, 0.4f, 0), at + new Vector3(0.28f, 0.14f, 0.05f), colour.Darkened(0.1f), new Vector3(0, 0, -22));
    }

    // ---- Dwellings and buildings ----

    /// <summary>A dwelling: a lodge on the back row with a small tower, a fence in front.</summary>
    private static void Lodge(Kit kit, Color tint)
    {
        Hall(kit, new Color(0.56f, 0.46f, 0.34f), tint.Darkened(0.25f), towerRight: true);
        foreach (var at in new[] { kit.FrontLeft, kit.FrontRight })
        {
            kit.Cyl(0.03f, 0.3f, at + new Vector3(-0.25f, 0, 0.2f), Paint.Timber);
            kit.Cyl(0.03f, 0.3f, at + new Vector3(0.25f, 0, 0.2f), Paint.Timber);
            kit.Box(new Vector3(0.6f, 0.04f, 0.03f), at + new Vector3(0, 0.22f, 0.2f), Paint.Timber);
        }
    }

    /// <summary>A hall on the footprint's back row: walls, a gable roof and a door facing the entrance; a round tower at its right end if asked.</summary>
    private static void Hall(Kit kit, Color wall, Color roof, bool towerRight = false)
    {
        var width = (0.8f * kit.BackWidth) - (towerRight ? 0.3f : 0);
        var at = kit.Back + new Vector3(towerRight ? -0.15f : 0, 0, 0.05f);
        House(kit, at, width, 0.85f, 0.55f, wall, roof, 0.42f, alongX: true);
        var door = kit.Entrance is { } entrance ? Math.Clamp(entrance.X, at.X - (width / 2) + 0.2f, at.X + (width / 2) - 0.2f) : at.X;
        kit.Box(new Vector3(0.24f, 0.36f, 0.04f), new Vector3(door, 0, at.Z + 0.44f), Paint.Doorway);
        if (towerRight)
        {
            Tower(kit, kit.Back + new Vector3((0.4f * kit.BackWidth) - 0.05f, 0, 0.1f), 0.24f, 1.0f, wall, roof, 0.45f);
        }
    }

    /// <summary>A house: walls of <paramref name="width"/> along X and <paramref name="depth"/> along Z, under a gable roof.</summary>
    private static void House(Kit kit, Vector3 at, float width, float depth, float height, Color wall, Color roof, float roofHeight, bool alongX)
    {
        kit.Box(new Vector3(width, height, depth), at, wall);
        kit.Roof(width + 0.1f, depth + 0.1f, roofHeight, at + new Vector3(0, height, 0), roof, alongX);
    }

    /// <summary>A round tower with a cone roof.</summary>
    private static void Tower(Kit kit, Vector3 at, float radius, float height, Color wall, Color roof, float roofHeight)
    {
        kit.Cyl(radius, height, at, wall);
        kit.Cone(radius + 0.06f, roofHeight, at + new Vector3(0, height, 0), roof);
    }

    /// <summary>A temple: a plinth, four columns and a gable roof.</summary>
    private static void Temple(Kit kit, Vector3 at, float width, float depth, Color stone, Color roof)
    {
        kit.Box(new Vector3(width, 0.12f, depth), at, stone.Darkened(0.1f));
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            kit.Cyl(0.07f, 0.6f, at + new Vector3(sx * ((width / 2) - 0.12f), 0.12f, sz * ((depth / 2) - 0.12f)), stone);
        }

        kit.Box(new Vector3(width, 0.08f, depth), at + new Vector3(0, 0.72f, 0), stone);
        kit.Roof(width + 0.05f, depth + 0.05f, 0.3f, at + new Vector3(0, 0.8f, 0), roof, alongX: true);
    }

    /// <summary>A market stall: a table under a striped awning.</summary>
    private static void Stall(Kit kit, Vector3 at, Color awning)
    {
        kit.Box(new Vector3(0.5f, 0.28f, 0.32f), at, Paint.Timber);
        kit.Cyl(0.025f, 0.55f, at + new Vector3(-0.27f, 0, -0.1f), Paint.Timber);
        kit.Cyl(0.025f, 0.55f, at + new Vector3(0.27f, 0, -0.1f), Paint.Timber);
        kit.Add(ModelShape.Box, new Vector3(0.62f, 0.04f, 0.46f), at + new Vector3(0, 0.56f, 0), awning, new Vector3(14, 0, 0));
    }

    private static void Barrels(Kit kit, Vector3 at)
    {
        kit.Cyl(0.11f, 0.26f, at + new Vector3(-0.12f, 0, 0), Paint.Timber.Lightened(0.1f));
        kit.Cyl(0.11f, 0.26f, at + new Vector3(0.14f, 0, 0.06f), Paint.Timber);
    }

    private static void SignBoard(Kit kit, Vector3 at)
    {
        kit.Cyl(0.03f, 0.6f, at, Paint.Timber);
        kit.Box(new Vector3(0.3f, 0.2f, 0.03f), at + new Vector3(0.12f, 0.36f, 0), Paint.Awning);
    }

    /// <summary>A cannon on its carriage, its barrel raised towards the viewer.</summary>
    private static void Cannon(Kit kit, Vector3 at)
    {
        kit.Box(new Vector3(0.3f, 0.12f, 0.36f), at, Paint.Timber);
        kit.Add(ModelShape.Cylinder, new Vector3(0.07f, 0.55f, 0), at + new Vector3(0, 0.25f, 0.05f), Paint.Iron, new Vector3(70, 0, 0));
    }

    private static void Logs(Kit kit, Vector3 at)
    {
        foreach (var (y, z) in new[] { (0.09f, -0.1f), (0.09f, 0.1f), (0.25f, 0f) })
        {
            kit.Add(ModelShape.Cylinder, new Vector3(0.09f, 0.7f, 0), at + new Vector3(0, y, z), Paint.Timber.Lightened(0.08f), new Vector3(0, 0, 90));
        }
    }

    /// <summary>A hill fort: an earth mound ringed by a palisade, a keep on top.</summary>
    private static void HillFort(Kit kit)
    {
        var at = kit.Back + new Vector3(0, 0, 0.2f);
        kit.Ball(0.75f * kit.BackWidth / 1.5f, 0.35f, at, Paint.Earth);
        for (var i = 0; i < 10; i++)
        {
            var angle = i * Mathf.Tau / 10;
            kit.Cyl(0.05f, 0.45f, at + new Vector3(Mathf.Cos(angle) * 0.9f, 0.1f, Mathf.Sin(angle) * 0.55f), Paint.Timber);
        }

        House(kit, at + new Vector3(0, 0.3f, -0.05f), 0.7f, 0.55f, 0.45f, Paint.Stone, Paint.Slate, 0.4f, alongX: true);
    }

    /// <summary>A sphinx lying on its plinth, facing the viewer's right.</summary>
    private static void Sphinx(Kit kit)
    {
        var at = kit.Back + new Vector3(0, 0, 0.1f);
        kit.Box(new Vector3(0.8f * kit.BackWidth, 0.15f, 0.85f), at, Paint.Sandstone.Darkened(0.15f));
        kit.Ball(0.6f, 0.3f, at + new Vector3(-0.15f, 0.3f, 0), Paint.Sandstone);
        kit.Box(new Vector3(0.32f, 0.42f, 0.32f), at + new Vector3(0.5f, 0.35f, 0.05f), Paint.Sandstone.Lightened(0.08f));
        kit.Pyr(0.22f, 0.22f, at + new Vector3(0.5f, 0.77f, 0.05f), new Color(0.25f, 0.4f, 0.7f));
    }

    private static void Tents(Kit kit, Color canvas)
    {
        var cells = kit.Blocked;
        for (var i = 0; i < cells.Count; i++)
        {
            var (dx, dy) = cells[i];
            kit.Cone(0.36f, 0.6f, new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.12f), canvas.Darkened(0.12f * (i % 3)));
        }

        if (kit.Entrance is { } entrance)
        {
            kit.Ball(0.1f, 0.06f, entrance + new Vector3(0.3f, 0, -0.3f), new Color(0.95f, 0.45f, 0.1f)); // the campfire
        }
    }

    private static void WitchHut(Kit kit)
    {
        var at = kit.Back + new Vector3(0, 0, 0.1f);
        kit.Add(ModelShape.Box, new Vector3(0.75f, 0.5f, 0.65f), at + new Vector3(0, 0.25f, 0), Paint.DarkTimber, new Vector3(0, 8, 0));
        kit.Add(ModelShape.Cone, new Vector3(0.6f, 0.75f, 0), at + new Vector3(0.05f, 0.85f, 0), Paint.Thatch, new Vector3(0, 0, 9));
        kit.Ball(0.17f, 0.13f, kit.FrontLeft, Paint.Iron); // a cauldron
    }

    private static void BorderPost(Kit kit, Color tint, bool gate)
    {
        var at = kit.Mid;
        if (gate)
        {
            kit.Box(new Vector3(0.14f, 0.85f, 0.14f), at + new Vector3(-0.36f, 0, 0), tint);
            kit.Box(new Vector3(0.14f, 0.85f, 0.14f), at + new Vector3(0.36f, 0, 0), tint);
            kit.Box(new Vector3(0.9f, 0.14f, 0.2f), at + new Vector3(0, 0.85f, 0), tint.Darkened(0.2f));
            return;
        }

        kit.Box(new Vector3(0.12f, 0.6f, 0.12f), at + new Vector3(-0.38f, 0, 0), Paint.Timber);
        kit.Box(new Vector3(0.12f, 0.6f, 0.12f), at + new Vector3(0.38f, 0, 0), Paint.Timber);
        for (var i = 0; i < 4; i++)
        {
            kit.Box(new Vector3(0.2f, 0.07f, 0.06f), at + new Vector3(-0.3f + (i * 0.2f), 0.45f, 0), i % 2 == 0 ? tint : Paint.Marble);
        }
    }

    private static void Shrine(Kit kit, int level)
    {
        var glow = level switch
        {
            1 => new Color(0.55f, 0.75f, 0.95f),
            2 => new Color(0.35f, 0.5f, 0.95f),
            _ => new Color(0.55f, 0.3f, 0.9f),
        };
        Temple(kit, kit.Back + new Vector3(0, 0, 0.15f), 0.75f * kit.BackWidth, 0.8f, Paint.Marble.Darkened(0.1f), Paint.Slate);
        kit.Ball(0.13f, 0, kit.Back + new Vector3(0, 0.38f, 0.15f), glow);
    }

    private static void Prison(Kit kit)
    {
        var at = kit.Blocked.Count > 0 ? new Vector3(kit.Blocked[0].Dx, 0, kit.Blocked[0].Dy) : kit.Mid;
        kit.Box(new Vector3(0.8f, 0.08f, 0.8f), at, Paint.DarkStone);
        for (var i = 0; i < 8; i++)
        {
            var angle = i * Mathf.Tau / 8;
            kit.Cyl(0.025f, 0.7f, at + new Vector3(Mathf.Cos(angle) * 0.32f, 0.08f, Mathf.Sin(angle) * 0.32f), Paint.Iron);
        }

        kit.Cone(0.42f, 0.25f, at + new Vector3(0, 0.78f, 0), Paint.Iron);
    }

    /// <summary>A garrison: a tower on each blocked tile and a wall with a gate between them over the entrance.</summary>
    private static void Garrison(Kit kit)
    {
        foreach (var (dx, dy) in kit.Blocked)
        {
            Tower(kit, new Vector3(dx, 0, dy), 0.3f, 1.0f, Paint.Stone, Paint.Slate, 0.45f);
        }

        if (kit.Entrance is { } entrance)
        {
            var alongX = kit.X1 > kit.X0;
            kit.Box(alongX ? new Vector3(1.4f, 0.75f, 0.24f) : new Vector3(0.24f, 0.75f, 1.4f), entrance, Paint.Stone.Darkened(0.05f));
            kit.Box(alongX ? new Vector3(0.45f, 0.5f, 0.28f) : new Vector3(0.28f, 0.5f, 0.45f), entrance, Paint.Doorway);
        }
    }

    /// <summary>A portal or gate: two standing stones and a lintel round a disc of its colour; a cave mouth on a wide footprint.</summary>
    private static void Portal(Kit kit, Color tint)
    {
        if (kit.BackWidth >= 3)
        {
            Hill(kit, Paint.Rock.Darkened(0.1f));
            var at = new Vector3(kit.Entrance?.X ?? kit.Back.X, 0, kit.Z0 + 0.4f);
            kit.Box(new Vector3(0.6f, 0.62f, 0.08f), at, Paint.Doorway);
            kit.Ball(0.12f, 0, at + new Vector3(0, 0.82f, 0.05f), tint);
            return;
        }

        var stone = kit.Mid;
        kit.Box(new Vector3(0.16f, 1.0f, 0.24f), stone + new Vector3(-0.34f, 0, 0), Paint.Stone);
        kit.Box(new Vector3(0.16f, 1.0f, 0.24f), stone + new Vector3(0.34f, 0, 0), Paint.Stone);
        kit.Box(new Vector3(0.9f, 0.14f, 0.28f), stone + new Vector3(0, 1.0f, 0), Paint.Stone.Darkened(0.1f));
        kit.Add(ModelShape.Cylinder, new Vector3(0.3f, 0.05f, 0), stone + new Vector3(0, 0.52f, 0), tint, new Vector3(90, 0, 0));
    }

    private static void Tomb(Kit kit)
    {
        var at = kit.Back + new Vector3(0, 0, 0.1f);
        kit.Box(new Vector3(0.9f, 0.22f, 0.5f), at, Paint.Stone);
        kit.Box(new Vector3(0.5f, 0.6f, 0.12f), at + new Vector3(0, 0, -0.3f), Paint.Stone.Darkened(0.1f));
        kit.Add(ModelShape.Box, new Vector3(0.05f, 0.6f, 0.03f), at + new Vector3(0.1f, 0.32f, 0.05f), Paint.Steel, new Vector3(0, 0, 80));
    }

    // ---- Providers, buffs, training sites and banks ----

    private static void Provider(Kit kit, ProviderRule? rule, ResourceType? resource)
    {
        switch (rule)
        {
            case ProviderRule.Windmill:
                var mill = kit.Back + new Vector3(0, 0, 0.1f);
                kit.Add(ModelShape.Cone, new Vector3(0.38f, 1.6f, 0), mill + new Vector3(0, 0.8f, 0), Paint.Plaster); // a tapering tower, its tip under the cap
                kit.Cone(0.26f, 0.35f, mill + new Vector3(0, 1.0f, 0), Paint.BrownRoof);
                kit.Add(ModelShape.Box, new Vector3(0.1f, 1.3f, 0.02f), mill + new Vector3(0, 1.0f, 0.3f), Paint.Canvas, new Vector3(0, 0, 45));
                kit.Add(ModelShape.Box, new Vector3(0.1f, 1.3f, 0.02f), mill + new Vector3(0, 1.0f, 0.3f), Paint.Canvas, new Vector3(0, 0, -45));
                break;
            case ProviderRule.WaterWheel:
                Hall(kit, Paint.Timber, Paint.BrownRoof);
                kit.Add(ModelShape.Cylinder, new Vector3(0.42f, 0.12f, 0), kit.Back + new Vector3(0.45f * kit.BackWidth, 0.42f, 0.1f), Paint.Timber.Darkened(0.15f), new Vector3(0, 0, 90));
                kit.Box(new Vector3(0.3f, 0.04f, 0.9f), kit.Back + new Vector3(0.45f * kit.BackWidth, 0, 0.1f), new Color(0.25f, 0.45f, 0.7f));
                break;
            case ProviderRule.MysticalGarden:
                Garden(kit, new Color(0.85f, 0.4f, 0.75f));
                break;
            default:
                Hall(kit, Paint.Timber, Paint.Slate);
                var colour = ResourceColour(resource);
                kit.Box(new Vector3(0.22f, 0.22f, 0.22f), kit.FrontLeft + new Vector3(-0.12f, 0, 0), colour);
                kit.Box(new Vector3(0.22f, 0.22f, 0.22f), kit.FrontLeft + new Vector3(0.14f, 0, 0.05f), colour.Darkened(0.15f));
                kit.Box(new Vector3(0.2f, 0.2f, 0.2f), kit.FrontLeft + new Vector3(0, 0.22f, 0.02f), colour.Lightened(0.1f));
                break;
        }
    }

    private static void Buff(Kit kit, BuffRule? rule, Color tint)
    {
        switch (rule)
        {
            case BuffRule.FaerieRing:
                Mushrooms(kit, kit.Mid, 0.5f, 9);
                break;
            case BuffRule.Temple:
                Temple(kit, kit.Back + new Vector3(0, 0, 0.15f), 0.8f * kit.BackWidth, 0.85f, Paint.Marble, Paint.BlueRoof);
                break;
            case BuffRule.Stables:
                Hall(kit, Paint.Timber, Paint.RedRoof);
                Fence(kit, kit.FrontLeft);
                break;
            case BuffRule.CloverField:
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Ball(0.45f, 0.06f, new Vector3(dx, 0, dy), new Color(0.25f, 0.6f, 0.22f));
                    kit.Ball(0.08f, 0, new Vector3(dx, 0.08f, dy) + kit.Jitter(dx, dy, 0.25f), new Color(0.4f, 0.85f, 0.35f));
                }

                break;
            case BuffRule.Rainbow:
                var bands = new[] { new Color(0.9f, 0.2f, 0.2f), new Color(0.95f, 0.8f, 0.2f), new Color(0.25f, 0.7f, 0.3f), new Color(0.3f, 0.45f, 0.95f) };
                for (var band = 0; band < bands.Length; band++)
                {
                    for (var i = 0; i <= 10; i++)
                    {
                        var angle = i * Mathf.Pi / 10;
                        var radius = 0.9f - (band * 0.1f);
                        kit.Ball(0.08f, 0, kit.Mid + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0), bands[band]);
                    }
                }

                break;
            case BuffRule.RallyFlag:
                kit.Cyl(0.04f, 1.3f, kit.Mid, Paint.Timber);
                kit.Box(new Vector3(0.5f, 0.3f, 0.03f), kit.Mid + new Vector3(0.27f, 0.95f, 0), new Color(0.8f, 0.15f, 0.12f));
                break;
            case BuffRule.ManaVortex:
                kit.Add(ModelShape.Cone, new Vector3(0.55f, 0.6f, 0), kit.Mid + new Vector3(0, 0.3f, 0), new Color(0.3f, 0.4f, 0.9f), new Vector3(180, 0, 0));
                kit.Add(ModelShape.Cone, new Vector3(0.35f, 0.5f, 0), kit.Mid + new Vector3(0, 0.75f, 0), new Color(0.55f, 0.6f, 0.98f), new Vector3(180, 0, 0));
                break;
            case BuffRule.MagicWell:
                Well(kit, new Color(0.3f, 0.5f, 0.95f));
                break;
            default: // the fountains and springs
                Fountain(kit, rule == BuffRule.FountainOfMagic ? new Color(0.55f, 0.35f, 0.9f) : new Color(0.3f, 0.55f, 0.85f), tint);
                break;
        }
    }

    private static void Training(Kit kit, TrainingRule? rule, Color tint)
    {
        switch (rule)
        {
            case TrainingRule.LearningStone:
                kit.Add(ModelShape.Box, new Vector3(0.42f, 0.85f, 0.26f), kit.Mid + new Vector3(0, 0.42f, 0), Paint.Stone, new Vector3(0, 15, 4));
                kit.Ball(0.18f, 0.12f, kit.Mid + new Vector3(0.4f, 0, 0.3f), Paint.Stone.Darkened(0.1f));
                break;
            case TrainingRule.Gazebo:
                Temple(kit, kit.Mid, 0.95f, 0.95f, Paint.Marble, Paint.Marble);
                kit.Ball(0.4f, 0.25f, kit.Mid + new Vector3(0, 0.95f, 0), tint);
                break;
            case TrainingRule.LibraryOfEnlightenment:
                Hall(kit, Paint.Marble, Paint.BlueRoof, towerRight: true);
                break;
            case TrainingRule.TreeOfKnowledge:
                Tree(kit, kit.Mid, 1.5f, pine: false);
                for (var i = 0; i < 4; i++)
                {
                    kit.Ball(0.07f, 0, kit.Mid + new Vector3(Mathf.Cos(i * 1.7f) * 0.45f, 1.05f + (0.1f * (i % 2)), Mathf.Sin(i * 1.7f) * 0.45f), Paint.Gold);
                }

                break;
            case TrainingRule.Arena or TrainingRule.ColosseumOfTheMagi:
                var high = rule == TrainingRule.Arena ? 0.4f : 0.6f;
                for (var i = 0; i < 10; i++)
                {
                    var angle = i * Mathf.Tau / 10;
                    kit.Add(ModelShape.Box, new Vector3(0.42f, high, 0.14f), kit.Mid + new Vector3(Mathf.Cos(angle) * 0.75f, high / 2, Mathf.Sin(angle) * 0.75f), Paint.Sandstone, new Vector3(0, -angle * 180 / Mathf.Pi + 90, 0));
                }

                if (rule == TrainingRule.ColosseumOfTheMagi)
                {
                    kit.Ball(0.16f, 0, kit.Mid + new Vector3(0, 0.3f, 0), tint);
                }

                break;
            case TrainingRule.DreamTeacher:
                kit.Pyr(0.55f, 0.85f, kit.Mid, new Color(0.4f, 0.3f, 0.6f), 12);
                kit.Ball(0.1f, 0, kit.Mid + new Vector3(0, 1.0f, 0), Paint.Marble);
                break;
            case TrainingRule.TrainingGrounds:
                Fence(kit, kit.Back + new Vector3(0, 0, 0.1f));
                foreach (var x in new[] { -0.4f, 0.4f })
                {
                    kit.Cyl(0.05f, 0.5f, kit.Mid + new Vector3(x, 0, 0), Paint.Timber);
                    kit.Ball(0.1f, 0, kit.Mid + new Vector3(x, 0.6f, 0), Paint.Canvas);
                    kit.Box(new Vector3(0.4f, 0.05f, 0.05f), kit.Mid + new Vector3(x, 0.4f, 0), Paint.Timber);
                }

                break;
            case TrainingRule.MarlettoTower:
                Tower(kit, kit.Mid, 0.34f, 1.5f, Paint.Stone, Paint.RedRoof, 0.5f);
                break;
            case TrainingRule.StarAxis:
                kit.Box(new Vector3(0.6f, 0.14f, 0.6f), kit.Mid, Paint.DarkStone);
                kit.Pyr(0.18f, 1.6f, kit.Mid + new Vector3(0, 0.14f, 0), Paint.Stone);
                kit.Ball(0.13f, 0, kit.Mid + new Vector3(0, 1.85f, 0), Paint.Gold);
                break;
            case TrainingRule.GardenOfRevelation:
                Garden(kit, Paint.Gold);
                break;
            default:
                Hall(kit, Paint.Stone, Paint.BlueRoof);
                break;
        }
    }

    private static void Bank(Kit kit, BankRule? rule, Color tint)
    {
        switch (rule)
        {
            case BankRule.Lair or BankRule.Hideout or BankRule.ImpCache or BankRule.NagaBank:
                Hill(kit, rule == BankRule.ImpCache ? new Color(0.4f, 0.24f, 0.2f) : Paint.Rock);
                var at = new Vector3(kit.Entrance?.X ?? kit.Back.X, 0, kit.Z0 + 0.4f);
                kit.Box(new Vector3(0.55f, 0.55f, 0.08f), at, Paint.Doorway);
                kit.Ball(0.2f, 0.12f, at + new Vector3(0.6f, 0, 0.25f), Paint.Rock.Lightened(0.1f));
                break;
            case BankRule.Churchyard or BankRule.Crypt:
                Hall(kit, Paint.DarkStone, Paint.Slate.Darkened(0.2f), towerRight: rule == BankRule.Churchyard);
                foreach (var stone in new[] { kit.FrontLeft, kit.FrontRight })
                {
                    kit.Box(new Vector3(0.16f, 0.3f, 0.06f), stone + new Vector3(-0.18f, 0, 0), Paint.Stone);
                    kit.Box(new Vector3(0.16f, 0.26f, 0.06f), stone + new Vector3(0.18f, 0, 0.12f), Paint.Stone);
                }

                break;
            case BankRule.DragonCity:
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Pyr(0.25f, 1.1f + (0.5f * kit.Noise(dx, dy, 3)), new Vector3(dx, 0, dy), new Color(0.35f, 0.15f, 0.12f), 15);
                }

                kit.Box(new Vector3(0.8f * kit.BackWidth, 0.3f, 0.6f), kit.Back, Paint.DarkStone);
                break;
            case BankRule.ForestGlen:
                foreach (var (dx, dy) in kit.Blocked)
                {
                    Tree(kit, new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.15f), 0.85f, pine: kit.Noise(dx, dy, 4) < 0.5f);
                }

                break;
            case BankRule.Ruins or BankRule.MedusaStores:
                Ruins(kit, Paint.Sandstone);
                break;
            default: // keeps, mansions, treasuries
                Hall(kit, Paint.Stone, tint.Darkened(0.3f), towerRight: true);
                break;
        }
    }

    private static void Fountain(Kit kit, Color water, Color stone)
    {
        var at = kit.Mid;
        kit.Cyl(0.5f, 0.2f, at, Paint.Stone.Lerp(stone, 0.2f));
        kit.Cyl(0.42f, 0.03f, at + new Vector3(0, 0.19f, 0), water);
        kit.Cyl(0.08f, 0.5f, at + new Vector3(0, 0.2f, 0), Paint.Stone);
        kit.Ball(0.14f, 0.07f, at + new Vector3(0, 0.7f, 0), water.Lightened(0.2f));
    }

    private static void Well(Kit kit, Color water)
    {
        var at = kit.Mid;
        kit.Cyl(0.32f, 0.3f, at, Paint.Stone);
        kit.Cyl(0.26f, 0.03f, at + new Vector3(0, 0.29f, 0), water);
        kit.Box(new Vector3(0.05f, 0.7f, 0.05f), at + new Vector3(-0.3f, 0, 0), Paint.Timber);
        kit.Box(new Vector3(0.05f, 0.7f, 0.05f), at + new Vector3(0.3f, 0, 0), Paint.Timber);
        kit.Roof(0.75f, 0.5f, 0.25f, at + new Vector3(0, 0.7f, 0), Paint.BrownRoof, alongX: true);
    }

    private static void Garden(Kit kit, Color bloom)
    {
        foreach (var (dx, dy) in kit.Blocked)
        {
            var at = new Vector3(dx, 0, dy);
            kit.Box(new Vector3(0.8f, 0.1f, 0.8f), at, new Color(0.24f, 0.45f, 0.2f));
            for (var i = 0; i < 3; i++)
            {
                kit.Ball(0.07f, 0, at + new Vector3(0, 0.15f, 0) + kit.Jitter(dx + (10 * i), dy, 0.3f), bloom.Lightened(0.15f * i));
            }
        }

        Fountain(kit, new Color(0.3f, 0.55f, 0.85f), Paint.Marble);
    }

    private static void Fence(Kit kit, Vector3 at)
    {
        foreach (var x in new[] { -0.35f, 0f, 0.35f })
        {
            kit.Cyl(0.03f, 0.32f, at + new Vector3(x, 0, 0.3f), Paint.Timber);
        }

        kit.Box(new Vector3(0.8f, 0.04f, 0.03f), at + new Vector3(0, 0.24f, 0.3f), Paint.Timber);
        kit.Box(new Vector3(0.8f, 0.04f, 0.03f), at + new Vector3(0, 0.12f, 0.3f), Paint.Timber);
    }

    // ---- Scenery ----

    /// <summary>A scenery object by its kind (<see cref="SceneryTable.KindOf"/>): landforms here, the rest in <see cref="Growth"/>.</summary>
    private static void Scenery(Kit kit, string kind, string id)
    {
        switch (kind)
        {
            case "mountain":
                Peaks(kit, Paint.Rock, 0.7f, 1.5f, snow: true);
                break;
            case "volcano":
                Peaks(kit, new Color(0.32f, 0.24f, 0.2f), 0.6f, 1.6f, snow: false);
                var top = kit.Mid + new Vector3(0, 1.95f, 0);
                kit.Cone(0.32f, 0.12f, top, new Color(0.18f, 0.12f, 0.1f));
                kit.Ball(0.2f, 0.08f, top + new Vector3(0, 0.12f, 0), new Color(1f, 0.45f, 0.1f));
                break;
            case "ice-ridge":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var n = kit.Noise(dx, dy, 5);
                    kit.Add(ModelShape.Pyramid, new Vector3(0.45f, 0.6f + (0.6f * n), 0), new Vector3(dx, 0.3f + (0.3f * n), dy) + kit.Jitter(dx, dy, 0.12f), new Color(0.8f, 0.88f, 0.96f).Darkened(0.12f * n), new Vector3(0, 40 * n, 6));
                }

                break;
            case "dune":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Ball(0.75f, 0.25f + (0.2f * kit.Noise(dx, dy, 6)), new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.15f), new Color(0.86f, 0.75f, 0.5f));
                }

                break;
            case "pillars":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var height = 1.1f + (0.6f * kit.Noise(dx, dy, 7));
                    kit.Cyl(0.24f, height, new Vector3(dx, 0, dy), new Color(0.48f, 0.45f, 0.5f));
                    kit.Box(new Vector3(0.56f, 0.1f, 0.56f), new Vector3(dx, height, dy), new Color(0.42f, 0.4f, 0.45f));
                }

                break;
            case "crater":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var at = new Vector3(dx, 0, dy);
                    if (kit.IsEdge(dx, dy))
                    {
                        kit.Ball(0.6f, 0.3f, at, new Color(0.36f, 0.3f, 0.25f));
                    }
                    else
                    {
                        kit.Cyl(0.62f, 0.03f, at, new Color(0.16f, 0.13f, 0.11f));
                    }
                }

                break;
            case "lake" or "pond":
                Water(kit, new Color(0.2f, 0.42f, 0.7f));
                break;
            case "mire":
                Water(kit, new Color(0.26f, 0.32f, 0.18f));
                foreach (var (dx, dy) in kit.Blocked)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        kit.Cyl(0.02f, 0.35f, new Vector3(dx, 0, dy) + kit.Jitter(dx + (7 * i), dy, 0.4f), new Color(0.45f, 0.42f, 0.22f));
                    }
                }

                break;
            default:
                Growth(kit, kind, id);
                break;
        }
    }

    /// <summary>Scenery that grows: trees, forests, bushes, mushrooms, flowers.</summary>
    private static void Growth(Kit kit, string kind, string id)
    {
        switch (kind)
        {
            case "forest":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    Tree(kit, new Vector3(dx - 0.2f, 0, dy - 0.15f) + kit.Jitter(dx, dy, 0.1f), 0.8f + (0.4f * kit.Noise(dx, dy, 8)), pine: kit.Noise(dx, dy, 9) < 0.6f);
                    Tree(kit, new Vector3(dx + 0.25f, 0, dy + 0.2f) + kit.Jitter(dy, dx, 0.1f), 0.6f + (0.3f * kit.Noise(dy, dx, 8)), pine: kit.Noise(dy, dx, 9) < 0.6f);
                }

                break;
            case "tree":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    Tree(kit, new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.12f), 0.9f + (0.3f * kit.Noise(dx, dy, 8)), pine: id.Contains("pine", StringComparison.Ordinal) || kit.Noise(dx, dy, 9) < 0.4f);
                }

                break;
            case "dead-tree":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var at = new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.1f);
                    var bark = new Color(0.38f, 0.33f, 0.28f);
                    kit.Add(ModelShape.Cone, new Vector3(0.09f, 1.0f, 0), at + new Vector3(0, 0.5f, 0), bark, new Vector3(0, 0, 4));
                    kit.Add(ModelShape.Box, new Vector3(0.04f, 0.45f, 0.04f), at + new Vector3(0.12f, 0.62f, 0), bark, new Vector3(0, 0, -45));
                    kit.Add(ModelShape.Box, new Vector3(0.04f, 0.35f, 0.04f), at + new Vector3(-0.1f, 0.5f, 0.02f), bark, new Vector3(0, 30, 50));
                }

                break;
            case "bush":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    for (var i = 0; i < 3; i++)
                    {
                        kit.Ball(0.22f + (0.08f * kit.Noise(dx, dy, i)), 0.18f, new Vector3(dx, 0.08f, dy) + kit.Jitter(dx + (5 * i), dy, 0.25f), new Color(0.22f, 0.42f, 0.2f).Lightened(0.08f * i));
                    }
                }

                break;
            case "mushrooms":
                Mushrooms(kit, kit.Mid, kit.Blocked.Count > 1 ? 0.55f : 0.2f, kit.Blocked.Count > 1 ? 8 : 3);
                break;
            case "flowers":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Ball(0.42f, 0.05f, new Vector3(dx, 0, dy), new Color(0.3f, 0.55f, 0.25f));
                    var blooms = new[] { new Color(0.9f, 0.3f, 0.35f), new Color(0.95f, 0.85f, 0.3f), new Color(0.6f, 0.4f, 0.9f), Colors.White };
                    for (var i = 0; i < 5; i++)
                    {
                        kit.Ball(0.06f, 0, new Vector3(dx, 0.08f, dy) + kit.Jitter(dx + (3 * i), dy + i, 0.3f), blooms[i % blooms.Length]);
                    }
                }

                break;
            default:
                Remains(kit, kind);
                break;
        }
    }

    /// <summary>The rest of the scenery: fissures, mounds, ruins, bones, walls, and rocks for any kind without a look of its own.</summary>
    private static void Remains(Kit kit, string kind)
    {
        switch (kind)
        {
            case "fissure":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var turn = kit.Turn(dx, dy);
                    var length = turn % 90 == 0 ? 1.1f : 1.5f;
                    kit.Add(ModelShape.Box, new Vector3(length + 0.05f, 0.04f, 0.32f), new Vector3(dx, 0.02f, dy), new Color(0.08f, 0.06f, 0.05f), new Vector3(0, turn, 0));
                    kit.Add(ModelShape.Box, new Vector3(length, 0.1f, 0.12f), new Vector3(dx, 0.05f, dy) + kit.Across(turn, 0.24f), Paint.Rock.Darkened(0.1f), new Vector3(0, turn, 0));
                    kit.Add(ModelShape.Box, new Vector3(length, 0.1f, 0.12f), new Vector3(dx, 0.05f, dy) - kit.Across(turn, 0.24f), Paint.Rock.Darkened(0.1f), new Vector3(0, turn, 0));
                }

                break;
            case "mound":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    kit.Ball(0.72f, 0.35f + (0.15f * kit.Noise(dx, dy, 10)), new Vector3(dx, 0, dy), Paint.Earth.Lerp(new Color(0.35f, 0.45f, 0.25f), 0.4f));
                }

                break;
            case "ruins":
                Ruins(kit, Paint.Stone);
                break;
            case "bones":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var at = new Vector3(dx, 0, dy);
                    for (var i = 0; i < 4; i++)
                    {
                        kit.Add(ModelShape.Box, new Vector3(0.04f, 0.4f, 0.04f), at + new Vector3(-0.25f + (i * 0.15f), 0.15f, 0), Paint.Bone, new Vector3(0, 0, 30 - (i * 3)));
                    }

                    kit.Add(ModelShape.Cylinder, new Vector3(0.04f, 0.7f, 0), at + new Vector3(0, 0.05f, 0.05f), Paint.Bone, new Vector3(0, 0, 90));
                    kit.Ball(0.13f, 0.11f, at + new Vector3(0.38f, 0.1f, 0.15f), Paint.Bone);
                }

                break;
            case "wall":
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var turn = kit.Turn(dx, dy);
                    var length = turn % 90 == 0 ? 1.0f : 1.42f;
                    kit.Add(ModelShape.Box, new Vector3(length, 0.6f, 0.26f), new Vector3(dx, 0.3f, dy), Paint.Stone, new Vector3(0, turn, 0));
                    kit.Add(ModelShape.Box, new Vector3(0.2f, 0.14f, 0.28f), new Vector3(dx, 0.67f, dy) + kit.Along(turn, 0.25f), Paint.Stone.Darkened(0.05f), new Vector3(0, turn, 0));
                    kit.Add(ModelShape.Box, new Vector3(0.2f, 0.14f, 0.28f), new Vector3(dx, 0.67f, dy) - kit.Along(turn, 0.25f), Paint.Stone.Darkened(0.05f), new Vector3(0, turn, 0));
                }

                break;
            default: // rocks, and any kind without a look of its own
                foreach (var (dx, dy) in kit.Blocked)
                {
                    var n = kit.Noise(dx, dy, 11);
                    kit.Ball(0.4f + (0.12f * n), 0.3f + (0.15f * n), new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.1f), Paint.Rock.Lightened(0.1f * n));
                    kit.Ball(0.22f, 0.16f, new Vector3(dx + 0.3f, 0, dy + 0.25f) + kit.Jitter(dy, dx, 0.08f), Paint.Rock.Darkened(0.08f));
                }

                break;
        }
    }

    /// <summary>A range of peaks, the highest in the middle of the footprint; the tallest snow-capped.</summary>
    private static void Peaks(Kit kit, Color rock, float low, float rise, bool snow)
    {
        var reach = kit.Blocked.Max(c => (new Vector3(c.Dx, 0, c.Dy) - kit.Mid).Length()) + 0.5f;
        foreach (var (dx, dy) in kit.Blocked)
        {
            var at = new Vector3(dx, 0, dy) + kit.Jitter(dx, dy, 0.15f);
            var n = kit.Noise(dx, dy, 12);
            var height = low + (rise * (1 - ((at - kit.Mid).Length() / reach))) + (0.3f * n);
            var radius = 0.7f + (0.15f * n);
            kit.Cone(radius, height, at, rock.Lightened(0.1f * (n - 0.5f)));
            if (snow && height > 1.3f)
            {
                kit.Cone(radius * 0.36f, height * 0.36f, at + new Vector3(0, height * 0.64f, 0), new Color(0.92f, 0.93f, 0.95f));
            }
        }
    }

    /// <summary>Water over the footprint, a disc a tile, with a sandy edge round the shore tiles.</summary>
    private static void Water(Kit kit, Color water)
    {
        foreach (var (dx, dy) in kit.Blocked)
        {
            var at = new Vector3(dx, 0, dy);
            if (kit.IsEdge(dx, dy))
            {
                kit.Cyl(0.8f, 0.03f, at, new Color(0.62f, 0.56f, 0.4f));
            }

            kit.Cyl(0.72f, 0.05f, at + new Vector3(0, 0.01f, 0), water);
        }
    }

    /// <summary>A tree <paramref name="height"/> high: a pine's stacked cones, or a broadleaf's round crown on its trunk.</summary>
    private static void Tree(Kit kit, Vector3 at, float height, bool pine)
    {
        var bark = new Color(0.36f, 0.26f, 0.18f);
        if (pine)
        {
            kit.Cyl(0.06f, height * 0.3f, at, bark);
            kit.Cone(0.36f * height, 0.6f * height, at + new Vector3(0, 0.22f * height, 0), new Color(0.14f, 0.32f, 0.18f));
            kit.Cone(0.26f * height, 0.5f * height, at + new Vector3(0, 0.55f * height, 0), new Color(0.16f, 0.36f, 0.2f));
            return;
        }

        kit.Cyl(0.07f, height * 0.5f, at, bark);
        kit.Ball(0.38f * height, 0.32f * height, at + new Vector3(0, 0.72f * height, 0), new Color(0.22f, 0.44f, 0.18f));
    }

    private static void Mushrooms(Kit kit, Vector3 at, float radius, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = i * Mathf.Tau / count;
            var spot = at + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
            var height = 0.14f + (0.1f * kit.Noise(i, count, 13));
            kit.Cyl(0.03f, height, spot, new Color(0.9f, 0.86f, 0.78f));
            kit.Ball(0.09f, 0.05f, spot + new Vector3(0, height, 0), i % 2 == 0 ? new Color(0.75f, 0.2f, 0.15f) : new Color(0.6f, 0.45f, 0.3f));
        }
    }

    /// <summary>Broken walls round the footprint's edge, a fallen column and rubble.</summary>
    private static void Ruins(Kit kit, Color stone)
    {
        foreach (var (dx, dy) in kit.Blocked)
        {
            var at = new Vector3(dx, 0, dy);
            var n = kit.Noise(dx, dy, 14);
            if (kit.IsEdge(dx, dy))
            {
                kit.Box(new Vector3(0.9f, 0.2f + (0.6f * n), 0.2f), at + new Vector3(0, 0, -0.3f), stone.Darkened(0.1f * n));
            }

            if (n > 0.6f)
            {
                kit.Add(ModelShape.Cylinder, new Vector3(0.12f, 0.8f, 0), at + new Vector3(0, 0.12f, 0.1f), Paint.Marble.Darkened(0.2f), new Vector3(0, 30, 90));
            }
            else
            {
                kit.Ball(0.18f, 0.12f, at + kit.Jitter(dx, dy, 0.3f), stone.Darkened(0.15f));
            }
        }
    }

    /// <summary>The colours the looks share.</summary>
    private static class Paint
    {
        public static readonly Color Stone = new(0.56f, 0.54f, 0.5f);
        public static readonly Color DarkStone = new(0.32f, 0.31f, 0.3f);
        public static readonly Color Sandstone = new(0.78f, 0.66f, 0.45f);
        public static readonly Color Marble = new(0.88f, 0.87f, 0.83f);
        public static readonly Color Rock = new(0.46f, 0.43f, 0.4f);
        public static readonly Color Earth = new(0.42f, 0.34f, 0.26f);
        public static readonly Color Plaster = new(0.82f, 0.76f, 0.64f);
        public static readonly Color Timber = new(0.45f, 0.31f, 0.19f);
        public static readonly Color DarkTimber = new(0.28f, 0.21f, 0.15f);
        public static readonly Color Thatch = new(0.66f, 0.56f, 0.32f);
        public static readonly Color Canvas = new(0.84f, 0.8f, 0.68f);
        public static readonly Color RedRoof = new(0.62f, 0.24f, 0.16f);
        public static readonly Color BrownRoof = new(0.4f, 0.27f, 0.17f);
        public static readonly Color BlueRoof = new(0.24f, 0.36f, 0.6f);
        public static readonly Color Slate = new(0.3f, 0.32f, 0.38f);
        public static readonly Color Doorway = new(0.1f, 0.08f, 0.07f);
        public static readonly Color Iron = new(0.22f, 0.22f, 0.24f);
        public static readonly Color Steel = new(0.72f, 0.74f, 0.78f);
        public static readonly Color Brass = new(0.72f, 0.58f, 0.3f);
        public static readonly Color Gold = new(0.95f, 0.78f, 0.25f);
        public static readonly Color Bone = new(0.88f, 0.85f, 0.75f);
        public static readonly Color Awning = new(0.75f, 0.2f, 0.18f);
        public static readonly Color Awning2 = new(0.2f, 0.4f, 0.7f);
    }

    /// <summary>
    /// Builds a look on a footprint: its tiles and bounds, where its back row and entrance are, and pieces given by where they stand (a box's,
    /// cylinder's, cone's or pyramid's base, a ball's centre), each put on the footprint's tile nearest it.
    /// </summary>
    private sealed class Kit
    {
        private readonly List<ModelPart> _parts;
        private readonly string _seed;
        private readonly HashSet<(int, int)> _blocked;
        private Vector3 _origin;
        private float _scale = 1f;

        public Kit(Footprint footprint, List<ModelPart> parts, string seed)
        {
            _parts = parts;
            _seed = seed;
            Cells = [.. footprint.OccupiedCells.Select(c => (c.Dx, c.Dy))];
            Blocked = [.. footprint.OccupiedCells.Where(c => c.Cell == FootprintCell.Blocked).Select(c => (c.Dx, c.Dy))];
            _blocked = [.. Blocked];
            var visit = footprint.OccupiedCells.Where(c => c.Cell == FootprintCell.Visit).Select(c => (c.Dx, c.Dy)).ToList();
            Entrance = visit.Count > 0 ? new Vector3(visit[0].Dx, 0, visit[0].Dy) : null;
            var body = Blocked.Count > 0 ? Blocked : Cells;
            if (body.Count == 0)
            {
                return;
            }

            (X0, X1, Z0, Z1) = (body.Min(c => c.Dx), body.Max(c => c.Dx), body.Min(c => c.Dy), body.Max(c => c.Dy));
            Mid = new Vector3((float)body.Average(c => c.Dx), 0, (float)body.Average(c => c.Dy));
            var back = body.Where(c => c.Dy == Z0).ToList();
            var (left, right) = (back.Min(c => c.Dx), back.Max(c => c.Dx));
            Back = new Vector3((left + right) / 2f, 0, Z0);
            BackWidth = right - left + 1;
            var front = Blocked.Where(c => c.Dy > Z0).OrderBy(c => c.Dx).ToList();
            FrontLeft = front.Count > 0 ? new Vector3(front[0].Dx, 0, front[0].Dy) : Back + new Vector3(-0.3f, 0, 0.6f);
            FrontRight = front.Count > 1 ? new Vector3(front[^1].Dx, 0, front[^1].Dy) : Back + new Vector3(0.3f, 0, 0.6f);
        }

        /// <summary>Every tile of the footprint.</summary>
        public IReadOnlyList<(int Dx, int Dy)> Cells { get; }

        public IReadOnlyList<(int Dx, int Dy)> Blocked { get; }

        public Vector3? Entrance { get; }

        public int X0 { get; }

        public int X1 { get; }

        public int Z0 { get; }

        public int Z1 { get; }

        /// <summary>The middle of the blocked tiles (of every tile when none is blocked), on the ground.</summary>
        public Vector3 Mid { get; }

        /// <summary>The middle of the back row of blocked tiles, on the ground.</summary>
        public Vector3 Back { get; }

        public int BackWidth { get; }

        /// <summary>The leftmost blocked tile in front of the back row (beside the entrance), or a spot before the back row's left.</summary>
        public Vector3 FrontLeft { get; }

        /// <summary>The rightmost blocked tile in front of the back row, or a spot before the back row's right.</summary>
        public Vector3 FrontRight { get; }

        /// <summary>A number in [0, 1) that is the same for this look, the tile and <paramref name="salt"/> every time.</summary>
        public float Noise(int dx, int dy, int salt)
        {
            var hash = 2166136261u;
            foreach (var c in _seed)
            {
                hash = (hash ^ c) * 16777619u;
            }

            foreach (var n in new[] { dx, dy, salt })
            {
                hash = (hash ^ (uint)n) * 16777619u;
                hash ^= hash >> 13;
            }

            return (hash % 10000) / 10000f;
        }

        /// <summary>A small offset on the ground, at most <paramref name="reach"/> along X and Z.</summary>
        public Vector3 Jitter(int dx, int dy, float reach) =>
            new((Noise(dx, dy, 101) - 0.5f) * 2 * reach, 0, (Noise(dx, dy, 102) - 0.5f) * 2 * reach);

        /// <summary>A tile with a side on no other blocked tile: the shore of a lake, the rim of a crater.</summary>
        public bool IsEdge(int dx, int dy) =>
            !_blocked.Contains((dx - 1, dy)) || !_blocked.Contains((dx + 1, dy)) || !_blocked.Contains((dx, dy - 1)) || !_blocked.Contains((dx, dy + 1));

        /// <summary>
        /// Which way a run of tiles (a wall, a fissure) goes through this tile, as a turn about Y in degrees: along X (0), along Z (90) or along
        /// a diagonal (±45).
        /// </summary>
        public float Turn(int dx, int dy) =>
            _blocked.Contains((dx - 1, dy)) || _blocked.Contains((dx + 1, dy)) ? 0
            : _blocked.Contains((dx, dy - 1)) || _blocked.Contains((dx, dy + 1)) ? 90
            : _blocked.Contains((dx + 1, dy + 1)) || _blocked.Contains((dx - 1, dy - 1)) ? -45
            : _blocked.Contains((dx + 1, dy - 1)) || _blocked.Contains((dx - 1, dy + 1)) ? 45
            : 0;

        /// <summary>A step of <paramref name="length"/> along a run turned <paramref name="turn"/> degrees.</summary>
        public Vector3 Along(float turn, float length) => new Vector3(1, 0, 0).Rotated(Vector3.Up, Mathf.DegToRad(turn)) * length;

        /// <summary>A step of <paramref name="length"/> across a run turned <paramref name="turn"/> degrees.</summary>
        public Vector3 Across(float turn, float length) => new Vector3(0, 0, 1).Rotated(Vector3.Up, Mathf.DegToRad(turn)) * length;

        /// <summary>A piece centred at <paramref name="centre"/>, on the footprint's tile nearest it.</summary>
        public void Add(ModelShape shape, Vector3 size, Vector3 centre, Color color, Vector3 rotation = default)
        {
            var at = _origin + ((centre - _origin) * _scale);
            _parts.Add(new ModelPart(shape, size * _scale, at * MapSpace.TileSize, color, Nearest(at), rotation));
        }

        /// <summary>From now on every piece is drawn <paramref name="factor"/> times its size, towards or away from <paramref name="origin"/>.</summary>
        public void ScaleAbout(Vector3 origin, float factor) => (_origin, _scale) = (origin, factor);

        /// <summary>A box standing on <paramref name="at"/>.</summary>
        public void Box(Vector3 size, Vector3 at, Color color) => Add(ModelShape.Box, size, at + (Vector3.Up * size.Y / 2), color);

        /// <summary>A cylinder standing on <paramref name="at"/>.</summary>
        public void Cyl(float radius, float height, Vector3 at, Color color) =>
            Add(ModelShape.Cylinder, new Vector3(radius, height, 0), at + (Vector3.Up * height / 2), color);

        /// <summary>A cone standing on <paramref name="at"/>.</summary>
        public void Cone(float radius, float height, Vector3 at, Color color) =>
            Add(ModelShape.Cone, new Vector3(radius, height, 0), at + (Vector3.Up * height / 2), color);

        /// <summary>A pyramid standing on <paramref name="at"/>, turned <paramref name="turn"/> degrees.</summary>
        public void Pyr(float half, float height, Vector3 at, Color color, float turn = 0) =>
            Add(ModelShape.Pyramid, new Vector3(half, height, 0), at + (Vector3.Up * height / 2), color, new Vector3(0, turn, 0));

        /// <summary>A ball (flattened to <paramref name="halfHeight"/>, 0 = round) centred at <paramref name="centre"/>.</summary>
        public void Ball(float radius, float halfHeight, Vector3 centre, Color color) => Add(ModelShape.Sphere, new Vector3(radius, halfHeight, 0), centre, color);

        /// <summary>A gable roof on <paramref name="at"/>, <paramref name="width"/> along X, its ridge along X when <paramref name="alongX"/>.</summary>
        public void Roof(float width, float depth, float height, Vector3 at, Color color, bool alongX)
        {
            var centre = at + (Vector3.Up * height / 2);
            if (alongX)
            {
                Add(ModelShape.Prism, new Vector3(depth, height, width), centre, color, new Vector3(0, 90, 0));
            }
            else
            {
                Add(ModelShape.Prism, new Vector3(width, height, depth), centre, color);
            }
        }

        private (int, int) Nearest(Vector3 at) =>
            Cells.MinBy(c => ((c.Dx - at.X) * (c.Dx - at.X)) + ((c.Dy - at.Z) * (c.Dy - at.Z)));
    }
}
