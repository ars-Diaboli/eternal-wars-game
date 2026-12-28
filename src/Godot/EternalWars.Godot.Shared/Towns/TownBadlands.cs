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

        // Existing scenery, batched without shadows. Positions are metres at the foot, yaw in radians.
        // At 1440p the 24 m mesa covers about 400 × 200 px (13,207 triangles, cap 20k).
        // The small vent mouths and thorn bushes stay below 1,500 triangles apiece.
        void Scatter(string art, ReadOnlySpan<(float X, float Z, float Width, float Height, float Yaw)> sites)
        {
            if (models.BattleProp(art) is not { } model) return;
            var places = new List<Transform3D>(sites.Length);
            foreach (var (x, z, width, height, yaw) in sites)
            {
                var foot = new Vector3(x, -Mathf.Max(.04f, height * .047f), z);
                places.Add(TownWoodland.Place(model, foot, width, height, yaw));
            }

            TownWoodland.Plant(land, model, places);
        }

        if (townType == TownIds.Stronghold)
        {
            // 63,852 source triangles. A high bluff to the west falls away into an open saddle.
            Scatter("obstacle_fortress_mesa", [(-39, -43, 24, 13, -.34f)]);
            Scatter("obstacle_sandstone_wave",
            [
                (-19, -50, 23, 8, .21f), (8, -49, 18, 5, 2.82f), (-40, -8, 15, 7, 1.07f),
            ]);
            Scatter("obstacle_ochre_hoodoos",
            [
                (-34, -26, 10, 10, -.37f), (-43, -30, 7, 6, 1.74f), (-32, -4, 6, 5, .61f),
            ]);
            Scatter("obstacle_sandstone_steps",
            [
                (-30, -22, 9, 3, 1.36f), (-32, 2, 8, 2, .53f),
                (-26, 9, 5, 1.4f, -.64f), (-6, -43, 13, 3, 2.7f),
            ]);
            // The buried columns stand apart from the pole-and-hide dwellings.
            Scatter("dryland_pillars", [(-31, -10, 7, 4, .71f)]);
            Scatter("obstacle_desert_sage",
            [
                (-28, -24, 4, 2.2f, .8f), (-29, 1, 3, 1.7f, 4), (-24, 10, 2.7f, 1.6f, 1.2f),
            ]);
            Scatter("obstacle_yucca_bells", [(-28, 6, 2, 3, .46f), (-29, -7, 2.4f, 4, 2)]);
            Scatter("dryland_plum",
            [
                (-23, 9, 2, 1.4f, .31f), (-29, -4, 2.6f, 2, 2), (-28, -11, 3, 2, 1),
                (-24, -23, 2.7f, 2.2f, 4),
            ]);
            return;
        }

        // 58,761 source triangles. Keep the two bends of town_ground's glowing channel exposed.
        // Tall blades stand on the far bank. Scattered clinker overlaps the edge of the lava.
        Scatter("obstacle_basalt_fangs",
        [
            (-41, -38, 21, 13, -.56f), (-36, -8, 13, 8, 2.42f), (-12, -51, 15, 7, 1.24f),
        ]);
        Scatter("obstacle_basalt_pipes",
        [
            (-34, -24, 8, 8, .91f), (-31, -31, 6, 5, 2), (-8, -47, 7, 5, .32f),
            (-32, 1, 6, 4, 1.7f),
        ]);
        Scatter("tor_caldera", [(-28, -54, 18, 8, .72f), (7, -50, 15, 5, 2.34f)]);
        Scatter("obstacle_volcanic_teeth",
        [
            (-34, -17, 7, 4, 1.63f), (-22, -9, 4, 3, 2.36f), (-24, 4, 5, 3.6f, -.72f),
        ]);
        Scatter("regional_lava_flow", [(-31, -12, 8, 1.8f, -.31f), (-23, -44, 11, 2, 1.36f)]);
        Scatter("obstacle_obsidian_scree",
        [
            (-26, -20, 5, 1.3f, .2f), (-31, -16, 5, 1, 2), (-28, -5, 4, 1.3f, -.82f),
            (-24, 0, 4, 1, 1.74f), (-27, 8, 4, 1.2f, 2), (-26, 13, 3, .93f, .79f),
        ]);
        Scatter("cinder_vent",
        [
            (-24, -21, 4, 2.5f, 1), (-22, -5, 3, 1.8f, 2.61f), (-25, 6, 3.6f, 2, .52f),
            (-29, -29, 4, 3, 1.2f),
        ]);
        Scatter("wild_lava_skylight", [(-22, 2, 3, 1.4f, .9f), (-24, 11, 2.4f, 1.1f, 2)]);
    }
}
