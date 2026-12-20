using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>The kinds of <see cref="BevelFrame"/>: a panel standing out, a sunken slot, a raised button.</summary>
public enum BevelKind
{
    Panel,
    Slot,
    Button,
}

/// <summary>
/// A frame drawn by a shader behind its parent control (<c>shaders/ui_bevel.gdshader</c>, ADR-310): a dark fill and a thin rim lit like a
/// metal bevel, brightest where it faces the light and near the lit corners, a little worn, with a drop shadow. A panel stands out, a slot
/// is sunk in, a button bulges slightly. It is a Node2D, so a container leaves it alone; it follows its parent's size and draws past it by
/// the room its shadow and glow need. Behind a button it follows the button's state at each redraw: brighter under the pointer, sunk while
/// held, dim when disabled, lit with a bright rim and glow while the keyboard or the controller has its focus, and a toggle button that is on
/// takes the <see cref="SelectedTint"/> (rim and glow). Every frame's fill is as
/// opaque as <see cref="Opacity"/> (the interface setting), a button's never under <see cref="ButtonMinOpacity"/>.
/// Every frame of a kind shares one material; its own size, fill, state and seed are the shader's instance uniforms, set on its canvas item
/// only when they change (ADR-543). A frame tuned by hand (<see cref="SetParameter"/>, <see cref="SetFill"/>: the style sample) takes a
/// material of its own.
/// </summary>
public partial class BevelFrame : Node2D
{
    private const string ShaderPath = "res://shared/shaders/ui_bevel.gdshader";

    /// <summary>A button's least opacity, so its icon keeps its ground over the map.</summary>
    public const float ButtonMinOpacity = 0.55f;

    internal const float HighlightWidth = 2.2f;

    // The shader's instance uniforms, named once (a string passed for a StringName makes a new one at every call).
    private static readonly StringName SizeName = "size", SeedName = "seed", FillTopName = "fill_top", FillBottomName = "fill_bottom",
        HighlightName = "highlight", RaisedName = "raised", RimTintName = "rim_tint", RimWidthName = "rim_width", GlowColorName = "glow_color",
        GlowSizeName = "glow_size";

    private static readonly ShaderMaterial?[] KindMaterials = new ShaderMaterial?[3];
    private static Shader? _shader;
    private static float _opacity = 1f;

    private Control? _host;
    private float _margin;

    /// <summary>The material of a frame tuned by hand; null while it shares its kind's.</summary>
    private ShaderMaterial? _own;

    // The parameters the room round the frame follows.
    private float _shadow = 14f;
    private Vector2 _shadowOffset = new(0, 4);
    private float _glow;

    // The fill at full opacity, top and bottom; the rim's light and width at rest; the rim's tint.
    private Color _fillTop = new(0.068f, 0.07f, 0.076f, 0.96f);
    private Color _fillBottom = new(0.052f, 0.054f, 0.06f, 0.96f);
    private float _highlight = 1f;
    private float _rimWidth = 1.5f;
    private Color? _tint;
    private float _tintAmount;

    // What the canvas item was last given (null: not yet), so a redraw that changes nothing sets nothing.
    private Vector2? _sentSize;
    private Color? _sentFillTop, _sentFillBottom, _sentRimTint, _sentGlowColor;
    private float? _sentHighlight, _sentRaised, _sentRimWidth;
    private readonly float _seed;

    public BevelFrame() : this(BevelKind.Panel)
    {
    }

    public BevelFrame(BevelKind kind)
    {
        Kind = kind;
        Material = MaterialOf(kind);
        ShowBehindParent = true;
        Apply(kind);
        _seed = (float)GD.RandRange(0.0, 100.0);
        SetInstanceShaderParameter(SeedName, _seed);
    }

    /// <summary>The frames' opacity changed (<see cref="Opacity"/>).</summary>
    private static event Action? OpacityChanged;

    /// <summary>How opaque every frame's fill is, 0 to 1 (the interface setting); the rim and the shadow stay.</summary>
    public static float Opacity
    {
        get => _opacity;
        set
        {
            value = Math.Clamp(value, 0f, 1f);
            if (Math.Abs(_opacity - value) < 0.001f)
            {
                return;
            }

            _opacity = value;
            OpacityChanged?.Invoke();
        }
    }

    public BevelKind Kind { get; }

    /// <summary>
    /// The fill's own opacity in place of the interface setting's (<see cref="Opacity"/>): a window, a dialog or a tooltip is not see-through
    /// whatever the HUD's panels are; null follows the setting.
    /// </summary>
    public float? OwnOpacity
    {
        get => _ownOpacity;
        set
        {
            if (_ownOpacity == value)
            {
                return;
            }

            _ownOpacity = value;
            Refresh();
        }
    }

    private float? _ownOpacity;

    /// <summary>The rim's and glow's colour while the toggle button it lies behind is on (a selected hero: the player's colour).</summary>
    public Color? SelectedTint { get; set; }

