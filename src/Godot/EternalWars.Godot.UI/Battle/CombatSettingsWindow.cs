using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Battle;

/// <summary>Local battlefield presentation, shared by F10 and the action grid (ADR-684).</summary>
public partial class CombatOptions : VBoxContainer
{
    private readonly OptionButton _speed = new() { CustomMinimumSize = UiSizes.Width(UiSizes.SettingPickerWidth) };
    private readonly CheckBox _grid = new() { Text = Texts.Key("battle.settings.grid") };
    private readonly CheckBox _reach = new() { Text = Texts.Key("battle.settings.reach") };

    public event Action<AnimationSpeed>? SpeedChanged;
    public event Action<bool, bool>? FieldChanged;

    public CombatOptions()
    {
        foreach (var label in new[] { Texts.Key("settings.speed.slow"), Texts.Key("settings.speed.normal"),
                     Texts.Key("settings.speed.fast"), Texts.Key("settings.speed.instant") })
        {
            _speed.AddItem(label);
        }

        this.AddRow(Texts.Key("settings.speed.battle"), _speed, 200);
        AddChild(new Label { Text = Texts.Key("battle.settings.instant"), ThemeTypeVariation = UiTheme.QuietLabel });
        AddChild(_grid);
        AddChild(_reach);
        _speed.ItemSelected += index => SpeedChanged?.Invoke((AnimationSpeed)index);
        _grid.Toggled += on => FieldChanged?.Invoke(on, _reach.ButtonPressed);
        _reach.Toggled += on => FieldChanged?.Invoke(_grid.ButtonPressed, on);
    }

    public void ShowSettings(AnimationSpeed speed, bool grid, bool reach)
    {
        _speed.Selected = (int)speed;
        _grid.SetPressedNoSignal(grid);
        _reach.SetPressedNoSignal(reach);
    }
}

/// <summary>Combat settings over the battlefield. Changes apply immediately and are kept on this computer.</summary>
public partial class CombatSettingsWindow : PanelContainer
{
    public CombatOptions Options { get; } = new();

    public void Bind()
    {
        Name = "CombatSettings";
        this.CenterAsScreen();
        var box = new VBoxContainer { CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) };
        box.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(box);
        var header = new HBoxContainer();
        header.AddChild(new Label { Text = Texts.Key("battle.settings.title"), ThemeTypeVariation = UiTheme.HeadingLabel });
        header.AddCloseButton(Close);
        box.AddChild(header);
        box.AddChild(Options);
        box.AddChild(new HSeparator());
        box.AddChild(new Label { Text = Texts.Key("battle.quick.tip"), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        Visible = false;
    }

    public bool IsOpen => Visible;

    public void Open()
    {
        Visible = true;
        var choices = FocusOrder.Focusable(Options).ToList();
        FocusOrder.Chain(choices);
        choices[0].GrabFocus();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventJoypadButton { Pressed: true } button || !IsVisibleInTree()
            || GetViewport().GuiGetFocusOwner() is not { } focus || !IsAncestorOf(focus)) return;

        switch (button.ButtonIndex)
        {
            case JoyButton.A when focus is CheckBox option:
                option.ButtonPressed = !option.ButtonPressed;
                break;
            case JoyButton.B:
                Close();
                break;
            default:
                return;
        }

        GetViewport().SetInputAsHandled();
    }

    public void Close() => Visible = false;
}
