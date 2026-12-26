using EternalWars.Core.Data.Settings;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Effects;
using EternalWars.Godot.UI;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// The game's settings (ADR-452): the speeds (ADR-090), the interface (tooltips, the window mode, the UI scale, the fog and the grids) and the
/// layout (ADR-156), loaded from the settings file, changed in the F10 menu, in the battle's combat settings (ADR-314) or by Alt+Enter, applied at
/// once and kept.
/// </summary>
internal sealed class SettingsComposer(GameParts parts, HudComposer hud)
{
    /// <summary>The volumes changed in the menu (the audio composer applies them).</summary>
    public event Action? AudioChanged;

    /// <summary>The settings file: the launch argument's, else the user folder's.</summary>
    public static string SettingsPath =>
        LaunchArguments.SettingsPath ?? Path.Combine(ProjectSettings.GlobalizePath("user://"),
            OS.IsDebugBuild() ? "settings.debug.json" : SettingsFile.FileName);

    /// <summary>
    /// The looks of the icons drawn both ways and of the cursors (ADR-421). The cursors change at once; screens built before keep the icons they
    /// have until they are built again.
    /// </summary>
    public static void ApplyIconStyles(InterfaceSettings settings)
    {
        IconLibrary.Icons = settings.Icons;
        IconLibrary.Cursors = settings.Cursors;
    }

    /// <summary>Loads the settings into the menu and applies them; the information window goes on the app's node here.</summary>
    public void Load()
    {
        var menu = parts.Menu;
        menu.ApplyRequested += SavePreferences;
        menu.Opened += parts.Info.Close;

        // The speed settings (ADR-090, UI-1) live in the settings file, not in the game.
        parts.SettingsPath = SettingsPath;
        parts.Speeds = SettingsFile.Load(parts.SettingsPath);
        menu.ShowSpeeds(parts.Speeds);
        menu.SpeedsChanged += ChangeSpeeds;

        // "Detailed tooltips" (ADR-154): the information windows' formulas and numbers, kept with the speeds.
        parts.Interface = SettingsFile.LoadInterface(parts.SettingsPath);
        parts.Budget.Graphics = parts.Interface.Graphics;
        Engine.MaxFps = parts.Interface.EffectiveFpsLimit(OS.IsDebugBuild());
        WindowModes.Apply(parts.Interface.Window, parts.Root.GetWindow()); // the window mode (ADR-186), at start and whenever it changes
        GraphicsLevels.ApplyToRenderer(parts.Root.GetViewport(), GraphicsLevel.Of(parts.Interface.Graphics), parts.Interface.SceneryLod); // the graphics levels (ADR-530, ADR-673), too
        ApplyUiScale();
        EternalWars.Godot.UI.Widgets.BevelFrame.Opacity = parts.Interface.PanelOpacityPercent / 100f; // the HUD's panels (ADR-310)
        // A smaller window may need a smaller scale. Setting the factor fires the signal once more; the size is the same, so is the factor.
        parts.Root.GetWindow().SizeChanged += OnWindowSizeChanged;
        parts.Root.AddChild(parts.Info);
        parts.Info.Detailed = parts.Interface.DetailedTooltips;
        ScreenMotion.Mode = parts.Interface.Transitions;
        var window = parts.Root.GetWindow();
        menu.ShowInterface(parts.Interface, window.Size.Y, window.ContentScaleFactor);
        menu.InterfaceChanged += ChangeInterface;

        // The volumes (ADR-486): applied at once, kept with the other settings.
        parts.AudioSettings = SettingsFile.LoadAudio(parts.SettingsPath, AudioSettings.Default with { Muted = OS.IsDebugBuild() });
        menu.ShowAudio(parts.AudioSettings);
        menu.AudioChanged += audio =>
        {
            parts.AudioSettings = audio;
            AudioChanged?.Invoke();
            KeepSettings();
        };

        // The layout (ADR-156): applied at once to the map's HUD and the battle's, kept with the other settings.
        parts.Layout = SettingsFile.LoadLayout(parts.SettingsPath);
        menu.ShowLayout(parts.Layout);
        menu.LayoutChanged += layout =>
        {
            parts.Layout = layout;
            if (GodotObject.IsInstanceValid(parts.Hud))
            {
                parts.Hud.ApplyLayout(layout);
            }

            if (GodotObject.IsInstanceValid(parts.BattleHud))
            {
                parts.BattleHud.Layout = layout;
            }

            hud.PlaceCheats();
            KeepSettings();
        };
    }

    public void KeepSettings()
    {
        // Changes preview immediately. Apply or leaving the menu saves the preview.
        if (!parts.Menu.Visible)
        {
            SavePreferences();
        }
    }

    private void SavePreferences()
    {
        try
        {
            SettingsFile.Save(parts.SettingsPath, parts.Speeds, parts.Interface, parts.Layout, parts.AudioSettings);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            parts.Menu.SetMessage(Texts.Line("game.settings.not-kept", ("error", e.Message)));
        }
    }

    /// <summary>The speed settings changed, in the menu or the battle's combat settings: applied at once and kept.</summary>
    public void ChangeSpeeds(SpeedSettings speeds)
    {
        parts.Speeds = speeds;
        ApplySpeeds();
        parts.Menu.ShowSpeeds(speeds);
        ShowCombatSettings();
        KeepSettings();
    }

