using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// What a <see cref="SliderDialog"/> asks: a count from <see cref="Min"/> to <see cref="Max"/> starting at <see cref="Value"/>, confirmed with
/// the <see cref="Confirm"/> button. With <see cref="CostOfOne"/> and <see cref="Treasury"/> it shows the cost of one, the total and the
/// treasury after paying (red where short), and Max stops at what the treasury pays for. <see cref="Describe"/> words the count ("12 of 30").
/// With <see cref="Choices"/> it also asks one of them (the recruit dialog's Garrison or Visiting hero, ADR-296), starting at <see cref="Choice"/>.
/// <see cref="Quick"/> adds a row of buttons that set the count, or do something else instead (the split's Even, ADR-407).
/// </summary>
public sealed record SliderRequest(
    string Title, int Min, int Max, int Value, string Confirm, ResourceSet? CostOfOne = null, ResourceSet? Treasury = null, Func<int, string>? Describe = null)
{
    public int? AmountFontSize { get; init; }

    /// <summary>Optional context above the count, such as a stack and its arrival details.</summary>
    public Control? Preview { get; init; }

    /// <summary>A choice beside the count (label, whether it may be picked, its tooltip), or null for none.</summary>
    public IReadOnlyList<SliderChoice>? Choices { get; init; }

    /// <summary>The choice picked when the dialog opens.</summary>
    public int Choice { get; init; }

    /// <summary>What the choice row is called ("Into").</summary>
    public string ChoiceCaption { get; init; } = "";

    /// <summary>The quick buttons under the slider (the split's 1, Half, All but one and Even), or null for none.</summary>
    public IReadOnlyList<SliderQuick>? Quick { get; init; }

    /// <summary>The most the treasury pays for, within <see cref="Max"/>.</summary>
    public int Affordable => CostOfOne is { } one && Treasury is { } have ? Math.Clamp(EternalWars.Core.Domain.Towns.TownRules.MaxAffordable(have, one, Max), Min, Max) : Max;
}

/// <summary>One option of a <see cref="SliderRequest"/>'s choice.</summary>
public sealed record SliderChoice(string Label, bool Enabled = true, string Tooltip = "");

/// <summary>A quick button of a <see cref="SliderRequest"/>: it sets the count to <see cref="Value"/>, or closes the dialog and does <see cref="Act"/> instead.</summary>
public sealed record SliderQuick(string Label, string Tooltip, int? Value = null, Action? Act = null)
{
    /// <summary>Whether it may be pressed (greyed with its tooltip's reason otherwise).</summary>
    public bool Enabled { get; init; } = true;
}

/// <summary>
/// A count chosen with a slider (ADR-294): − / + by one, Max, the slider itself, a typed number, any quick buttons, and the cost lines when the
/// count has a price; Enter (also in the typed number) or the
/// confirm button takes it, Escape or Cancel drops it. It opens in the middle of the screen over a dimmed backdrop that takes every click,
/// above the screens and below the information window. The town's split, recruit and trade dialogs are built on it.
/// </summary>
public partial class SliderDialog : CanvasLayer
{
    private readonly SliderRequest _request;
    private readonly Action<int, int> _confirmed;
    private int _choice;
    private readonly HSlider _slider = new() { CustomMinimumSize = UiSizes.Width(320), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Step = 1 };
    private readonly Label _count = new() { CustomMinimumSize = UiSizes.Width(120), HorizontalAlignment = HorizontalAlignment.Center };
    private readonly SpinBox _typed = new() { Step = 1, Rounded = true, SelectAllOnFocus = true, TooltipText = Texts.Key("widget.slider-dialog.type-number") };
    private CostLabel? _total;
    private HBoxContainer? _after;
    private Button? _confirm;
    private Button? _cancel;
    private bool _done;

    private SliderDialog(SliderRequest request, Action<int, int> confirmed)
    {
        Layer = 40;
        _request = request;
        if (request.AmountFontSize is { } size)
        {
            _count.AddThemeFontSizeOverride("font_size", size);
            _typed.GetLineEdit().AddThemeFontSizeOverride("font_size", size);
        }

        _confirmed = confirmed;
        _choice = request.Choice;
    }

    /// <summary>The dialog in the tree, if one is open.</summary>
    public static SliderDialog? Current { get; private set; }

