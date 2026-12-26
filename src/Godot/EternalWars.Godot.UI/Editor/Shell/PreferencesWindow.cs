using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.UI.Editor.Help;
using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>The user's <see cref="EditorPreferences"/> in the <see cref="EditorSettingsFile"/>.</summary>
public static class PreferencesStore
{
    private const string Section = "preferences";

    /// <summary>The preferences kept in <paramref name="settings"/>, each inside its range; a new installation's where none is kept.</summary>
    public static EditorPreferences Read(EditorSettingsFile settings)
    {
        var defaults = new EditorPreferences();
        var legacy = EditorPreferences.FromLegacyTextureSize(settings.Get(Section, "model_textures", defaults.ModelTextures).AsInt32());
        return new EditorPreferences
        {
            UiScalePercent = settings.Get(Section, "ui_scale", defaults.UiScalePercent).AsInt32(),
            HighContrast = settings.Get(Section, "high_contrast", defaults.HighContrast).AsBool(),
            AutosaveMinutes = settings.Get(Section, "autosave_minutes", defaults.AutosaveMinutes).AsInt32(),
            CameraPanSpeed = settings.Get(Section, "camera_pan_speed", defaults.CameraPanSpeed).AsInt32(),
            CameraRotateSpeed = settings.Get(Section, "camera_rotate_speed", defaults.CameraRotateSpeed).AsInt32(),
            CameraZoomSpeed = settings.Get(Section, "camera_zoom_speed", defaults.CameraZoomSpeed).AsInt32(),
            DefaultMapSize = settings.Get(Section, "default_map_size", defaults.DefaultMapSize).AsInt32(),
            GamePath = settings.Get(Section, "game_path", defaults.GamePath).AsString(),
            Graphics = (GraphicsQuality)settings.Get(Section, "graphics", (int)legacy).AsInt32(),
        }.Normalized();
    }

    public static void Write(EditorSettingsFile settings, EditorPreferences preferences)
    {
        settings.Set(Section, "ui_scale", preferences.UiScalePercent);
        settings.Set(Section, "high_contrast", preferences.HighContrast);
        settings.Set(Section, "autosave_minutes", preferences.AutosaveMinutes);
        settings.Set(Section, "camera_pan_speed", preferences.CameraPanSpeed);
        settings.Set(Section, "camera_rotate_speed", preferences.CameraRotateSpeed);
        settings.Set(Section, "camera_zoom_speed", preferences.CameraZoomSpeed);
        settings.Set(Section, "default_map_size", preferences.DefaultMapSize);
        settings.Set(Section, "game_path", preferences.GamePath);
        settings.Set(Section, "graphics", (int)preferences.Graphics);
    }
}

/// <summary>
/// The Preferences window (EDIT-1, ADR-250), a box over the whole editor. The General tab: the UI's scale and contrast (ADR-277), the autosave interval, the
/// camera's speeds, a new map's size, the game the Test starts (ADR-267) and the graphics budget (ADR-750); the Shortcuts tab: every command's key (ADR-275,
/// <see cref="ShortcutEditor"/>). "OK" hands the preferences and the keys to the app, which keeps and applies them, and cannot while two
/// commands share a key; "Defaults" puts a new installation's values into the tab shown; "Cancel" or Escape closes the window with
/// nothing changed.
/// </summary>
public partial class PreferencesWindow : Control
{
    private readonly OptionButton _scale = new();
    private Window? _window;
    private int _preferredUiScale = InterfaceSettings.MinUiScale;
    private readonly CheckBox _contrast = new() { Text = Texts.Key("editor.preferences.high-contrast"),
        TooltipText = Texts.Key("editor.preferences.high-contrast-tip") };
    private readonly SpinBox _autosave = Spin(EditorPreferences.MinAutosaveMinutes, EditorPreferences.MaxAutosaveMinutes);
    private readonly SpinBox _pan = Spin(EditorPreferences.MinPanSpeed, EditorPreferences.MaxPanSpeed);
    private readonly SpinBox _rotate = Spin(EditorPreferences.MinRotateSpeed, EditorPreferences.MaxRotateSpeed);
    private readonly SpinBox _zoom = Spin(EditorPreferences.MinZoomSpeed, EditorPreferences.MaxZoomSpeed);
    private readonly SpinBox _mapSize = Spin(EditorPreferences.MinMapSize, EditorPreferences.MaxMapSize);
    private readonly LineEdit _game = new()
    {
        Name = "GamePath", PlaceholderText = Texts.Key("editor.preferences.game-placeholder"), CustomMinimumSize = UiSizes.Width(320),
        TooltipText = Texts.Key("editor.preferences.game-tip"),
    };