    /// <summary>The views' speeds: the settings' while playing; the replay viewer plays every hero and battle at its own speed (ADR-164).</summary>
    public void ApplySpeeds()
    {
        if (parts.Context is not null)
        {
            var replaySpeed = parts.ReplaySpeed;
            parts.Context.Speeds = parts.Playing ? parts.Speeds : new SpeedSettings(replaySpeed, replaySpeed, ShowComputerHeroes: true, replaySpeed);
            parts.Battle.Speed = parts.Context.Speeds.Battle;
        }
    }

    /// <summary>The battle's combat settings window (ADR-314) shows the battle's speed, grid and reach as they are now.</summary>
    public void ShowCombatSettings()
    {
        if (GodotObject.IsInstanceValid(parts.BattleHud))
        {
            parts.BattleHud.CombatSettings.Options.ShowSettings(parts.Speeds.Battle, parts.Interface.BattleGrid, parts.Interface.BattleReach);
        }
    }

    /// <summary>The interface settings changed, in the menu, the battle's combat settings or by Alt+Enter: applied at once and kept.</summary>
    public void ChangeInterface(InterfaceSettings settings)
    {
        var memoryChanged = settings.Normalized() is var now && parts.Interface.Normalized() is var before
            && (now.Memory != before.Memory || now.Graphics != before.Graphics);
        if (settings.Normalized().Language != parts.Interface.Normalized().Language)
        {
            TextTranslation.Use(settings.Normalized().Language, parts.Root.GetTree()); // the open screens' keyed texts redraw (ADR-496)
        }

        if (settings.FpsLimit != parts.Interface.FpsLimit)
        {
            Engine.MaxFps = settings.EffectiveFpsLimit(OS.IsDebugBuild());
        }

        parts.Interface = settings;
        parts.Budget.Graphics = settings.Graphics;
        ScreenMotion.Mode = settings.Transitions;
        parts.Info.Detailed = settings.DetailedTooltips;
        ApplyIconStyles(settings);
        WindowModes.Apply(settings.Window, parts.Root.GetWindow());
        ApplyUiScale();
        EternalWars.Godot.UI.Widgets.BevelFrame.Opacity = settings.Normalized().PanelOpacityPercent / 100f; // the HUD's panels (ADR-310)
        if (parts.Context is { } context)
        {
            context.FogLook = settings.Fog;
            context.MapEdge = settings.MapEdge;
            context.ShowGrid = settings.ShowGrid;
            context.GroundClutter = settings.GroundClutter;
            context.ShowObjectLabels = settings.ShowObjectLabels;
            parts.Camera.DepthOfField = settings.CinematicDepthOfField;
            context.ShowHints = settings.Hints;
        }

        var graphics = GraphicsLevel.Of(settings.Graphics); // ADR-530: the renderer, the map, the battle and the town scene
        GraphicsLevels.ApplyToRenderer(parts.Root.GetViewport(), graphics, settings.Normalized().SceneryLod);
        if (GodotObject.IsInstanceValid(parts.Atmosphere))
        {
            parts.Atmosphere.Scaling = settings.Scaling;
            parts.Atmosphere.Enabled = settings.Atmosphere; // ADR-488
            parts.Atmosphere.Graphics = graphics;
        }

        if (GodotObject.IsInstanceValid(parts.Hud) && parts.Hud.TownScreen.Scene is { } town && GodotObject.IsInstanceValid(town))
        {
            town.Graphics = graphics;
            if (memoryChanged)
            {
                town.Memory = MemoryPolicies.Of(settings); // the memory setting (ADR-558): fewer kept go at once
            }
        }

        if (GodotObject.IsInstanceValid(parts.Battle))
        {
            parts.Battle.Graphics = graphics;
            parts.Battle.CameraEnvironment = AtmosphereView.BattleEnvironment(settings.Atmosphere, graphics);
            parts.Battle.ShowGrid = settings.BattleGrid;
            parts.Battle.ShowReach = settings.BattleReach;
        }

        var window = parts.Root.GetWindow();
        parts.Menu.ShowInterface(settings, window.Size.Y, window.ContentScaleFactor);
        ShowCombatSettings();
        KeepSettings();
    }

    /// <summary>Alt+Enter: the other window mode, shown in the menu too.</summary>
    public void ToggleWindowMode()
    {
        ChangeInterface(parts.Interface.WithWindowToggled());
        var window = parts.Root.GetWindow();
        parts.Menu.ShowInterface(parts.Interface, window.Size.Y, window.ContentScaleFactor);
    }

    /// <summary>
    /// The UI scale (ADR-309, ADR-672), like the map editor's: the screens' 2D parts drawn larger, the 3D views at the window's own pixels; lowered on a
    /// small window so the HUD still fits (<see cref="InterfaceSettings.ScaleFor"/>).
    /// </summary>
    private void ApplyUiScale()
    {
        var window = parts.Root.GetWindow();
        window.ContentScaleFactor = parts.Interface.ScaleFor(window.Size.X, window.Size.Y);
    }

    private void OnWindowSizeChanged()
    {
        ApplyUiScale();
        var window = parts.Root.GetWindow();
        parts.Menu.RefreshUiScales(window.Size.Y, window.ContentScaleFactor);
    }
}