    /// <summary>Shows the <see cref="SelectedTint"/> whatever the host's state (a picked row that is no toggle button: the style sample's).</summary>
    public bool Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            Refresh();
        }
    }

    private bool _selected;

    /// <summary>A frame of <paramref name="kind"/> behind <paramref name="host"/>.</summary>
    public static BevelFrame Behind(Control host, BevelKind kind)
    {
        var frame = new BevelFrame(kind);
        host.AddChild(frame);
        return frame;
    }

    /// <summary>The rim in <paramref name="colour"/> (<paramref name="amount"/> of it), keeping its light and shade: a town's owner, the turn's player.</summary>
    public void Tint(Color? colour, float amount = 0.7f)
    {
        if (_tint == colour && _tintAmount == amount)
        {
            return;
        }

        _tint = colour;
        _tintAmount = amount;
        Refresh();
    }

    /// <summary>Sets one of the shader's parameters on this frame alone (the style sample's sliders).</summary>
    public void SetParameter(string name, Variant value)
    {
        switch (name)
        {
            case "highlight":
                _highlight = value.AsSingle();
                break;
            case "rim_width":
                _rimWidth = value.AsSingle();
                break;
            case "glow_size":
                _glow = value.AsSingle();
                SetInstanceShaderParameter(GlowSizeName, _glow);
                break;
            default:
                Own().SetShaderParameter(name, value);
                _shadow = name == "shadow_size" ? value.AsSingle() : _shadow;
                _shadowOffset = name == "shadow_offset" ? value.AsVector2() : _shadowOffset;
                break;
        }

        UpdateMargin();
        Refresh();
    }

    /// <summary>A uniform fill in place of the kind's gradient and grain (the style sample's variants).</summary>
    public void SetFill(Color fill)
    {
        _fillTop = _fillBottom = fill;
        Own().SetShaderParameter("grain", 0f);
        Refresh();
    }

    public override void _EnterTree()
    {
        _host = GetParent() as Control;
        if (_host is not null)
        {
            _host.Resized += OnResized;
            _host.Draw += Refresh; // a button's state shows at its redraw (hover, press, toggle, disable)
            _host.FocusEntered += Refresh; // and the keyboard's or the controller's focus
            _host.FocusExited += Refresh;
        }

        OpacityChanged += Refresh;
        OnResized();
        Refresh();
    }

    public override void _ExitTree()
    {
        OpacityChanged -= Refresh;
        if (_host is not null)
        {
            _host.Resized -= OnResized;
            _host.Draw -= Refresh;
            _host.FocusEntered -= Refresh;
            _host.FocusExited -= Refresh;
        }

        _host = null;
    }

    public override void _Draw()
    {
        if (_host is null)
        {
            return;
        }

        var size = _host.Size;
        DrawRect(new Rect2(-_margin, -_margin, size.X + (2 * _margin), size.Y + (2 * _margin)), Colors.White);
    }

    /// <summary>The material every frame of <paramref name="kind"/> shares: the kind's shadow, corners, bevel and rim light.</summary>
    private static ShaderMaterial MaterialOf(BevelKind kind)
    {
        if (KindMaterials[(int)kind] is { } made)
        {
            return made;
        }

        _shader ??= GD.Load<Shader>(ShaderPath);
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("radius", 6f);
        switch (kind)
        {
            case BevelKind.Button:
                material.SetShaderParameter("shadow_size", 7f);
                material.SetShaderParameter("shadow_offset", new Vector2(0, 2));
                material.SetShaderParameter("corner_falloff", 30f);
                material.SetShaderParameter("bevel_width", 4f);
                material.SetShaderParameter("bevel_strength", 0.04f);
                break;
            case BevelKind.Slot:
                material.SetShaderParameter("rim_lit", new Color(0.55f, 0.55f, 0.58f));
                material.SetShaderParameter("inner_shadow_strength", 0.6f);
                material.SetShaderParameter("shadow_size", 0f);
                material.SetShaderParameter("shadow_color", new Color(0, 0, 0, 0));
                material.SetShaderParameter("corner_falloff", 40f);
                break;
        }

        return KindMaterials[(int)kind] = material;
    }

    /// <summary>This frame's own material, a copy of its kind's, made at the first parameter set by hand.</summary>
    private ShaderMaterial Own()
    {
        if (_own is null)
        {
            _own = (ShaderMaterial)MaterialOf(Kind).Duplicate();
            Material = _own;
            // The instance uniforms again, for the new material.
            (_sentSize, _sentFillTop, _sentFillBottom, _sentRimTint, _sentGlowColor) = (null, null, null, null, null);
            (_sentHighlight, _sentRaised, _sentRimWidth) = (null, null, null);
            SetInstanceShaderParameter(SeedName, _seed);
            if (_glow > 0)
            {
                SetInstanceShaderParameter(GlowSizeName, _glow);
            }

            OnResized();
        }

        return _own;
    }

    private void OnResized()
    {
        if (_host is not null && _sentSize != _host.Size)
        {
            _sentSize = _host.Size;
            SetInstanceShaderParameter(SizeName, _host.Size);
        }

        QueueRedraw();
    }

    /// <summary>Puts the fill's opacity, the tint and the host button's state into the shader.</summary>
    private void Refresh()
    {
        var button = _host as BaseButton;
        var mode = button?.GetDrawMode() ?? BaseButton.DrawMode.Normal;
        var toggle = button is { ToggleMode: true };
        var on = toggle && button!.ButtonPressed;
        var disabled = mode == BaseButton.DrawMode.Disabled;
        var hover = !disabled && mode is BaseButton.DrawMode.Hover or BaseButton.DrawMode.HoverPressed;
        var held = Kind == BevelKind.Button && !toggle && mode is BaseButton.DrawMode.Pressed or BaseButton.DrawMode.HoverPressed;

        var opacity = Kind == BevelKind.Button ? Math.Max(_opacity, ButtonMinOpacity) : _opacity;
        var lift = hover ? 0.035f : 0f;
        Send(FillTopName, ref _sentFillTop, Lighter(_fillTop, lift, _ownOpacity ?? (_fillTop.A * opacity)));
        Send(FillBottomName, ref _sentFillBottom, Lighter(_fillBottom, lift, _ownOpacity ?? (_fillBottom.A * opacity)));
        Send(HighlightName, ref _sentHighlight, _highlight * (disabled ? 0.55f : hover ? 1.4f : 1f));
        // A grouped choice stays pressed while hover and focus move between alternatives (ADR-692).
        var chosen = on && button?.ButtonGroup is not null;
        Send(RaisedName, ref _sentRaised, Kind == BevelKind.Slot || held || chosen ? -1f : 1f);
        RefreshRim(on || _selected || _host is ISelectionHighlight { Highlighted: true });
    }

    /// <summary>The selected rim takes priority over keyboard focus and the frame's own tint.</summary>
    private void RefreshRim(bool selected)
    {
        // The focus the keyboard or the controller moved here (not a click's, which Godot hides): a bright rim and a soft glow, so the place is
        // seen on a slot or an artifact tile too, whose own boxes draw no focus (ADR-460).
        var focused = !selected && _host is { } owner && owner.HasFocus(ignoreHiddenFocus: true);
        var lit = selected || focused;
        var tint = lit ? HighlightColour() : _tint;
        Send(RimTintName, ref _sentRimTint, tint is { } t ? t with { A = lit ? 1f : _tintAmount } : new Color(0, 0, 0, 0));
        Send(RimWidthName, ref _sentRimWidth, lit ? Math.Max(_rimWidth, HighlightWidth) : _rimWidth);
        Send(GlowColorName, ref _sentGlowColor, lit && tint is { } glow ? glow with { A = 0.6f } : new Color(0, 0, 0, 0));
        if (lit && _glow < 12f)
        {
            _glow = 12f;
            SetInstanceShaderParameter(GlowSizeName, _glow);
            UpdateMargin();
        }
    }

    private Color HighlightColour() =>
        UiTheme.HighContrast ? UiTheme.BorderBright : SelectedTint ??
            (_host is { } host && host.HasThemeColorOverride(UiTheme.SelectionColor)
                ? host.GetThemeColor(UiTheme.SelectionColor) : UiTheme.Accent);

    /// <summary>A colour as a plain vector: an instance uniform given a <see cref="Color"/> takes it as sRGB and makes it linear.</summary>
    private void Send(StringName name, ref Color? sent, Color value)
    {
        if (sent != value)
        {
            sent = value;
            SetInstanceShaderParameter(name, new Vector4(value.R, value.G, value.B, value.A));
        }
    }

    private void Send(StringName name, ref float? sent, float value)
    {
        if (sent != value)
        {
            sent = value;
            SetInstanceShaderParameter(name, value);
        }
    }

    private static Color Lighter(Color colour, float lift, float alpha) => new(colour.R + lift, colour.G + lift, colour.B + lift, alpha);

    /// <summary>The kind's rim width, fill and the room its shadow takes (its material holds the rest, <see cref="MaterialOf"/>).</summary>
    private void Apply(BevelKind kind)
    {
        switch (kind)
        {
            case BevelKind.Panel:
                _rimWidth = 1.5f;
                break;
            case BevelKind.Button:
                _rimWidth = 1.3f;
                _fillTop = new Color(0.085f, 0.088f, 0.096f, 0.97f);
                _fillBottom = new Color(0.066f, 0.068f, 0.075f, 0.97f);
                _shadow = 7f;
                _shadowOffset = new Vector2(0, 2);
                break;
            case BevelKind.Slot:
                _rimWidth = 1.2f;
                _fillTop = new Color(0.038f, 0.04f, 0.045f, 0.92f);
                _fillBottom = new Color(0.05f, 0.052f, 0.058f, 0.92f);
                _shadow = 0f;
                break;
        }

        UpdateMargin();
    }

    private void UpdateMargin()
    {
        _margin = Math.Max(_shadow + Math.Max(Math.Abs(_shadowOffset.X), Math.Abs(_shadowOffset.Y)), _glow) + 2;
        QueueRedraw();
    }
}