    private readonly OptionButton _graphics = new()
    {
        Name = "GraphicsBudget",
        TooltipText = Texts.Key("editor.model-textures.hint"),
    };

    private readonly ShortcutEditor _shortcuts = new() { Name = "Shortcuts" };
    private readonly TabContainer _tabs = new() { Name = "Tabs" };

    /// <summary>
    /// Shows <paramref name="current"/> and the <paramref name="commands"/>' keys; OK hands <paramref name="apply"/> the chosen preferences
    /// and every command's chosen key by id.
    /// </summary>
    public void Bind(EditorPreferences current, CommandRegistry commands, Action<EditorPreferences, IReadOnlyDictionary<string, KeyChord?>> apply)
    {
        var rows = EditorOverlay.Build(this);
        rows.AddChild(new Label { Text = Texts.Key("editor.preferences.title"), HorizontalAlignment = HorizontalAlignment.Center });
        rows.AddChild(_tabs);
        var grid = new GridContainer { Name = "General", Columns = 2 }.Tag("Preferences"); // F1 (ADR-276): not the map settings' General
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Section);
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Row);
        _tabs.AddChild(grid);
        _tabs.SetTabTitle(grid.GetIndex(), Texts.Key("editor.preferences.general"));
        _tabs.AddChild(_shortcuts.Tag("Shortcuts"));
        _tabs.SetTabTitle(_shortcuts.GetIndex(), Texts.Key("editor.preferences.shortcuts"));
        _tabs.TabChanged += tab =>
        {
            _shortcuts.StopWaiting();
            if (tab == _shortcuts.GetIndex())
            {
                _shortcuts.FocusFilter();
            }
        };
        _shortcuts.Bind([.. commands.All.Select(c => (c.Id, c.Name))], commands.Defaults, commands.Shortcuts);
        _graphics.AddItem(Texts.Line("editor.model-textures.high"), (int)GraphicsQuality.High);
        _graphics.AddItem(Texts.Line("editor.model-textures.medium"), (int)GraphicsQuality.Medium);

        Row(grid, Texts.Line("editor.preferences.ui-scale"), _scale);
        Row(grid, Texts.Line("editor.preferences.contrast"), _contrast);
        Row(grid, Texts.Line("editor.preferences.autosave"), _autosave);
        Row(grid, Texts.Line("editor.preferences.move-speed"), _pan);
        Row(grid, Texts.Line("editor.preferences.turn-speed"), _rotate);
        Row(grid, Texts.Line("editor.preferences.zoom-speed", ("least", EditorPreferences.MinZoomSpeed), ("most", EditorPreferences.MaxZoomSpeed)), _zoom);
        Row(grid, Texts.Line("editor.preferences.map-size"), _mapSize);
        Row(grid, Texts.Line("editor.preferences.game"), _game);
        Row(grid, Texts.Line("editor.preferences.model-textures"), _graphics);
        Show(current);
        _window = GetWindow();
        _window.SizeChanged += OnWindowSizeChanged;
        _scale.ItemSelected += _ => _preferredUiScale = _scale.GetSelectedId();

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        rows.AddChild(buttons);
        var ok = Button(buttons, Texts.Line("common.ok"), () =>
        {
            var chosen = Chosen();
            var keys = new Dictionary<string, KeyChord?>(_shortcuts.Bindings);
            if (_shortcuts.Conflicts.Count == 0 && EditorOverlay.Close(this))
            {
                apply(chosen, keys);
            }
        });
        ok.CallDeferred(Control.MethodName.GrabFocus);
        void Allow()
        {
            ok.Disabled = _shortcuts.Conflicts.Count > 0;
            ok.TooltipText = ok.Disabled ? Texts.Key("editor.preferences.shared-key") : "";
        }

        _shortcuts.Changed += Allow;
        Allow();
        Button(buttons, Texts.Line("editor.preferences.defaults"), () =>
        {
            if (_tabs.CurrentTab == _shortcuts.GetIndex())
            {
                _shortcuts.ShowDefaults();
            }
            else
            {
                Show(new EditorPreferences());
            }
        }).TooltipText = Texts.Key("editor.preferences.defaults-tip");
        Button(buttons, Texts.Line("common.cancel"), () => EditorOverlay.Close(this));
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape } && !_shortcuts.IsWaiting) // Escape then stops waiting for a key
        {
            GetViewport()?.SetInputAsHandled();
            EditorOverlay.Close(this);
        }
    }

    public override void _ExitTree()
    {
        if (_window is not null && GodotObject.IsInstanceValid(_window))
        {
            _window.SizeChanged -= OnWindowSizeChanged;
        }
    }

    private void Show(EditorPreferences preferences)
    {
        _preferredUiScale = InterfaceSettings.NormalizeUiScale(preferences.UiScalePercent);
        RefreshUiScales(GetWindow().Size.Y);
        _contrast.ButtonPressed = preferences.HighContrast;
        _autosave.Value = preferences.AutosaveMinutes;
        _pan.Value = preferences.CameraPanSpeed;
        _rotate.Value = preferences.CameraRotateSpeed;
        _zoom.Value = preferences.CameraZoomSpeed;
        _mapSize.Value = preferences.DefaultMapSize;
        _game.Text = preferences.GamePath;
        _graphics.Select(_graphics.GetItemIndex((int)preferences.Graphics));
    }

    private void OnWindowSizeChanged() => RefreshUiScales(_window?.Size.Y ?? InterfaceSettings.MinWindowHeight);

    private void RefreshUiScales(int height)
    {
        var scales = InterfaceSettings.UiScalesForHeight(height);
        _scale.Clear();
        foreach (var scale in scales)
        {
            _scale.AddItem($"{scale} %", scale);
        }

        var effective = InterfaceSettings.EffectiveUiScale(_preferredUiScale, height);
        _scale.Select(_scale.GetItemIndex(effective));
    }

    private EditorPreferences Chosen()
    {
        foreach (var spin in new[] { _autosave, _pan, _rotate, _zoom, _mapSize })
        {
            spin.Apply(); // a number typed but not yet entered counts
        }

        return new EditorPreferences
        {
            UiScalePercent = _preferredUiScale,
            HighContrast = _contrast.ButtonPressed,
            AutosaveMinutes = (int)_autosave.Value,
            CameraPanSpeed = (int)_pan.Value,
            CameraRotateSpeed = (int)_rotate.Value,
            CameraZoomSpeed = (int)_zoom.Value,
            DefaultMapSize = (int)_mapSize.Value,
            GamePath = _game.Text,
            Graphics = (GraphicsQuality)_graphics.GetSelectedId(),
        }.Normalized();
    }

    private static SpinBox Spin(int min, int max) => new() { MinValue = min, MaxValue = max, Rounded = true, CustomMinimumSize = UiSizes.Width(UiSizes.NumberFieldWidth) };

    private static void Row(GridContainer grid, string label, Control field)
    {
        grid.AddChild(new Label { Text = label });
        grid.AddChild(field);
    }

    private static Button Button(Container parent, string text, Action pressed)
    {
        var button = new Button { Text = text, CustomMinimumSize = UiSizes.Width(UiSizes.DialogButtonWidth) };
        button.Pressed += pressed;
        parent.AddChild(button);
        return button;
    }
}
