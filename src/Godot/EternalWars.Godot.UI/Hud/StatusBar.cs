using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The status bar (ADR-186, ADR-204, ADR-309): a narrow stripe along the bottom of the screen, as wide as the screen up to 16:9 and a centred
/// 16:9 width on a wider screen. On the left the subject: the icon and name of what the pointer is over (a HUD control's icon and label, or
/// the map's cell through <see cref="ShowSubject"/>), then a divider; then the detail (<see cref="Message"/>): the subject's description (a
/// control's tooltip, the map's wording by ownership) while the pointer is over it, else the latest message; the hotkey hints are the first.
/// A control that has only its name leaves the detail empty, without the divider, so that no message reads as its description (ADR-757).
/// The detail is always one line. A short tooltip shows only here, without its popup over the HUD; a long one keeps its popup.
/// On the right the calendar (the adventure map's, ADR-225), then <see cref="RightReserve"/> left free for the app's menu button
/// (<see cref="MenuSlot"/>). The resources are on the adventure map's top bar (<see cref="ResourceTopBar"/>). The adventure map, the battle
/// and the screens before a game each have one.
/// </summary>
public partial class StatusBar : PanelContainer
{
    /// <summary>The bar's height: one line of text with its icons.</summary>
    public const float Height = 32;

    /// <summary>The width of the menu button on the bar's right end.</summary>
    public const float MenuButtonWidth = Height + 8; // a square icon button (ADR-204)

    /// <summary>The widest the bar gets, as a share of the screen's height: 16:9.</summary>
    private const float MaxAspect = 16f / 9f;

    private readonly HBoxContainer _subject = new() { Name = "Subject", Visible = false, MouseFilter = MouseFilterEnum.Ignore };

