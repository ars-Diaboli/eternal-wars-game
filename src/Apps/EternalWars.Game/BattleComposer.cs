using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Battle;
using EternalWars.Godot.UI.Battle;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The battle scene (ADR-452): the 3D battle view with its seats (ADR-195, ADR-452), the battle's HUD with its combat settings (ADR-314), the
/// battle's input and the auto combat question (ADR-090). It replaces the adventure map and its HUD while it is open.
/// </summary>
internal sealed class BattleComposer(GameParts parts, SettingsComposer settings)
{
    public void Build(GameDirector director)
    {
        var game = parts.Game!;
        var session = parts.Session;

        // A LAN game shows only the battles of this computer's players, each commanding its own side (ADR-195). On one computer the others' battles
        // are shown where the map's viewer sees them (ADR-760).
        var battle = parts.Battle = new BattleView3D
        {
            Graphics = GraphicsLevel.Of(parts.Interface.Graphics),
            Watching = parts.Watching || (parts.ProbeBattleViews && parts.Host is null && parts.Client is null),
            PlaysHere = parts.Host is null && parts.Client is null ? null : p => !director.PlaysElsewhere(p),
            Viewer = () => parts.Context.Viewer,
            ShowGrid = parts.Interface.BattleGrid, ShowReach = parts.Interface.BattleReach, // the combat settings (ADR-314)
        };
        game.AddChild(battle);
        battle.Bind(session);
        battle.ShadowDepthChanged += parts.Atmosphere.SetBattleDepth;
        battle.Opened += parts.Info.Close;
        battle.Closed += parts.Info.Close;

        var layer = new CanvasLayer { Name = "BattleHud", Layer = 2 };
        game.AddChild(layer);
        var hud = parts.BattleHud = new BattleHud();
        layer.AddChild(hud);
        hud.Bind(session, battle);
        hud.Layout = parts.Layout;
        hud.BottomReserve = parts.Playing ? 0 : ReplayControlBar.ReservedHeight;
        hud.MenuRequested += parts.Menu.Toggle; // the action grid's Menu (ADR-314)
        settings.ShowCombatSettings();
        hud.CombatSettings.Options.SpeedChanged += speed => settings.ChangeSpeeds(parts.Speeds with { Battle = speed });
        hud.CombatSettings.Options.FieldChanged += (grid, reach) =>
            settings.ChangeInterface(parts.Interface with { BattleGrid = grid, BattleReach = reach });
        parts.BattleInput = new BattleInputController(session, battle, hud, parts.Info);

        // Auto combat (ADR-090) asks above the battle scene and above the map (a battle still choosing its width); not in the replay viewer.
        if (parts.Playing)
        {
            var autoLayer = new CanvasLayer { Name = "AutoCombat", Layer = 4 };
            game.AddChild(autoLayer);
            parts.AutoCombat = new AutoCombatPanel();
            autoLayer.AddChild(parts.AutoCombat);
            parts.AutoCombat.Bind(session, battle, parts.Context.AfterPlayback);
        }
        else
        {
            parts.AutoCombat = null;
        }

        parts.Screens.ShowBattle(battle, parts.AutoCombat, parts.World, parts.Camera, parts.Chat, hud); // in place of the map while it is open
    }
}
