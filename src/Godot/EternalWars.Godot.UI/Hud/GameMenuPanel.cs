using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Battle;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The game menu, in category tabs. "Save and load" (ADR-058): the saves in a folder, newest first, a name field and Save / Load / Delete. Works on
/// the adventure map and in battle, because a save is the game's command log; saving under an existing name replaces that save. "Settings":
/// map travel speeds, detailed tooltips (ADR-154), fog, grid, atmosphere (ADR-488) and window mode (ADR-186).
/// "Battle": the current player's auto combat command and local battle display (ADR-684). "Sound" (ADR-486): the volumes of the
/// whole, the music, the effects, the ambience and the screens, and a mute. "Layout" (ADR-156): the initiative bar's edge and whether the
/// adventure map's HUD is mirrored (ADR-309). The app lists the saves, answers the events and keeps the settings in the settings file; the panel only shows and asks.
/// </summary>
public partial class GameMenuPanel : CenterContainer
{
    private readonly RecordList _list = new() { CustomMinimumSize = UiSizes.Size(560, 150) };
    private readonly RecordPreview _preview = new() { CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };
    private readonly LineEdit _name = new() { PlaceholderText = Texts.Key("game-menu.save-name"), CustomMinimumSize = UiSizes.Width(300) };
    private readonly Label _message = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.MessageWidth) };
    private readonly Button _save = new Button { Text = Texts.Key("game-menu.save") }.WithIcon(UiIcon.Save, keepText: true);
    private readonly Button _load = new Button { Text = Texts.Key("game-menu.load") }.WithIcon(UiIcon.Load, keepText: true);
    private readonly Button _delete = new Button { Text = Texts.Key("game-menu.delete") }.WithIcon(UiIcon.Trash, keepText: true);
    private readonly Button _mainMenu = new() { Text = Texts.Key("game-menu.main-menu"), TooltipText = Texts.Key("game-menu.main-menu.tip"), Visible = false };
    private readonly HBoxContainer _autoCombatRow = new() { Visible = false };
    private readonly Label _autoCombatLabel = new();
    private string? _autoCombatFor;
    private readonly OptionButton _autoCombat = new();
    private readonly OptionButton _ownSpeed = SpeedButton(withHidden: false);
    private readonly OptionButton _computerSpeed = SpeedButton(withHidden: true);
    private readonly CombatOptions _combat = new();
    private SpeedSettings _speeds = SpeedSettings.Default;
    private readonly CheckBox _detailed = new() { Text = Texts.Key("settings.detailed-tooltips") };
    private readonly OptionButton _mapEdge = Choices(Texts.Key("settings.map-edge.cliffs"), Texts.Key("settings.map-edge.frame"));
    private readonly OptionButton _fog = Choices(Texts.Key("settings.fog.dark"), Texts.Key("settings.fog.clouds"), Texts.Key("settings.fog.parchment"));
    private readonly CheckBox _grid = new() { Text = Texts.Key("settings.grid") };
    private readonly CheckBox _labels = new() { Text = Texts.Key("settings.object-labels") };
    private readonly CheckBox _clutter = new() { Text = Texts.Key("settings.clutter") };
    private readonly CheckBox _depthOfField = new()
    {
        Text = Texts.Key("settings.cinematic-focus"),
        TooltipText = Texts.Key("settings.cinematic-focus.tip"),
    };
    private readonly CheckBox _hints = new() { Text = Texts.Key("settings.hints") };
    private readonly CheckBox _atmosphere = new() { Text = Texts.Key("settings.atmosphere") };
    private readonly OptionButton _graphics = WithTooltip(
        Choices(Texts.Key("settings.graphics.high"), Texts.Key("settings.graphics.medium"), Texts.Key("settings.graphics.low")), Texts.Key("settings.graphics.tip"));
    private readonly OptionButton _fpsLimit = WithTooltip(Choices(), Texts.Key("settings.fps-limit.tip"));
    private readonly OptionButton _scaling = WithTooltip(
        Choices(Texts.Key("settings.scaling.auto"), Texts.Key("settings.scaling.fixed"), Texts.Key("settings.scaling.dynamic"),
            Texts.Key("settings.scaling.fsr2")), Texts.Key("settings.scaling.tip"));
    private readonly OptionButton _sceneryLod = WithTooltip(
        Choices(Texts.Key("settings.scenery-lod.high"), Texts.Key("settings.scenery-lod.medium"), Texts.Key("settings.scenery-lod.low")),
        Texts.Key("settings.scenery-lod.tip"));
    private readonly OptionButton _transitions = Choices(
        Texts.Key("settings.transitions.normal"), Texts.Key("settings.transitions.reduced"), Texts.Key("settings.transitions.instant"));
    private readonly OptionButton _memory = WithTooltip(
        Choices(Texts.Key("settings.memory.auto"), Texts.Key("settings.memory.keep-more"), Texts.Key("settings.memory.keep-less")), Texts.Key("settings.memory.tip"));
    private readonly Dictionary<string, (HSlider Slider, Label Value)> _volumes = [];
    private readonly CheckBox _mute = new() { Text = Texts.Key("sound.mute") };
    private AudioSettings _audio = AudioSettings.Default;
    private readonly OptionButton _window = WithTooltip(Choices(Texts.Key("settings.window.windowed"), Texts.Key("settings.window.fullscreen")), Texts.Key("settings.window.tip"));

    // IconStyle order. The inverse finish applies to commands alone (ADR-700).
    private readonly OptionButton _icons = WithTooltip(Choices(Texts.Key("settings.style.aluminium"), Texts.Key("settings.style.coloured"), Texts.Key("settings.style.beige")),
        Texts.Key("settings.reopen.tip"));
    private readonly OptionButton _cursors = Choices(Texts.Key("settings.style.aluminium"), Texts.Key("settings.style.coloured"));
    private InterfaceSettings _interface = InterfaceSettings.Default;
    private readonly TabContainer _tabs = new() { CustomMinimumSize = UiSizes.Size(816, 390), UseHiddenTabsForMinSize = false }; // the same size on every tab
    private readonly OptionButton _initiativeBar = Choices(Texts.Key("layout.initiative-bar.top"), Texts.Key("layout.initiative-bar.bottom"));
    private readonly OptionButton _mirrored = Choices(Texts.Key("layout.adventure-map.normal"), Texts.Key("layout.adventure-map.mirrored"));
    private LayoutSettings _layout = LayoutSettings.Default;
    private readonly OptionButton _uiScale = new();
    private readonly OptionButton _panelOpacity = Choices([.. InterfaceSettings.PanelOpacities.Select(o => $"{o} %")]);
    private readonly SettingsPreview _layoutPreview = new();
    private readonly SettingsPreview _graphicsPreview = new();
    private readonly Label _layoutPreviewDetails = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _graphicsPreviewDetails = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly OptionButton _language = new() { CustomMinimumSize = UiSizes.Width(200), TooltipText = Texts.Key("settings.reopen.tip") };
    private IReadOnlyList<(string Language, string Name)> _languages = [];
    private Func<IReadOnlyList<SaveItem>> _listSaves = null!;
    private Action<string> _deleteSave = null!;
    private bool _canSave;
    private readonly Button _close = new();
    private int _savesTab;
    private int _settingsTab;
    private int _graphicsTab;
    private int _soundTab;
    private int _layoutTab;
    private int _battleTab;
    private float _effectiveUiScale = 1f;
    private Action? _returnFromPreferences;

    /// <summary>The player asked to save under this name.</summary>
    public event Action<string>? SaveRequested;

    /// <summary>The player asked to load this file.</summary>
    public event Action<string>? LoadRequested;

    /// <summary>The menu was opened (the app shows the current player's settings).</summary>
    public event Action? Opened;

    /// <summary>The player picked an auto combat setting: 0 off, 1 ask before each battle, 2 always.</summary>
    public event Action<int>? AutoCombatSelected;

    /// <summary>The player changed a speed setting (the app keeps it in the settings file and applies it).</summary>
    public event Action<SpeedSettings>? SpeedsChanged;

    /// <summary>The player changed the interface settings ("Detailed tooltips", ADR-154); the app keeps them in the settings file.</summary>
    public event Action<InterfaceSettings>? InterfaceChanged;

    /// <summary>The player changed the volumes ("Sound" tab, ADR-486); the app keeps them in the settings file and applies them at once.</summary>
    public event Action<AudioSettings>? AudioChanged;

    /// <summary>The player changed the layout ("Layout" tab, ADR-156); the app keeps it in the settings file and applies it at once.</summary>
    public event Action<LayoutSettings>? LayoutChanged;

    /// <summary>The player asked to leave the game for the main menu (offered only in a game).</summary>
    public event Action? MainMenuRequested;

    /// <summary>Whether there is a running game to save or leave (false on the main menu and the new-game screen).</summary>
    public bool CanSave
    {
        get => _canSave;
        set
        {
            _canSave = value;
            _save.Disabled = !value;
            _name.Editable = value;
            _mainMenu.Visible = value;
        }
    }

    public void Bind(Func<IReadOnlyList<SaveItem>> saves, Action<string> delete)
    {
        _listSaves = saves;
        _deleteSave = delete;
        AnchorRight = 1;
        AnchorBottom = 1;
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;

        var panel = new PanelContainer();
        panel.UseOpaqueBackground();
        AddChild(panel);
        VisibilityChanged += () =>
        {
            if (Visible)
            {
                ScreenMotion.Enter(panel, 0.15, expand: true);
            }
        };
        _tabs.TabChanged += _ =>
        {
            if (Visible && _tabs.GetCurrentTabControl() is { } tab)
            {
                ScreenMotion.Enter(tab, 0.1);
            }
        };
        var outer = new VBoxContainer();
        outer.AddThemeConstantOverride("separation", UiSpacing.Gap);
        panel.AddChild(outer);
        outer.AddChild(LanguageRow());
        outer.AddChild(_tabs);
        var rows = Tab(Texts.Key("game-menu.tab.saves"));
        _savesTab = _tabs.GetTabCount() - 1;
        _tabs.WithTabIcon(_savesTab, UiIcon.Save);
        var settings = Tab(Texts.Key("game-menu.tab.settings"));
        _settingsTab = _tabs.GetTabCount() - 1;
        _tabs.WithTabIcon(_settingsTab, UiIcon.Settings);
        var sound = Tab(Texts.Key("game-menu.tab.sound"));
        _soundTab = _tabs.GetTabCount() - 1;
        var layout = Tab(Texts.Key("game-menu.tab.layout"));
        _layoutTab = _tabs.GetTabCount() - 1;
        var video = Tab(Texts.Key("game-menu.video"));
        _graphicsTab = _tabs.GetTabCount() - 1;
        var battle = Tab(Texts.Key("game-menu.combat"));
        _battleTab = _tabs.GetTabCount() - 1;
        rows.AddChild(_list);
        rows.AddChild(_preview);

        var saveRow = new HBoxContainer();
        saveRow.AddChild(_name);
        saveRow.AddChild(_save);
        rows.AddChild(saveRow);
        var saveActions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        saveActions.AddChild(_preview.Details);
        saveActions.AddChild(_load);
        saveActions.AddChild(_delete);
        rows.AddChild(saveActions);

        // Below the tabs, whichever is shown: the messages and leaving the menu.
        outer.AddChild(_message);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End }; // along the bottom, at the right (ADR-204)
        SetCloseAction(preferences: false);
        _close.Pressed += Close;
        _mainMenu.Pressed += () => MainMenuRequested?.Invoke();
        actions.AddChild(_mainMenu);
        actions.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var reset = new Button { Text = Texts.Key("game-menu.reset"), Disabled = true };
        var apply = new Button { Text = Texts.Key("game-menu.apply"), Disabled = true };
        _tabs.TabChanged += index => reset.Disabled = index == _savesTab;
        reset.Pressed += () =>
        {
            var defaults = InterfaceSettings.Default;
            if (_tabs.CurrentTab == _settingsTab)
            {
                ChangeSpeeds(SpeedSettings.Default with { Battle = _speeds.Battle });
                ChangeInterface(_interface with
                {
                    DetailedTooltips = defaults.DetailedTooltips, Hints = defaults.Hints,
                    Fog = defaults.Fog, MapEdge = defaults.MapEdge, ShowGrid = defaults.ShowGrid, ShowObjectLabels = defaults.ShowObjectLabels,
                });
            }
            else if (_tabs.CurrentTab == _graphicsTab)
            {
                ChangeInterface(_interface with
                {
                    Graphics = defaults.Graphics, SceneryLod = defaults.SceneryLod, Memory = defaults.Memory, Window = defaults.Window, Transitions = defaults.Transitions,
                    Atmosphere = defaults.Atmosphere, GroundClutter = defaults.GroundClutter, CinematicDepthOfField = defaults.CinematicDepthOfField,
                    Icons = defaults.Icons, Cursors = defaults.Cursors, FpsLimit = defaults.FpsLimit, Scaling = defaults.Scaling,
                });
            }
            else if (_tabs.CurrentTab == _battleTab)
            {
                ChangeSpeeds(_speeds with { Battle = SpeedSettings.Default.Battle });
                ChangeInterface(_interface with { BattleGrid = defaults.BattleGrid, BattleReach = defaults.BattleReach });
            }
            else if (_tabs.CurrentTab == _soundTab)
            {
                ShowAudio(AudioSettings.Default);
                ChangeAudio(_audio);
            }
            else if (_tabs.CurrentTab == _layoutTab)
            {
                ShowLayout(LayoutSettings.Default);
                ChangeLayout(_layout);
                ChangeInterface(_interface with { UiScalePercent = defaults.UiScalePercent, PanelOpacityPercent = defaults.PanelOpacityPercent });
            }
        };
        apply.Pressed += ApplyPreferences;
        PreferencesPending += pending => apply.Disabled = !pending;
        actions.AddChild(reset);
        actions.AddChild(apply);
        actions.AddChild(_close);
        outer.AddChild(actions);

        _autoCombat.AddItem(Texts.Key("settings.auto-combat.off"));
        _autoCombat.AddItem(Texts.Key("settings.auto-combat.ask"));
        _autoCombat.AddItem(Texts.Key("settings.auto-combat.always"));
        _autoCombat.ItemSelected += index => AutoCombatSelected?.Invoke((int)index);
        _autoCombatRow.AddChild(_autoCombatLabel);
        _autoCombatRow.AddChild(_autoCombat);
        battle.AddChild(_autoCombatRow);
        this.WhenLanguageChanges(() => // it is chosen in this menu, which stays open
        {
            WriteLines();
            if (_returnFromPreferences is null)
            {
                SavesChanged();
            }
        });
        var explanation = new Label { Text = Texts.Key("battle.settings.control"), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        battle.AddChild(explanation);
        battle.AddChild(new HSeparator());
        battle.AddChild(new Label { Text = Texts.Key("battle.settings.title"), ThemeTypeVariation = UiTheme.HeadingLabel });
        battle.AddChild(_combat);
        _combat.SpeedChanged += speed => ChangeSpeeds(_speeds with { Battle = speed });
        _combat.FieldChanged += (grid, reach) => ChangeInterface(_interface with { BattleGrid = grid, BattleReach = reach });

        settings.AddHeading(Texts.Key("settings.speed"));
        settings.AddRow(Texts.Key("settings.speed.own"), _ownSpeed, 248);
        settings.AddRow(Texts.Key("settings.speed.computer"), _computerSpeed, 248);
        _ownSpeed.ItemSelected += index => ChangeSpeeds(_speeds with { OwnHeroes = (AnimationSpeed)index });
        _computerSpeed.ItemSelected += index => ChangeSpeeds(index == HiddenItem
            ? _speeds with { ShowComputerHeroes = false }
            : _speeds with { ComputerHeroes = (AnimationSpeed)index, ShowComputerHeroes = true });
        ShowSpeeds(_speeds);
        settings.AddChild(new HSeparator());
        settings.AddChild(_detailed);
        _detailed.Toggled += on => ChangeInterface(_interface with { DetailedTooltips = on });
        settings.AddChild(_hints);
        _hints.Toggled += on => ChangeInterface(_interface with { Hints = on });
        settings.AddRow(Texts.Key("settings.fog"), _fog, 248);
        _fog.ItemSelected += index => ChangeInterface(_interface with { Fog = (FogLook)index });
        settings.AddRow(Texts.Key("settings.map-edge"), _mapEdge, 248);
        _mapEdge.ItemSelected += index => ChangeInterface(_interface with { MapEdge = (MapEdgeStyle)index });
        settings.AddChild(_grid);
        _grid.Toggled += on => ChangeInterface(_interface with { ShowGrid = on });
        settings.AddChild(_labels);
        _labels.Toggled += on => ChangeInterface(_interface with { ShowObjectLabels = on });
        video.AddThemeConstantOverride("separation", UiSpacing.Row);
        video.AddChild(new Label { Text = Texts.Key("game-menu.preview.heading") });
        video.AddChild(_graphicsPreview);
        video.AddChild(_graphicsPreviewDetails);
        video.AddChild(_clutter); // a graphics setting (ADR-425)
        _clutter.Toggled += on => ChangeInterface(_interface with { GroundClutter = on });
        video.AddChild(_atmosphere); // a graphics setting (ADR-488)
        _atmosphere.Toggled += on => ChangeInterface(_interface with { Atmosphere = on });
        video.AddRow(Texts.Key("settings.graphics"), _graphics, 248); // the graphics level (ADR-530), in the order of GraphicsQuality
        _graphics.ItemSelected += index => ChangeInterface(_interface with { Graphics = (GraphicsQuality)index });
        foreach (var limit in InterfaceSettings.FpsLimits)
        {
            _fpsLimit.AddItem(limit == 0 ? Texts.Key("settings.fps-limit.unlimited") : Texts.Line("settings.fps-limit.value", ("fps", limit)), limit);
        }

        video.AddRow(Texts.Key("settings.fps-limit"), _fpsLimit, 248);
        _fpsLimit.ItemSelected += _ => ChangeInterface(_interface with { FpsLimit = _fpsLimit.GetSelectedId() });
        video.AddRow(Texts.Key("settings.scaling"), _scaling, 248);
        _scaling.ItemSelected += index => ChangeInterface(_interface with { Scaling = (MapScaling)index });
        video.AddRow(Texts.Key("settings.scenery-lod"), _sceneryLod, 248); // the scenery geometry and texture switch distance (ADR-673)
        _sceneryLod.ItemSelected += index => ChangeInterface(_interface with { SceneryLod = (SceneryLodQuality)index });
        video.AddRow(Texts.Key("settings.memory"), _memory, 248); // what the game keeps loaded (ADR-558), in the order of MemoryMode
        _memory.ItemSelected += index => ChangeInterface(_interface with { Memory = (MemoryMode)index });
        video.AddRow(Texts.Key("settings.window"), _window, 248);
        _window.ItemSelected += index => ChangeInterface(_interface with { Window = (WindowMode)index });
        video.AddRow(Texts.Key("settings.icons"), _icons, 248);
        _icons.ItemSelected += index => ChangeInterface(_interface with { Icons = (IconStyle)index });
        video.AddRow(Texts.Key("settings.cursors"), _cursors, 248);
        _cursors.ItemSelected += index => ChangeInterface(_interface with { Cursors = (IconStyle)index });
        video.AddRow(Texts.Key("settings.transitions"), _transitions, 248);
        _transitions.ItemSelected += index => ChangeInterface(_interface with { Transitions = (TransitionMode)index });
        video.AddChild(_depthOfField);
        video.AddChild(new Label { Text = Texts.Key("settings.capture-keys") });
        _depthOfField.Toggled += on => ChangeInterface(_interface with { CinematicDepthOfField = on });

        // Sound (ADR-486): the volumes, kept on this computer; applied at once.
        sound.AddChild(new Label { Text = Texts.Key("sound.heading") });
        Volume(sound, "Master", Texts.Key("sound.master"), a => a.MasterPercent, (a, v) => a with { MasterPercent = v });
        Volume(sound, "Music", Texts.Key("sound.music"), a => a.MusicPercent, (a, v) => a with { MusicPercent = v });
        Volume(sound, "Effects", Texts.Key("sound.effects"), a => a.EffectsPercent, (a, v) => a with { EffectsPercent = v });
        Volume(sound, "Ambience", Texts.Key("sound.ambience"), a => a.AmbiencePercent, (a, v) => a with { AmbiencePercent = v });
        Volume(sound, "Interface", Texts.Key("sound.interface"), a => a.InterfacePercent, (a, v) => a with { InterfacePercent = v });
        sound.AddChild(_mute);
        _mute.Toggled += on => ChangeAudio(_audio with { Muted = on });
        ShowAudio(_audio);

        // Layout (ADR-118, UI-3; ADR-156; ADR-309): where the screens put their parts, kept on this computer; applied at once.
        // Keep both controls that change the illustration in view alongside it.
        layout.AddThemeConstantOverride("separation", UiSpacing.Gap);
        layout.AddChild(new Label { Text = Texts.Key("layout.heading") });
        layout.AddChild(new Label { Text = Texts.Key("game-menu.preview.heading") });
        layout.AddChild(_layoutPreview);
        layout.AddChild(_layoutPreviewDetails);
        layout.AddRow(Texts.Key("layout.adventure-map"), _mirrored, 248);
        _mirrored.ItemSelected += index => ChangeLayout(_layout with { Mirrored = index == 1 });
        layout.AddRow(Texts.Key("layout.ui-scale"), _uiScale, 248);
        _uiScale.ItemSelected += _ => ChangeInterface(_interface with { UiScalePercent = _uiScale.GetSelectedId() });
        layout.AddRow(Texts.Key("layout.initiative-bar"), _initiativeBar, 248);
        _initiativeBar.ItemSelected += index => ChangeLayout(_layout with { InitiativeBar = (ScreenEdge)index });
        layout.AddRow(Texts.Key("layout.panel-opacity"), _panelOpacity, 248);
        _panelOpacity.ItemSelected += index =>
            ChangeInterface(_interface with { PanelOpacityPercent = InterfaceSettings.PanelOpacities[(int)index] });
        ShowLayout(_layout);

        _list.ItemSelected += () =>
        {
            if (_list.Selected?.Name is { } name)
            {
                _name.Text = name;
            }

            UpdateButtons();
        };
        _list.ItemActivated += RequestLoad;
        _save.Pressed += () =>
        {
            var name = _name.Text.Trim();
            if (name.Length == 0)
            {
                SetMessage(Texts.Line("game-menu.name-the-save"));
                return;
            }

            SaveRequested?.Invoke(name);
        };
        _load.Pressed += RequestLoad;
        _delete.Pressed += () =>
        {
            if (_list.Selected is { Deletable: true } entry)
            {
                ConfirmDialog.Open(_delete, Texts.Key("game-menu.delete"),
                    ConfirmDialog.Lines(Texts.Line("save.delete", ("name", entry.Title)), entry.Preview),
                    Texts.Key("game-menu.delete-confirm"), () => Delete(entry), cancelFirst: true);
            }
        };
        CanSave = false;
    }

    private void Delete(SaveItem entry)
    {
        try
        {
            _deleteSave(entry.Path);
            SetMessage(Texts.Line("game-menu.deleted"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            SetMessage(Texts.Line("game-menu.delete-failed", ("reason", e.Message)));
        }

        Refresh();
    }

    public void Toggle()
    {
        if (Visible)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>Before a game, expose Graphics, Sound and Layout without save discovery or player settings.</summary>
    public void OpenPreferences(Action back)
    {
        _returnFromPreferences = back;
        _message.Text = string.Empty;
        SetCloseAction(preferences: true);
        _tabs.CurrentTab = _graphicsTab;
        for (var index = 0; index < _tabs.GetTabCount(); index++)
        {
            _tabs.SetTabHidden(index, index != _graphicsTab && index != _soundTab && index != _layoutTab);
        }

        Show();
        _graphics.GrabFocus();
    }

    /// <summary>Opens the menu with no message: one left from an earlier opening (a save, a quick save) would read as this one's.</summary>
    public void Open()
    {
        _message.Text = "";
        Visible = true;
        Refresh();
        Opened?.Invoke();
    }

    /// <summary>
    /// Shows <paramref name="player"/>'s auto combat setting against computer players and neutrals (0 off, 1 ask, 2 always); null hides it
    /// (no game, or no human player's turn).
    /// </summary>
    public void ShowAutoCombat(string? player, int mode)
    {
        _autoCombatRow.Visible = player is not null;
        _autoCombatFor = player;
        WriteLines();
        _autoCombat.Selected = mode;
    }

    /// <summary>The lines with an argument; the engine writes the others, which are keys, again itself.</summary>
    private void WriteLines()
    {
        _autoCombatLabel.Text = Texts.Line("settings.auto-combat", ("player", _autoCombatFor));
        for (var i = 0; i < _fpsLimit.ItemCount; i++)
        {
            if (_fpsLimit.GetItemId(i) is > 0 and var limit)
            {
                _fpsLimit.SetItemText(i, Texts.Line("settings.fps-limit.value", ("fps", limit)));
            }
        }

        UpdatePreviews();
    }

    /// <summary>Shows the speed settings read from the settings file.</summary>
    public void ShowSpeeds(SpeedSettings speeds)
    {
        _speeds = speeds;
        _ownSpeed.Selected = (int)speeds.OwnHeroes;
        _computerSpeed.Selected = speeds.ShowComputerHeroes ? (int)speeds.ComputerHeroes : HiddenItem;
        _combat.ShowSettings(speeds.Battle, _interface.BattleGrid, _interface.BattleReach);
    }

    /// <summary>Shows the interface settings read from the settings file.</summary>
    public void ShowInterface(InterfaceSettings settings, Vector2I size, float effectiveUiScale)
    {
        _interface = settings;
        _combat.ShowSettings(_speeds.Battle, settings.BattleGrid, settings.BattleReach);
        _detailed.SetPressedNoSignal(settings.DetailedTooltips);
        _hints.SetPressedNoSignal(settings.Hints);
        _fog.Selected = (int)settings.Fog;
        _mapEdge.Selected = (int)settings.MapEdge;
        _grid.SetPressedNoSignal(settings.ShowGrid);
        _labels.SetPressedNoSignal(settings.ShowObjectLabels);
        _clutter.SetPressedNoSignal(settings.GroundClutter);
        _atmosphere.SetPressedNoSignal(settings.Atmosphere);
        _depthOfField.SetPressedNoSignal(settings.CinematicDepthOfField);
        var normalized = settings.Normalized();
        _graphics.Selected = (int)normalized.Graphics;
        _fpsLimit.Select(_fpsLimit.GetItemIndex(settings.EffectiveFpsLimit(OS.IsDebugBuild())));
        _scaling.Selected = (int)normalized.Scaling;
        _sceneryLod.Selected = (int)normalized.SceneryLod;
        _transitions.Selected = (int)normalized.Transitions;
        _memory.Selected = (int)normalized.Memory;
        _window.Selected = (int)settings.Window;
        _icons.Selected = (int)normalized.Icons;
        _cursors.Selected = (int)normalized.Cursors;
        ShowLanguages(normalized.Language);
        RefreshUiScales(size, effectiveUiScale);
        _panelOpacity.Selected = Math.Max(0, InterfaceSettings.PanelOpacities.ToList().IndexOf(normalized.PanelOpacityPercent));
        UpdatePreviews();
    }

    /// <summary>Refreshes the available scales without changing the saved preference on a resize.</summary>
    public void RefreshUiScales(Vector2I size, float effectiveUiScale)
    {
        var scales = InterfaceSettings.UiScalesForWindow(size.X, size.Y);
        _uiScale.Clear();
        foreach (var scale in scales)
        {
            _uiScale.AddItem($"{scale} %", scale);
        }

        var effective = InterfaceSettings.EffectiveUiScale(_interface.UiScalePercent, size.X, size.Y);
        _uiScale.Select(_uiScale.GetItemIndex(effective));
        _effectiveUiScale = effectiveUiScale;
        UpdatePreviews();
    }

    /// <summary>
    /// The language (ADR-773): over the tabs, so that it is there on every one, before a game too, beside a globe for whoever cannot read the rest.
    /// </summary>
    private HBoxContainer LanguageRow()
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        row.AddChild(new TextureRect { Texture = UiIcons.Get(UiIcon.Language, 24), StretchMode = TextureRect.StretchModeEnum.KeepCentered });
        _language.SetMeta(UiIcons.StatusLabelMeta, Texts.Key("language.label"));
        _language.AccessibilityName = Texts.Key("language.label");
        _language.ItemSelected += index => ChangeInterface(_interface with { Language = _languages[(int)index].Language });
        row.AddChild(_language);
        return row;
    }

    /// <summary>The language picker (ADR-496): every language with a table, by its own name, the one in use picked.</summary>
    private void ShowLanguages(string current)
    {
        _languages = TextTranslation.Offered;
        _language.Clear();
        foreach (var (_, name) in _languages)
        {
            _language.AddItem(name);
        }

        var index = _languages.ToList().FindIndex(l => string.Equals(l.Language, current, StringComparison.OrdinalIgnoreCase));
        _language.Selected = Math.Max(0, index);
    }

    /// <summary>Shows the audio settings read from the settings file.</summary>
    public void ShowAudio(AudioSettings settings)
    {
        _audio = settings.Normalized();
        foreach (var (name, (slider, value)) in _volumes)
        {
            var percent = Percent(_audio, name);
            slider.SetValueNoSignal(percent);
            value.Text = $"{percent} %";
        }

        _mute.SetPressedNoSignal(_audio.Muted);
    }

    private static int Percent(AudioSettings audio, string name) => name switch
    {
        "Master" => audio.MasterPercent,
        "Music" => audio.MusicPercent,
        "Effects" => audio.EffectsPercent,
        "Ambience" => audio.AmbiencePercent,
        _ => audio.InterfacePercent,
    };

    /// <summary>A row of the sound tab: its name, a slider 0–100 % and the value.</summary>
    private void Volume(VBoxContainer tab, string name, string label, Func<AudioSettings, int> get, Func<AudioSettings, int, AudioSettings> set)
    {
        var slider = new HSlider
        {
            MinValue = 0, MaxValue = 100, Step = AudioSettings.Step, Value = get(_audio), CustomMinimumSize = UiSizes.Width(220),
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var value = new Label { Text = $"{get(_audio)} %", CustomMinimumSize = UiSizes.Width(56), HorizontalAlignment = HorizontalAlignment.Right };
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        row.AddChild(new Label { Text = label, CustomMinimumSize = UiSizes.Width(240) });
        row.AddChild(slider);
        row.AddChild(value);
        tab.AddChild(row);
        _volumes[name] = (slider, value);
        slider.ValueChanged += v =>
        {
            value.Text = $"{(int)v} %";
            ChangeAudio(set(_audio, (int)v));
        };
    }

    private void ChangeAudio(AudioSettings settings)
    {
        _audio = settings;
        PreferencesPending?.Invoke(true);
                AudioChanged?.Invoke(settings);
    }

    private void ChangeInterface(InterfaceSettings settings)
    {
        _interface = settings;
        UpdatePreviews();
        PreferencesPending?.Invoke(true);
                InterfaceChanged?.Invoke(settings);
    }

    /// <summary>Shows the layout settings read from the settings file.</summary>
    public void ShowLayout(LayoutSettings layout)
    {
        _layout = layout;
        _initiativeBar.Selected = (int)layout.InitiativeBar;
        _mirrored.Selected = layout.Mirrored ? 1 : 0;
        UpdatePreviews();
    }

    private void UpdatePreviews()
    {
        var scalePercent = (int)Math.Round(_effectiveUiScale * 100);
        _layoutPreview.Configure(_effectiveUiScale, _layout.Mirrored, _interface.Atmosphere);
        _graphicsPreview.Configure(_effectiveUiScale, _layout.Mirrored, _interface.Atmosphere);
        _layoutPreviewDetails.Text = Texts.Line("game-menu.preview.layout",
            ("scale", scalePercent), ("layout", Texts.Line(_layout.Mirrored ? "game-menu.preview.mirrored" : "game-menu.preview.normal")));
        _graphicsPreviewDetails.Text = Texts.Line("game-menu.preview.graphics",
            ("atmosphere", Texts.Line(_interface.Atmosphere ? "game-menu.preview.on" : "game-menu.preview.off")));
    }

    private event Action<bool>? PreferencesPending;

    public event Action? ApplyRequested;

    private void ApplyPreferences()
    {
        PreferencesPending?.Invoke(false);
        ApplyRequested?.Invoke();
    }

    public void Close()
    {
        if (Visible)
        {
            ApplyPreferences();
            Visible = false;
            if (_returnFromPreferences is { } back)
            {
                _returnFromPreferences = null;
                for (var index = 0; index < _tabs.GetTabCount(); index++)
                {
                    _tabs.SetTabHidden(index, false);
                }

                _tabs.CurrentTab = 0;
                SetCloseAction(preferences: false);
                back();
            }
        }
    }

    private void SetCloseAction(bool preferences)
    {
        _close.Text = preferences ? Texts.Key("game-menu.close") : Texts.Key("game-menu.resume");
        _close.Icon = UiIcons.Get(preferences ? UiIcon.Close : UiIcon.Resume);
        _close.SetMeta(UiIcons.StatusLabelMeta, preferences ? _close.Text : Texts.Key("game-menu.resume-hint"));
        _close.SetMeta(UiIcons.StatusDetailMeta, preferences ? "" : Texts.Key("game-menu.resume-effect"));
    }

    /// <summary>The computer heroes' extra choice, after the four speeds: "Don't show".</summary>
    private const int HiddenItem = 4;

    private static OptionButton SpeedButton(bool withHidden)
    {
        var button = new OptionButton { CustomMinimumSize = UiSizes.Width(UiSizes.SettingPickerWidth) };
        foreach (var label in new[] { Texts.Key("settings.speed.slow"), Texts.Key("settings.speed.normal"), Texts.Key("settings.speed.fast"), Texts.Key("settings.speed.instant") })
        {
            button.AddItem(label);
        }

        if (withHidden)
        {
            button.AddItem(Texts.Key("settings.speed.hidden"));
        }

        return button;
    }

    /// <summary>A drop-down of <paramref name="labels"/>, in the order of the enum it picks from.</summary>
    private static OptionButton WithTooltip(OptionButton button, string tooltip)
    {
        button.TooltipText = tooltip;
        return button;
    }

    private static OptionButton Choices(params string[] labels)
    {
        var button = new OptionButton { CustomMinimumSize = UiSizes.Width(200) };
        foreach (var label in labels)
        {
            button.AddItem(label);
        }

        return button;
    }

    /// <summary>A tab page: its rows, titled <paramref name="title"/>.</summary>
    private VBoxContainer Tab(string title)
    {
        var scroll = new ScrollContainer
        {
            Name = title.Replace('.', '_'),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        var page = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        page.AddThemeConstantOverride("separation", UiSpacing.Gap * 2);
        scroll.AddChild(page);
        _tabs.AddChild(scroll);
        _tabs.SetTabTitle(_tabs.GetTabCount() - 1, title);
        return page;
    }

    private void ChangeSpeeds(SpeedSettings speeds)
    {
        _speeds = speeds;
        PreferencesPending?.Invoke(true);
        SpeedsChanged?.Invoke(speeds);
    }

    private void ChangeLayout(LayoutSettings layout)
    {
        _layout = layout;
        UpdatePreviews();
        PreferencesPending?.Invoke(true);
        LayoutChanged?.Invoke(layout);
    }

    public void SetMessage(string text) => _message.Text = text;

    /// <summary>A save was written after the menu listed the saves (a LAN client's save comes from the host later): the list is read again.</summary>
    public void SavesChanged()
    {
        if (Visible)
        {
            Refresh();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void RequestLoad()
    {
        if (_list.Selected is { Loadable: true } entry)
        {
            LoadRequested?.Invoke(entry.Path);
        }
    }

    private void Refresh()
    {
        _list.Bind(_listSaves(), selectPath: _list.Selected?.Path);
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var entry = _list.Selected;
        _load.Disabled = entry is null || !entry.Loadable;
        _delete.Disabled = entry is null || !entry.Deletable;
        _preview.ShowSelection(_list);
    }
}