    private readonly TextureRect _subjectIcon = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(UiIcons.StatusBarSize, UiIcons.StatusBarSize),
        MouseFilter = MouseFilterEnum.Ignore,
    };

    private readonly Label _subjectName = new() { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The subject's icon and name, and the description it came with: what the pointer was last over.</summary>
    private (Texture2D? Icon, string? Name, string? Detail, (ResourceSet Cost, ResourceSet Treasury)? Price) _hover;
    private readonly CostLabel _price = new() { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private (string Tip, string Language, string Subject, string Detail) _inspection;
    private bool _describePending;
    private Callable _describeHover;

    /// <summary>The subject's name, as shown (empty when there is none).</summary>
    public string Subject => _subject.Visible ? _subjectName.Text : "";

    /// <summary>The subject was last set by the pointer over a HUD control (or over none of them), not by <see cref="ShowSubject"/>.</summary>
    public bool ControlSubject { get; private set; }

    /// <summary>A control laid over the whole screen to take clicks (ADR-754): the pointer over it is over the map, not over a control.</summary>
    public Control? Cover { get; set; }

    /// <summary>The detail: the latest message or the subject's description; the HUD and the map input write their messages here.</summary>
    public Label Message { get; } = new()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        VerticalAlignment = VerticalAlignment.Center,
        ClipText = true,
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        MaxLinesVisible = 1, // a message with a line break stays on the bar's one line
        MouseFilter = MouseFilterEnum.Pass,
    };

    /// <summary>Room kept free below the bar (the replay viewer's bar, ADR-164).</summary>
    public float BottomOffset
    {
        get => _bottomOffset;
        set
        {
            _bottomOffset = value;
            if (IsInsideTree())
            {
                Place();
            }
        }
    }

    private float _bottomOffset;

    /// <summary>Match the edges of a full-screen panel covering the adventure map.</summary>
    internal bool FullWidth
    {
        get;
        set
        {
            field = value;
            if (IsInsideTree())
            {
                Place();
            }
        }
    }

    /// <summary>Width kept free at the bar's right end, for the menu button the app puts there.</summary>
    public float RightReserve { get; set; }

    /// <summary>Where the menu button goes on a bar at the bottom edge of <paramref name="screen"/>: its right end, <see cref="MenuButtonWidth"/> wide.</summary>
    public static Rect2 MenuSlot(Vector2 screen)
    {
        var bar = Bounds(screen, 0);
        return new Rect2(bar.End.X - MenuButtonWidth, bar.Position.Y, MenuButtonWidth, Height);
    }

    /// <summary>The bar's place on <paramref name="screen"/>, <paramref name="bottomOffset"/> above the bottom edge.</summary>
    public static Rect2 Bounds(Vector2 screen, float bottomOffset, bool fullWidth = false)
    {
        var width = fullWidth ? screen.X : Math.Min(screen.X, screen.Y * MaxAspect);
        return new Rect2((screen.X - width) / 2, screen.Y - bottomOffset - Height, width, Height);
    }

    /// <param name="calendar">The game whose calendar shows on the right (<see cref="CalendarLabel"/>, ADR-225): the adventure map's bar; null for
    /// none (the battle, the screens before a game).</param>
    public void Bind(GameSession? calendar)
    {
        Name = "StatusBar";
        var style = UiTheme.Box(UiTheme.Background, UiTheme.Border, 2, borderWidth: 0);
        style.BorderWidthTop = 2;
        style.ContentMarginLeft = style.ContentMarginRight = UiSpacing.Gap;
        UiFrames.Bevel(this, BevelKind.Panel, UiFrames.Bar(UiSpacing.Gap) ?? (StyleBox)style); // the HUD's bevelled panel (ADR-310)
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Section);
        AddChild(row);
        _subject.AddThemeConstantOverride("separation", UiSpacing.Cell);
        _subject.AddChild(_subjectIcon);
        _subject.AddChild(_subjectName);
        var divider = new VSeparator { MouseFilter = MouseFilterEnum.Ignore };
        _subject.AddChild(divider);
        Message.Draw += () => divider.SelfModulate = Message.Text.Length > 0 ? Colors.White : Colors.Transparent; // the label redraws with its text
        row.AddChild(_subject);
        row.AddChild(_price);
        row.AddChild(Message);
        if (calendar is not null)
        {
            var date = new CalendarLabel();
            row.AddChild(date);
            date.Bind(calendar);
        }

        if (RightReserve > 0)
        {
            row.AddChild(new Control { CustomMinimumSize = new Vector2(RightReserve - UiSpacing.Section, 0), MouseFilter = MouseFilterEnum.Ignore });
        }
    }

    /// <summary>
    /// Shows what the pointer is over: <paramref name="name"/> (after <paramref name="icon"/>) as the subject, null for nothing; and
    /// <paramref name="detail"/>, its description, as the detail, covering the latest message at once, with nothing if it is empty; null
    /// leaves the message. A description leaves with its subject: the latest message (at first the hotkey hints) shows again, unless a newer
    /// one replaced the description meanwhile.
    /// </summary>
    public void ShowSubject(string? name, string? detail = null, Texture2D? icon = null)
    {
        if (name is not null)
        {
            _describePending = false; // a town plot supplied its own description for this event
        }
        ControlSubject = false;
        Show(name, detail, icon);
    }

    private void Show(string? name, string? detail, Texture2D? icon, (ResourceSet Cost, ResourceSet Treasury)? price = null)
    {
        if (string.IsNullOrEmpty(name))
        {
            (name, icon) = (null, null);
        }

        if (_hover == (icon, name, detail, price))
        {
            return;
        }

        if (_described is null || Message.Text != _described)
        {
            (_message, _described) = (Message.Text, null); // the detail is a message, not the last subject's description
        }

        _hover = (icon, name, detail, price);
        _price.Visible = price.HasValue;
        if (price is { } quote)
        {
            _price.Show(quote.Cost, quote.Treasury, size: UiIcons.StatusBarSize);
        }
        _subject.Visible = name is not null;
        _subjectName.Text = name ?? "";
        _subjectIcon.Texture = icon;
        _subjectIcon.Visible = icon is not null;
        if (detail is not null)
        {
            // One line, whatever the description: a second would make the line taller and move what is on it.
            Message.Text = _described = string.Join(" · ", detail.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
        else if (_described is not null)
        {
            (Message.Text, _described) = (_message, null);
        }
    }

    /// <summary>
    /// Another player takes the screen (hot-seat): what the last one pointed at and the messages about their moves go, and <paramref name="message"/>
    /// is the latest. A control still under the pointer is described again, in the next player's words.
    /// </summary>
    public void StartAgain(string message)
    {
        ShowSubject(null);
        Message.Text = message;

        // Twice deferred: after the HUD's parts, which show the next player's things at the frame's end.
        Callable.From(() =>
        {
            if (IsInstanceValid(this) && IsInsideTree() && !_describePending)
            {
                _describePending = true;
                _describeHover.CallDeferred();
            }
        }).CallDeferred();
    }

    /// <summary>The latest message, also while a subject's description covers it.</summary>
    public string LatestMessage => _described is not null && Message.Text == _described ? _message : Message.Text;

    /// <summary>The message a subject's description covers while the pointer is over it.</summary>
    private string _message = "";

    /// <summary>The description in the detail, null when the detail is a message.</summary>
    private string? _described;

    public override void _EnterTree()
    {
        _describeHover = Callable.From(DescribeHover);
        GetViewport().SizeChanged += Place; // not _Ready: the adventure HUD moves the bar to another layer (ADR-204)
        GetViewport().GuiFocusChanged += DescribeControl;
        TreeWatch.Add<PopupPanel>(HideShortTip);
        Place();
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= Place;
        GetViewport().GuiFocusChanged -= DescribeControl;
        TreeWatch.Remove<PopupPanel>(HideShortTip);
    }

    /// <summary>A control's label (an icon-only button's, ADR-204) and tooltip go to the status line as the pointer comes over it.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion && IsVisibleInTree() && !_describePending)
        {
            // _Input runs before GUI picking and MouseEntered (which builds lazy tooltips).
            _describePending = true;
            _describeHover.CallDeferred();
        }
    }

    private void DescribeHover()
    {
        if (!_describePending || !IsInsideTree())
        {
            return;
        }

        _describePending = false;
        if (GetViewport().GuiGetHoveredControl() is { } control && control != Cover)
        {
            DescribeControl(control);
        }
        else if (ControlSubject)
        {
            ShowSubject(null);
        }
    }

    internal void DescribeControl(Control control)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        ControlSubject = true;
        for (Node? node = control; node is Control item; node = item.GetParent())
        {
            if (item is BuildingTile { HoverPrice: { } price } tile)
            {
                Show(Texts.Shown(tile.AccessibilityName), Texts.Shown(tile.TooltipText), null, price);
                return;
            }

            var (label, tip) = UiIcons.StatusParts(item);
            if (label.Length > 0 || tip.Length > 0)
            {
                tip = Texts.Shown(tip);
                if (tip.Length > 0 && InfoWindowExtensions.Registered(item))
                {
                    // Repeated motion over an army slot should neither split its sheet nor copy its heading each frame.
                    if (_inspection.Tip != tip || _inspection.Language != Texts.Language)
                    {
                        var brief = IsShort(tip);
                        var subject = !brief && tip.IndexOf('\n') is var end and > 0 and <= ShortTipLength ? tip[..end] : "";
                        _inspection = (tip, Texts.Language, subject, brief ? tip : Texts.Line("info.gesture"));
                    }

                    label = label.Length > 0 ? label : _inspection.Subject;
                    tip = _inspection.Detail;
                }

                Show(Texts.Shown(label), tip, label.Length > 0 ? (item as Button)?.Icon : null);
                return;
            }
        }

        Show(null, null, null); // over a control with nothing to say: the last subject leaves
    }

    /// <summary>A tooltip this short (on one line) the bar shows alone: its popup would only repeat the line, over the HUD.</summary>
    private const int ShortTipLength = 120;

    /// <summary>The most lines a short tooltip has.</summary>
    private const int ShortTipLines = 3;

    /// <summary>Godot's tooltip popup: a panel of this theme type, added under the control whose tooltip it shows.</summary>
    private const string TooltipPanelType = "TooltipPanel";

    /// <summary>
    /// Judge the displayed translation, not the length of its key. Long tooltips keep their popups.
    /// </summary>
    private void HideShortTip(PopupPanel popup)
    {
        if (popup.ThemeTypeVariation != TooltipPanelType || popup.GetParent() is not Control owner
            || !IsVisibleInTree() || !IsShort(Texts.Shown(owner.TooltipText)))
        {
            return;
        }

        // After the viewport shows it, before the frame is drawn; the viewport frees it when the pointer moves on.
        Callable.From(() =>
        {
            if (IsInstanceValid(popup))
            {
                popup.Hide();
            }
        }).CallDeferred();
    }

    private static bool IsShort(string tip)
    {
        var lines = tip.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return lines.Length is > 0 and <= ShortTipLines && string.Join(" · ", lines).Length <= ShortTipLength;
    }

    private void Place()
    {
        var bounds = Bounds(GetViewportRect().Size, BottomOffset, FullWidth);
        Position = bounds.Position;
        Size = bounds.Size;
    }
}
