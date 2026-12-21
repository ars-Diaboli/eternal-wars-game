using Godot;

namespace EternalWars.Godot.UI.Battle;

public partial class BattleHud
{
    private Button[] _actionButtons = [];
    private Button? _coveredOption;

    /// <summary>F10 shields the HUD. Restore a covered window's focus, but never rearm a field command.</summary>
    internal void SetMenuOpen(bool open)
    {
        if (open)
        {
            _coveredOption = WindowOpen && GetViewport().GuiGetFocusOwner() is Button current && OwnsFocus(current)
                ? current : null;
            ReleaseActions();
            FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
            return;
        }

        FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        var option = _coveredOption;
        _coveredOption = null;
        if (IsInstanceValid(option) && option is { Disabled: false } && option.IsVisibleInTree() && OwnsFocus(option))
        {
            option.GrabFocus();
        }
    }

    /// <summary>Handle A once, before the GUI consumes it. Only the front window may activate a button.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.A } || !IsVisibleInTree()
            || GetViewport().GuiGetFocusOwner() is not Button { Disabled: false } button || !OwnsFocus(button))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        switch (button)
        {
            case CheckBox check:
                check.ButtonPressed = !check.ButtonPressed;
                break;
            case OptionButton options:
                options.ShowPopup();
                break;
            default:
                button.EmitSignal(BaseButton.SignalName.Pressed);
                break;
        }
    }

    private bool OwnsFocus(Button button) =>
        _resultLayer.Visible ? button == _close
        : CombatSettings.IsOpen ? CombatSettings.IsAncestorOf(button)
        : _spellBook.IsOpen ? _spellBook.IsAncestorOf(button)
        : button == _start || _actionButtons.Contains(button);

    /// <summary>Give the pad a safe starting point. Godot walks the visible buttons in their actual layout.</summary>
    internal void FocusActions(bool book = false)
    {
        UpdateActionFocus();
        (book && _book.IsVisibleInTree() && !_book.Disabled ? _book : _settings).GrabFocus();
    }

    private void UpdateActionFocus()
    {
        foreach (var button in _actionButtons)
        {
            button.FocusMode = button.Disabled ? FocusModeEnum.None : FocusModeEnum.All;
        }
    }

    internal bool ReleaseActions()
    {
        if (_settings.FocusMode == FocusModeEnum.None)
        {
            return false;
        }

        foreach (var button in _actionButtons)
        {
            button.FocusMode = FocusModeEnum.None;
        }

        Bar.ShowSubject(null);
        return true;
    }
}