    /// <summary>The count the slider shows.</summary>
    public int Value => (int)_slider.Value;

    /// <summary>Opens a dialog for <paramref name="request"/> over <paramref name="anchor"/>'s screen; <paramref name="confirmed"/> gets the count.</summary>
    public static SliderDialog Open(Node anchor, SliderRequest request, Action<int> confirmed) => Open(anchor, request, (count, _) => confirmed(count));

    /// <summary>Opens a dialog with <see cref="SliderRequest.Choices"/>; <paramref name="confirmed"/> gets the count and the choice's index.</summary>
    public static SliderDialog Open(Node anchor, SliderRequest request, Action<int, int> confirmed)
    {
        Current?.Cancel();
        var dialog = new SliderDialog(request, confirmed);
        anchor.GetTree().Root.AddChild(dialog);
        return dialog;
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
        var frame = new WindowFrame(_request.Title, closable: false);
        middle.AddChild(frame);
        ScreenMotion.Enter(middle, 0.12, expand: true);
        ScreenMotion.Enter(backdrop, 0.12);

        if (_request.Preview is { } preview)
        {
            frame.Content.AddChild(preview);
            frame.Content.AddChild(new HSeparator());
        }

        var minus = new Button { Text = "−", TooltipText = Texts.Key("widget.slider-dialog.one-fewer") }.WithIcon(UiIcon.Minus);
        var plus = new Button { Text = "+", TooltipText = Texts.Key("widget.slider-dialog.one-more") }.WithIcon(UiIcon.Plus);
        var max = new Button { Text = Texts.Key("widget.slider-dialog.max"), TooltipText = _request.CostOfOne is null
            ? Texts.Key("widget.slider-dialog.all") : Texts.Key("widget.slider-dialog.all-affordable") };
        _slider.MinValue = _request.Min;
        _slider.MaxValue = _request.Max;
        _slider.Value = Math.Clamp(_request.Value, _request.Min, _request.Max);
        minus.Pressed += () => _slider.Value -= 1;
        plus.Pressed += () => _slider.Value += 1;
        max.Pressed += () => _slider.Value = _request.Affordable;
        _typed.MinValue = _request.Min;
        _typed.MaxValue = _request.Max;
        _typed.SetValueNoSignal(_slider.Value);
        _typed.ValueChanged += value => _slider.Value = value;
        var typed = _typed.GetLineEdit();
        typed.TextSubmitted += _ =>
        {
            _typed.Apply();
            Confirm();
        };
        typed.GuiInput += e =>
        {
            // The field would take Escape (it stops editing) and Enter while not editing (it starts): here they cancel and confirm, as anywhere.
            if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.Enter or Key.KpEnter } key)
            {
                typed.AcceptEvent();
                if (key.Keycode == Key.Escape)
                {
                    Cancel();
                }
                else
                {
                    _typed.Apply();
                    Confirm();
                }
            }
        };
        var row = new HBoxContainer();
        row.AddChild(minus);
        row.AddChild(_slider);
        row.AddChild(plus);
        row.AddChild(max);
        row.AddChild(_typed);
        row.AddChild(_count);
        frame.Content.AddChild(row);
        var focus = new List<Control?> { minus, _slider, plus, max, _typed.GetLineEdit() };
        if (_request.Quick is { Count: > 0 } quick)
        {
            var buttons = new HBoxContainer();
            foreach (var item in quick)
            {
                var value = item.Value;
                var button = new Button
                {
                    Text = item.Label,
                    TooltipText = item.Tooltip,
                    Disabled = !item.Enabled || (value is { } v && (v < _request.Min || v > _request.Max)),
                };
                button.Pressed += () =>
                {
                    if (item.Act is { } act)
                    {
                        Cancel();
                        act();
                    }
                    else if (value is { } count)
                    {
                        _slider.Value = count;
                    }
                };
                buttons.AddChild(button);
                focus.Add(button);
            }

            frame.Content.AddChild(buttons);
        }

        if (_request.Choices is { Count: > 0 } choices)
        {
            var group = new ButtonGroup();
            var options = new HBoxContainer();
            options.AddChild(new Label { Text = _request.ChoiceCaption, ThemeTypeVariation = UiTheme.QuietLabel, CustomMinimumSize = UiSizes.Width(UiSizes.SliderCaptionWidth) });
            for (var i = 0; i < choices.Count; i++)
            {
                var index = i;
                var option = new Button
                {
                    Text = choices[i].Label, ToggleMode = true, ButtonGroup = group, ButtonPressed = i == _choice, Disabled = !choices[i].Enabled,
                    TooltipText = choices[i].Tooltip,
                };
                option.Pressed += () => _choice = index;
                options.AddChild(option);
                focus.Add(option);
            }

            frame.Content.AddChild(options);
        }

        if (_request.CostOfOne is { } one)
        {
            _total = new CostLabel { FontSize = _request.AmountFontSize };
            _after = new HBoxContainer();
            if (!one.IsEmpty)
            {
                frame.Content.AddChild(Line(Texts.Line("widget.slider-dialog.cost-one"), new CostLabel(one, null, fontSize: _request.AmountFontSize)));
            }
            frame.Content.AddChild(Line(Texts.Line("widget.slider-dialog.total"), _total));
            var balance = Line(Texts.Line("widget.slider-dialog.after-paying"), _after);
            balance.Visible = !one.IsEmpty;
            frame.Content.AddChild(balance);
        }

        var cancel = _cancel = new Button { Text = Texts.Key("common.cancel") };
        cancel.Pressed += Cancel;
        var confirm = _confirm = new Button { Text = _request.Confirm };
        confirm.Pressed += Confirm;
        frame.Content.AddChild(UiSpacing.Space(UiSpacing.Row));
        frame.Content.AddChild(Screens.ButtonRow(cancel, confirm));
        _slider.ValueChanged += _ => ShowCount(confirm);
        ShowCount(confirm);
        focus.Add(cancel);
        focus.Add(confirm);
        FocusOrder.Chain(focus);
        _slider.CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _ExitTree()
    {
        if (Current == this)
        {
            Current = null;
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
                if (_cancel?.HasFocus() == true)
                {
                    Cancel();
                }
                else
                {
                    Confirm();
                }
                break;
        }

        GetViewport().SetInputAsHandled(); // modal: no key reaches the screens behind it
    }

    /// <summary>Takes the count shown.</summary>
    public void Confirm()
    {
        if (_done || _confirm is { Disabled: true })
        {
            return; // the treasury is short, or the count was taken already
        }

        _done = true;
        var value = Value;
        ScreenMotion.Dismiss(this);
        Current = null;
        _confirmed(value, _choice);
    }

    /// <summary>Closes without a count.</summary>
    public void Cancel()
    {
        _done = true;
        ScreenMotion.Dismiss(this);
        Current = null;
    }

    private void ShowCount(Button confirm)
    {
        var value = Value;
        _typed.SetValueNoSignal(value);
        _count.Text = _request.Describe?.Invoke(value) ?? Texts.Line("widget.slider-dialog.value", ("value", value), ("max", _request.Max));
        if (_request.CostOfOne is not { } one || _total is null || _after is null)
        {
            return;
        }

        var total = one * value;
        _total.Show(total, _request.Treasury);
        _after.ClearChildren();
        var have = _request.Treasury ?? ResourceSet.Empty;
        foreach (var resource in Enum.GetValues<ResourceType>().Where(r => total[r] > 0))
        {
            _after.AddChild(ResourceIcons.Badge(resource));
            var left = have[resource] - total[resource];
            var amount = new Label { Text = FormattableString.Invariant($"{have[resource]} → {left}") };
            if (_request.AmountFontSize is { } size)
            {
                amount.AddThemeFontSizeOverride("font_size", size);
            }

            if (left < 0)
            {
                amount.AddThemeColorOverride("font_color", UiTheme.TextRefusal);
            }

            _after.AddChild(amount);
        }

        confirm.Disabled = _request.Treasury is not null && !_total.Lacking.IsEmpty;
    }

    private static HBoxContainer Line(string caption, Control value)
    {
        var line = new HBoxContainer();
        line.AddChild(new Label { Text = caption, ThemeTypeVariation = UiTheme.QuietLabel, CustomMinimumSize = UiSizes.Width(UiSizes.SliderCaptionWidth) });
        line.AddChild(value);
        return line;
    }
}
