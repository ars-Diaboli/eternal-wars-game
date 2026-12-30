using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Carry the dry basin and the volcanic rift out past the last houses, leaving the western road open.</summary>
internal static class TownBadlands
{
    public static void Dress(Node3D layout, string townType, SceneryModels models)
    {
        if (townType is not (TownIds.Stronghold or TownIds.Inferno) ||
            layout.GetNodeOrNull<Node3D>("Land") is not { } land)
        {
            return;
        }

        // Existing scenery, batched without shadows. Positions and sizes in metres, yaw in radians.
        // At 1440p the far mesa covers about 400 × 200 px (13,207 triangles, cap 20k).
        // The small vent mouths and thorn bushes stay below 1,500 triangles apiece.
        void Scatter(string art, ReadOnlySpan<(float X, float Z, float Width, float Height, float Yaw)> sites)
        {
            if (models.BattleProp(art) is not { } model) return;
            var places = new List<Transform3D>(sites.Length);
            foreach (var (x, z, width, height, yaw) in sites)
            {
                var foot = new Vector3(x, -Mathf.Max(.07f, height * .05f), z);
                places.Add(TownWoodland.Place(model, foot, width, height, yaw));
            }

            TownWoodland.Plant(land, model, places);
        }

        if (townType == TownIds.Stronghold)
        {
            // A high bluff to the west falls away into an open saddle.
            Scatter("obstacle_fortress_mesa", [(-198, -331, 81, 50, -.34f)]);
            Scatter("obstacle_sandstone_wave",
            [
                (-97, -404, 77, 32, .21f), (53, -394, 65, 19, 2.82f), (-106, -73, 35, 15, 1.07f),
                (144, -176, 35, 15, -.7f),
            ]);
            Scatter("obstacle_ochre_hoodoos",
            [
                (-172, -226, 23, 24, -.37f), (-161, -243, 14, 15, 1.74f), (-80, -28, 11, 9, .61f),
                (125, -118, 18, 17, .8f),
            ]);
            Scatter("obstacle_sandstone_steps",
            [
                (73, 1, 18, 8, -.38f), (67, 11, 12, 5, .5f), (-127, -132, 21, 6, 1.36f), (-67, 5, 16, 4, .53f),
                (-57, 18, 9, 3, -.64f), (-33, -399, 41, 11, 2.7f), (98, -59, 15, 5, 1.8f), (-68, 23, 15, 4, 1.32f),
                (-49, 40, 10, 2.2f, .51f), (39, 42, 11, 2.3f, -.24f),
            ]);
            // The buried columns stand apart from the pole-and-hide dwellings.
            Scatter("dryland_pillars", [(-91, -64, 15, 8, .71f)]);
            Scatter("obstacle_desert_sage",
            [
                (64, 15, 10, 4, -.5f), (60, 25, 6, 3, .1f), (-101, -81, 7, 4, .8f), (-63, 3, 6, 3, 4),
                (-54, 25, 5, 3, 1.2f), (84, -33, 7, 4, .8f), (-62, 11, 8, 4, .54f), (56, 31, 7, 3, .2f),
                (-44, 41, 5, 2, .61f), (32, 43, 6, 2.2f, .86f), (47, 39, 5, 1.9f, -1.4f),
            ]);
            Scatter("obstacle_yucca_bells",
            [
                (-56, 16, 4, 6, .46f), (-73, -20, 5, 7, 2), (67, 9, 5, 6, 1), (-64, 16, 5, 6, -.73f),
                (58, 27, 4, 4, .3f), (43, 41, 3, 3, .43f), (-49, 34, 4, 3.8f, .4f),
            ]);
            Scatter("dryland_plum",
            [
                (-41, 14, 4, 3, .31f), (-69, -13, 5, 4, 2), (-91, -67, 6, 4, 1), (-127, -158, 6, 5, 4),
                (62, 20, 5, 3, 2), (26, 44, 5, 1.8f, .11f), (37, 46, 5, 2, 1.04f), (16, 49, 6, 2, .31f),
            ]);
            return;
        }

        // Keep the two bends of town_ground's glowing channel exposed.
        // Tall blades stand on the far bank. Scattered clinker overlaps the edge of the lava.
        Scatter("obstacle_basalt_fangs",
        [
            (-238, -359, 54, 60, -.56f), (-104, -71, 31, 21, 2.42f), (-49, -410, 47, 25, 1.24f),
            (86, -13, 22, 16, -.6f),
        ]);
        Scatter("obstacle_basalt_pipes",
        [
            (-142, -168, 23, 23, .91f), (-156, -206, 17, 16, 2), (-36, -398, 24, 14, .32f),
            (-72, 3, 12, 9, 1.7f), (71, 4, 11, 8, 1.74f),
        ]);
        Scatter("tor_caldera",
        [
            (-122, -411, 66, 28, .72f), (21, -402, 58, 19, 2.34f),
        ]);
        Scatter("obstacle_volcanic_teeth",
        [
            (97, -41, 19, 13, -.52f), (83, -15, 12, 6, .18f), (-126, -130, 16, 10, 1.63f),
            (-89, -59, 8, 6, 2.36f), (-64, 9, 10, 7, -.72f),
        ]);
        Scatter("regional_lava_flow",
        [
            (-99, -64, 17, 4, -.31f), (-83, -374, 37, 5, 1.36f),
        ]);
        Scatter("obstacle_obsidian_scree",
        [
            (63, 20, 14, 4, -.4f), (59, 28, 8, 2, -.65f), (-40, 34, 11, 3, .5f), (-117, -123, 13, 3, .2f),
            (-113, -104, 12, 2, 2), (-76, -17, 8, 3, -.82f), (-68, -3, 8, 2, 1.74f), (-66, 12, 8, 2, 2),
            (-58, 21, 6, 2, .79f), (-66, 23, 10, 3, -.98f), (56, 31, 6, 2, .48f), (-39, 44, 12, 2, -.53f),
            (-29, 45, 6, 1.6f, .41f), (45, 39, 12, 2.8f, -1.4f),
        ]);
        Scatter("cinder_vent",
        [
            (-103, -90, 10, 5, 1), (-76, -31, 6, 3, 2.61f), (-64, 3, 7, 4, .52f), (-138, -183, 11, 6, 1.2f),
            (60, 26, 6, 4, .32f), (-58, 29, 6, 4, .88f), (-43, 41, 6, 2.4f, .75f), (38, 40, 6, 2.2f, -1),
        ]);
        Scatter("wild_lava_skylight",
        [
            (-63, 2, 6, 3, .9f), (-56, 19, 5, 2, 2), (64, 15, 5, 2, 1), (-35, 41, 6, 1.5f, -.69f),
            (43, 45, 5, 1.2f, .3f),
        ]);
    }
}
