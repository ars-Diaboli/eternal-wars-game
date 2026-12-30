using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using Godot;
using static EternalWars.Godot.Shared.Map.PlaceholderLooks;
using static EternalWars.Godot.Shared.Map.SceneryLooks;

namespace EternalWars.Godot.Shared.Map;

internal static class SiteLooks
{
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
    internal static void Mine(Kit kit, ResourceType? resource, bool abandoned)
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
    internal static void Deposit(Kit kit, ResourceType? resource)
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
    internal static void Lodge(Kit kit, Color tint)
    {
        Hall(kit, new Color(0.56f, 0.46f, 0.34f), tint.Darkened(0.25f), towerRight: true);
        foreach (var at in kit.BackWidth == 2 ? new[] { kit.FrontLeft } : new[] { kit.FrontLeft, kit.FrontRight })
        {
            kit.Cyl(0.03f, 0.3f, at + new Vector3(-0.25f, 0, 0.2f), Paint.Timber);
            kit.Cyl(0.03f, 0.3f, at + new Vector3(0.25f, 0, 0.2f), Paint.Timber);
            kit.Box(new Vector3(0.6f, 0.04f, 0.03f), at + new Vector3(0, 0.22f, 0.2f), Paint.Timber);
        }
    }

    /// <summary>A hall on the footprint's back row: walls, a gable roof and a door facing the entrance; a round tower at its right end if asked.</summary>
    internal static void Hall(Kit kit, Color wall, Color roof, bool towerRight = false)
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
    internal static void House(Kit kit, Vector3 at, float width, float depth, float height, Color wall, Color roof, float roofHeight, bool alongX)
    {
        kit.Box(new Vector3(width, height, depth), at, wall);
        kit.Roof(width + 0.1f, depth + 0.1f, roofHeight, at + new Vector3(0, height, 0), roof, alongX);
    }

    /// <summary>A round tower with a cone roof.</summary>
    internal static void Tower(Kit kit, Vector3 at, float radius, float height, Color wall, Color roof, float roofHeight)
    {
        kit.Cyl(radius, height, at, wall);
        kit.Cone(radius + 0.06f, roofHeight, at + new Vector3(0, height, 0), roof);
    }

    /// <summary>A temple: a plinth, four columns and a gable roof.</summary>
    internal static void Temple(Kit kit, Vector3 at, float width, float depth, Color stone, Color roof)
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
    internal static void Stall(Kit kit, Vector3 at, Color awning)
    {
        kit.Box(new Vector3(0.5f, 0.28f, 0.32f), at, Paint.Timber);
        kit.Cyl(0.025f, 0.55f, at + new Vector3(-0.27f, 0, -0.1f), Paint.Timber);
        kit.Cyl(0.025f, 0.55f, at + new Vector3(0.27f, 0, -0.1f), Paint.Timber);
        kit.Add(ModelShape.Box, new Vector3(0.62f, 0.04f, 0.46f), at + new Vector3(0, 0.56f, 0), awning, new Vector3(14, 0, 0));
    }

    internal static void Barrels(Kit kit, Vector3 at)
    {
        kit.Cyl(0.11f, 0.26f, at + new Vector3(-0.12f, 0, 0), Paint.Timber.Lightened(0.1f));
        kit.Cyl(0.11f, 0.26f, at + new Vector3(0.14f, 0, 0.06f), Paint.Timber);
    }

    internal static void SignBoard(Kit kit, Vector3 at)
    {
        kit.Cyl(0.03f, 0.6f, at, Paint.Timber);
        kit.Box(new Vector3(0.3f, 0.2f, 0.03f), at + new Vector3(0.12f, 0.36f, 0), Paint.Awning);
    }

    /// <summary>A cannon on its carriage, its barrel raised towards the viewer.</summary>
    internal static void Cannon(Kit kit, Vector3 at)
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
    internal static void HillFort(Kit kit)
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
    internal static void Sphinx(Kit kit)
    {
        var at = kit.Back + new Vector3(0, 0, 0.1f);
        kit.Box(new Vector3(0.8f * kit.BackWidth, 0.15f, 0.85f), at, Paint.Sandstone.Darkened(0.15f));
        kit.Ball(0.6f, 0.3f, at + new Vector3(-0.15f, 0.3f, 0), Paint.Sandstone);
        kit.Box(new Vector3(0.32f, 0.42f, 0.32f), at + new Vector3(0.5f, 0.35f, 0.05f), Paint.Sandstone.Lightened(0.08f));
        kit.Pyr(0.22f, 0.22f, at + new Vector3(0.5f, 0.77f, 0.05f), new Color(0.25f, 0.4f, 0.7f));
    }

    internal static void Tents(Kit kit, Color canvas)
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

    internal static void WitchHut(Kit kit)
    {
        var at = kit.Back + new Vector3(0, 0, 0.1f);
        kit.Add(ModelShape.Box, new Vector3(0.75f, 0.5f, 0.65f), at + new Vector3(0, 0.25f, 0), Paint.DarkTimber, new Vector3(0, 8, 0));
        kit.Add(ModelShape.Cone, new Vector3(0.6f, 0.75f, 0), at + new Vector3(0.05f, 0.85f, 0), Paint.Thatch, new Vector3(0, 0, 9));
        kit.Ball(0.17f, 0.13f, kit.FrontLeft, Paint.Iron); // a cauldron
    }

    internal static void BorderPost(Kit kit, Color tint, bool gate)
    {
        var at = kit.Mid;
        if (gate)
        {
            if (kit.Blocked.Count == 2)
            {
                foreach (var (x, z) in kit.Blocked)
                {
                    var post = new Vector3(x, 0, z);
                    kit.Box(new Vector3(.66f, 1.28f, .66f), post, tint);
                    kit.Box(new Vector3(.82f, .14f, .82f), post + Vector3.Up * 1.28f, tint.Darkened(.2f));
                }

                return;
            }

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

    internal static void Shrine(Kit kit, int level)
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

    internal static void Prison(Kit kit)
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
    internal static void Garrison(Kit kit)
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
    internal static void Portal(Kit kit, Color tint)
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

    internal static void Tomb(Kit kit)
    {
        var at = kit.Back + new Vector3(0, 0, 0.1f);
        kit.Box(new Vector3(0.9f, 0.22f, 0.5f), at, Paint.Stone);
        kit.Box(new Vector3(0.5f, 0.6f, 0.12f), at + new Vector3(0, 0, -0.3f), Paint.Stone.Darkened(0.1f));
        kit.Add(ModelShape.Box, new Vector3(0.05f, 0.6f, 0.03f), at + new Vector3(0.1f, 0.32f, 0.05f), Paint.Steel, new Vector3(0, 0, 80));
    }

    // ---- Providers, buffs, training sites and banks ----

    internal static void Provider(Kit kit, ProviderRule? rule, ResourceType? resource)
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

    internal static void Buff(Kit kit, BuffRule? rule, Color tint)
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

    internal static void Training(Kit kit, TrainingRule? rule, Color tint)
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

    internal static void Bank(Kit kit, BankRule? rule, Color tint)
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
}
