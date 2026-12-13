using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Effects;
using EternalWars.Godot.Shared.Towns;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The town screen's 3D scene (ADR-452, ADR-297): behind the town screen's bars, in place of the map while it is open, with the fade into the hero
/// shot (TOWN-23, ADR-306) and the budget log's names for it (ADR-308).
/// </summary>
internal sealed class TownComposer(GameParts parts)
{
    public void Build(DirectionalLight3D sun)
    {
        var game = parts.Game!;
        var hud = parts.Hud;
        var town = new TownScene3D { Name = "TownScene" };
        game.AddChild(town);
        town.Bind(parts.Session);
        town.Speed = () => parts.Context?.Speeds.OwnHeroes ?? AnimationSpeed.Normal; // the construction scene's speed (ADR-090, ADR-304)
        town.Graphics = GraphicsLevel.Of(parts.Interface.Graphics); // the layout's occlusion and bloom by the graphics level (ADR-530)
        var memory = MemoryPolicies.Of(parts.Interface); // the layouts kept, by the memory setting on this machine as the game begins (ADR-558)
        town.Memory = memory;
        GD.Print(memory.Describe(MemoryUses.TownLayouts));
        hud.TownScreen.Scene = town;
        hud.TownScreen.Hovered += (name, state) => parts.Hud.StatusBar.ShowSubject(name, state);
        parts.Screens.ShowTown(town, parts.World, parts.Camera, sun);
        var arrival = new TownArrival(); // the fade into the hero shot, the layout loaded ahead (TOWN-23, ADR-306)
        game.AddChild(arrival);
        arrival.Bind(parts.Session, parts.Context, town, parts.World.PathPreview);
        parts.Budget.Showing = () => GodotObject.IsInstanceValid(town) && town.IsOpen ? town.LoadedType : parts.BattleShown(); // the budget log names the town scene (ADR-308)
        parts.Budget.OpenTime = () => GodotObject.IsInstanceValid(town) && town.IsOpen ? town.LastOpenMilliseconds : null; // and its opening time (ADR-306)
    }
}
