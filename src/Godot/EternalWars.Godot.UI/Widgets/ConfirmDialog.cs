using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// A question before something is paid or lost (ADR-296): a titled window over a dimmed backdrop with what will happen (Recruit all's and Upgrade
/// all's summaries, a stack to dismiss), Cancel and the confirm button. Enter presses the focused button (the confirm button, unless the
/// question asks for Cancel first: a loss that cannot be undone), Escape, B on the controller or Cancel drops it; it takes every key while
/// open, like <see cref="SliderDialog"/>.
/// </summary>
public partial class ConfirmDialog : CanvasLayer
{
    private readonly string _title;
    private readonly Control _body;
    private readonly string _confirmText;
    private readonly Action _confirmed;
    private readonly bool _cancelFirst;
    private Button _cancel = null!;
    private Button _confirm = null!;
    private bool _done;
    private readonly bool _details;

    /// <summary>A modal with its own actions and a title-bar close button.</summary>
    internal static ConfirmDialog OpenDetails(Node owner, string title, Control body, Action closed)
    {
        Current?.Cancel();
        var dialog = new ConfirmDialog(title, body, "", closed, true, details: true);
        owner.AddChild(dialog);
        return dialog;
    }

    private ConfirmDialog(string title, Control body, string confirm, Action confirmed, bool cancelFirst, bool details = false)
    {
        _details = details;
        Layer = 40;
        (_title, _body, _confirmText, _confirmed, _cancelFirst) = (title, body, confirm, confirmed, cancelFirst);
    }

    /// <summary>The dialog in the tree, if one is open.</summary>
    public static ConfirmDialog? Current { get; private set; }

    /// <summary>Whether a modal dialog (this or a <see cref="SliderDialog"/>) is open: the screens behind keep their keys off.</summary>
    public static bool AnyOpen => Current is not null || SliderDialog.Current is not null;

    /// <summary>
    /// Opens the question over <paramref name="anchor"/>'s screen; <paramref name="confirmed"/> runs on the confirm button. With
    /// <paramref name="cancelFirst"/> Cancel has the focus, so Enter alone does not confirm.
    /// </summary>
    public static ConfirmDialog Open(Node anchor, string title, Control body, string confirm, Action confirmed, bool cancelFirst = false)
    {
        Current?.Cancel();
        var dialog = new ConfirmDialog(title, body, confirm, confirmed, cancelFirst);
        anchor.GetTree().Root.AddChild(dialog);
        return dialog;
    }

    /// <summary>A body of plain lines.</summary>
    public static Control Lines(params string[] lines)
    {
        var box = new VBoxContainer();
        foreach (var line in lines)
        {
            box.AddChild(new Label { Text = line, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) });
        }

        return box;
    }

    public override void _Ready()
    {
        Current = this;
        var backdrop = new ColorRect { Color = UiTheme.WindowDim, MouseFilter = Control.MouseFilterEnum.Stop };
        AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var middle = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(middle);
        middle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var frame = new WindowFrame(_title, closable: _details);
        middle.AddChild(frame);
        ScreenMotion.Enter(middle, 0.12, expand: true);
        ScreenMotion.Enter(backdrop, 0.12);
        frame.Content.AddChild(_body);
        if (_details)
        {
            frame.CloseRequested += Cancel;
            var controls = FocusOrder.Focusable(frame).ToList();
            FocusOrder.Chain(controls);
            controls.First().CallDeferred(Control.MethodName.GrabFocus);
            return;
        }

        _cancel = new Button { Text = Texts.Key("common.cancel") };
        _cancel.Pressed += Cancel;
        _confirm = new Button { Text = _confirmText };
        _confirm.Pressed += Confirm;
        frame.Content.AddChild(UiSpacing.Space(UiSpacing.Row));
        frame.Content.AddChild(Screens.ButtonRow(_cancel, _confirm));
        FocusOrder.Chain(_cancel, _confirm);
        (_cancelFirst ? _cancel : _confirm).CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _ExitTree()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    /// <summary>B on the controller drops the question, as Escape does (A presses the focused button).</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B })
        {
            Cancel();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Pressed: true, Keycode: Key.Escape }:
                Cancel();
                break;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter }:
                if (_details)
                {
                    if (GetViewport().GuiGetFocusOwner() is Button { Disabled: false } button && IsAncestorOf(button))
                    {
                        button.EmitSignal(BaseButton.SignalName.Pressed);
                    }

                    break;
                }

                // Enter is not always mapped to ui_accept. Honour the focused button even on that path.
                if (_confirm.HasFocus() || (!_cancelFirst && !_cancel.HasFocus()))
                {
                    Confirm();
                }
                else
                {
                    Cancel();
                }
                break;
        }

        GetViewport().SetInputAsHandled();
    }

    public void Confirm() => Finish(true);

    public void Cancel() => Finish(false);

    private void Finish(bool confirmed)
    {
        if (_done)
        {
            return;
        }

        _done = true;
        ScreenMotion.Dismiss(this);
        Current = null;
        if (confirmed || _details)
        {
            _confirmed();
        }
    }
}
