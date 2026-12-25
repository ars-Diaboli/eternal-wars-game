using EternalWars.Core.Domain.Magic;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Books;

/// <summary>
/// A spell book drawn as an open book (ADR-493, ADR-675), as the adventure map, the hero screen and the battle show it: a tooled leather cover
/// with brass corners and two parchment pages (<c>shaders/ui_spellbook.gdshader</c>, or the painted pieces of spellbook-prompts.md), six spells
/// on the left page in two columns, each its picture in a gilded frame (its rank on a badge at the corner), its name and its level, rank and
/// cost in ink. The right page shows the inspected spell's details and refusal, when any, in a bounded scroll. The
/// categories (all, world map, offensive, buffs, debuffs, summoning; <see cref="SpellCategories"/>) are leather tabs on the top edge; the
/// chapters (every spell together, the six schools, the warcries) are silk bookmarks in the schools' colours on the right edge, always all
/// eight, faded where the open category has nothing. A page shows its chapter's lines under the open tab. The lifted corners at the bottom, the arrow keys, Page Up and Down and the mouse wheel turn the pages; the
/// pages fade across as they turn. The mana there is now is on a small brass plaque at the foot; the wax seal at the top right, or a click
/// beside the book, closes it. The book opens with a short rise and keeps its tab, chapter and page while its content changes under it.
/// The whole book is laid out at one size and scaled to fit the screen.
/// </summary>
public partial class SpellBookView : Control
{
    /// <summary>The book's cover, in its own pixels.</summary>
    private static readonly Vector2 BookSize = new(1200, 780);

    /// <summary>The top sheet of the pages: x0, y0, x1, y1 (as the shader's <c>page_rect</c>).</summary>
    private static readonly Rect2 Sheet = new(46, 40, 1108, 694);

    /// <summary>Where the book's corner lies in the laid-out canvas, and the canvas' size (room for the tabs, bookmarks and plaque round it).</summary>
    private static readonly Vector2 BookAt = new(60, 64);

    private static readonly Vector2 CanvasSize = new(1350, 900);

    /// <summary>The room the shader leaves round the cover for its shadow.</summary>
    private const float ShadowRoom = 40;

    private const int PerPage = 6;

    /// <summary>A category tab's width, and the step from one to the next.</summary>
    private const float TabWidth = 170;

    private const float TabStep = 180;

    private const string ShaderPath = "res://shared/shaders/ui_spellbook.gdshader";

    private static Shader? _shader;

    private readonly ColorRect _backdrop = new() { Color = UiTheme.WindowDim, MouseFilter = MouseFilterEnum.Stop };
    private readonly Control _canvas = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly OptionButton _tier = new();
    private readonly Control _tabs = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly ColorRect _cover = new() { MouseFilter = MouseFilterEnum.Stop };
    private readonly Control _pages = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Control _bookmarks = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly PageCurl _back = new(left: true);
    private readonly PageCurl _forward = new(left: false);
    private readonly ManaPlaque _plaque = new();
    private readonly BookSeal _seal = new();
    private readonly Label _message = SpellBookArt.Text("", UiFonts.Body, UiFonts.CompactBodySize, SpellBookArt.InkRed);
    private SpellBookContent? _content;
    private IReadOnlyList<SpellBookChapter> _chapterList = [];
    private int _tab;
    private int _chapter;
    private int _spread;
    private Tween? _turning;

    public SpellBookView()
    {
        Name = "SpellBook";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_backdrop);
        _backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _backdrop.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                CloseRequested?.Invoke(); // a click beside the book closes it
            }
        };
        AddChild(_canvas);
        _canvas.Size = CanvasSize;
        // The painted pieces are drawn three to four times smaller than they are, and are imported with mipmaps for it (ADR-493).
        _canvas.TextureFilter = TextureFilterEnum.LinearWithMipmaps;

        // Behind the cover, so it hides the tabs' lower ends: they stand up from under its top edge.
        _canvas.AddChild(_tabs);
        _shader ??= GD.Load<Shader>(ShaderPath);
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("size", BookSize);
        material.SetShaderParameter("margin", ShadowRoom);
        material.SetShaderParameter("page_rect", new Vector4(Sheet.Position.X, Sheet.Position.Y, Sheet.End.X, Sheet.End.Y));
        if (SpellBookArt.LeatherTexture is { } leather)
        {
            material.SetShaderParameter("has_leather_art", true);
            material.SetShaderParameter("leather_art", leather);
        }

        if (SpellBookArt.Page is { } page)
        {
            material.SetShaderParameter("has_page_art", true);
            material.SetShaderParameter("page_art", page);
        }

        material.SetShaderParameter("has_corner_art", SpellBookArt.Corner is not null);
        _cover.Material = material;
        _cover.Position = BookAt - new Vector2(ShadowRoom, ShadowRoom);
        _cover.Size = BookSize + new Vector2(ShadowRoom * 2, ShadowRoom * 2);
        _cover.GuiInput += Wheel;
        _canvas.AddChild(_cover);
        AddCorners();

        _canvas.AddChild(_pages);
        _pages.AddChild(_message);
        _pages.Position = BookAt;
        _pages.Size = BookSize;
        foreach (var (curl, step) in new[] { (_back, -1), (_forward, 1) })
        {
            curl.Pressed += () => Turn(step);
            _canvas.AddChild(curl);
        }

        _back.Position = BookAt + new Vector2(Sheet.Position.X, Sheet.End.Y - PageCurl.CurlSize.Y);
        _forward.Position = BookAt + Sheet.End - PageCurl.CurlSize;
        _canvas.AddChild(_bookmarks);
        _canvas.AddChild(_plaque);
        _plaque.Position = BookAt + new Vector2((BookSize.X - ManaPlaque.PlaqueSize.X) / 2, BookSize.Y - 30);
        _canvas.AddChild(_tier);
        _tier.Position = BookAt + new Vector2(158, BookSize.Y - 36);
        _tier.CustomMinimumSize = UiSizes.Size(148, 36);
        _tier.ItemSelected += _ =>
        {
            _spread = 0;
            _message.Text = "";
            BuildBookmarks();
            BuildPages();
        };
        _canvas.AddChild(_seal);
        _seal.Position = BookAt + new Vector2(BookSize.X - BookSeal.SealSize.X + 14, -24);
        _seal.Pressed += () => CloseRequested?.Invoke();
        Resized += Fit;
        Visible = false;
    }

    /// <summary>The seal, or a click beside the book: its host closes it.</summary>
    public event Action? CloseRequested;

    /// <summary>The dimmed screen behind the book; off where the host dims it itself.</summary>
    public bool Backdrop
    {
        get => _backdrop.Color.A > 0;
        set => _backdrop.Color = value ? UiTheme.WindowDim : Colors.Transparent;
    }

    /// <summary>
    /// Shows <paramref name="content"/>: opens the book (with its rise) when it was closed, at every spell when its owner changed; redraws
    /// only when what it shows changed, keeping the tab, the chapter and the page.
    /// </summary>
    public void Show(SpellBookContent content)
    {
        var opening = !Visible;
        if (!opening && _content?.Key == content.Key)
        {
            return;
        }

        var owner = _content?.Owner != content.Owner;
        _content = content;
        _chapterList =
        [
            new SpellBookChapter(Texts.Line("book.spell-book.all-spells"), SpellBookArt.AllChapters,
                UiIcons.Get(UiIcon.Spells, HeroSpellBook.EmblemSize), [.. content.Chapters.Where(c => c.Spells).SelectMany(c => c.Entries)]),
            .. content.Chapters,
        ];
        if (owner)
        {
            // A new owner's book opens at every spell, or at the first chapter with anything (a hero of Primal Fury's warcries).
            _tab = 0;
            _tier.Clear();
            _chapter = Math.Max(0, _chapterList.ToList().FindIndex(c => c.Entries.Count > 0));
            _spread = 0;
            _message.Text = "";
        }

        var chosenTier = _tier.GetSelectedId();
        _tier.Clear();
        _tier.AddItem(Texts.Key("book.all-tiers"), 0);
        foreach (var level in _chapterList.SelectMany(c => c.Entries).Select(e => e.Tier).Where(t => t > 0).Distinct().Order())
        {
            _tier.AddItem(Texts.Line("book.tier", ("tier", level)), level);
        }

        _tier.Select(Math.Max(0, _tier.GetItemIndex(chosenTier)));
        _tier.Visible = _tier.ItemCount > 1;
        _tab = Math.Clamp(_tab, 0, content.Categories.Count);
        _plaque.Show(content.Mana, content.Note);
        Rebuild();
        if (opening)
        {
            _message.Text = "";
            Visible = true;
            Fit();
            Rise();
        }
    }

    /// <summary>A line in red ink at the foot of the right page (a refusal); empty clears it.</summary>
    public void ShowMessage(string text) => _message.Text = text;

    public void Close()
    {
        _turning?.Kill();
        _pages.Modulate = Colors.White; // closed while a page turned: the next opening shows them whole and in place
        _pages.Position = BookAt;
        Visible = false;
    }

    /// <summary>Turns a spread back (−1) or forward (1), as the arrow keys do; for a host that takes the arrows first (the hero screen's focus).</summary>
    public void TurnPage(int step) => Turn(step);

    internal void FocusFirstSpell()
    {
        Button? first = _pages.GetChildren().OfType<SpellCell>().FirstOrDefault();
        (first ?? _tier).GrabFocus();
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!Visible || @event is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        var step = key.Keycode switch
        {
            Key.Left or Key.Pageup => -1,
            Key.Right or Key.Pagedown => 1,
            _ => 0,
        };
        if (step != 0)
        {
            Turn(step);
            GetViewport().SetInputAsHandled();
        }
    }

    private void Wheel(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel)
        {
            Turn(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
            _cover.AcceptEvent();
        }
    }

    /// <summary>The book as large as fits the screen, never larger than laid out, in the middle.</summary>
    private void Fit()
    {
        var room = Size == Vector2.Zero ? GetViewportRect().Size : Size;
        var scale = Math.Min(1f, Math.Min(room.X * 0.97f / CanvasSize.X, room.Y * 0.97f / CanvasSize.Y));
        _canvas.PivotOffset = CanvasSize / 2; // scaled about its middle, which stays in the screen's
        _canvas.Scale = new Vector2(scale, scale);
        _canvas.Position = ((room - CanvasSize) / 2).Floor();
    }

    /// <summary>The book rises into place as it opens.</summary>
    private void Rise()
    {
        _canvas.Modulate = new Color(_canvas.Modulate, 0f);
        var scale = _canvas.Scale;
        if (!ScreenMotion.Full)
        {
            _canvas.Modulate = Colors.White;
            ScreenMotion.Enter(_canvas, 0.16);
            return;
        }

        _canvas.Scale = scale * 0.96f;
        var tween = CreateTween().SetParallel().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(_canvas, "modulate:a", 1f, 0.16f);
        tween.TweenProperty(_canvas, "scale", scale, 0.2f);
    }

    /// <summary>The open tab's category; null for every kind.</summary>
    private SpellCategory? Category => _tab > 0 && _content is { } content ? content.Categories[_tab - 1] : null;

    private SpellBookChapter? OpenChapterOf => _chapterList.Count == 0 ? null : _chapterList[Math.Clamp(_chapter, 0, _chapterList.Count - 1)];

    /// <summary>A chapter's lines under the open tab.</summary>
    private List<SpellBookEntry> Entries(SpellBookChapter? chapter) =>
        chapter is null ? [] : [.. chapter.Entries.Where(e => (_tier.GetSelectedId() <= 0 || e.Tier == _tier.GetSelectedId())
            && (Category is not { } category || e.Category == category))];

    private void Rebuild()
    {
        BuildTabs();
        BuildBookmarks();
        BuildPages();
    }

    private void BuildTabs()
    {
        _tabs.ClearChildren();
        if (_content is not { } content)
        {
            return;
        }

        var titles = content.Categories.Select(SpellCategories.Title).Prepend(Texts.Line("book.spell-book.all")).ToList();
        var left = (BookSize.X - (titles.Count * TabStep) + (TabStep - TabWidth)) / 2;
        for (var i = 0; i < titles.Count; i++)
        {
            var index = i;
            var open = i == _tab;
            var tab = new Button
            {
                Text = titles[i],
                TooltipText = i == 0 ? Texts.Line("book.spell-book.every-kind") : Texts.Line("book.spell-book.only", ("kind", titles[i])),
                FocusMode = FocusModeEnum.None,
                MouseDefaultCursorShape = CursorShape.PointingHand,
            };
            var height = open ? 58 : 48;
            tab.Position = BookAt + new Vector2(left + (i * TabStep), 16 - height);
            tab.Size = new Vector2(TabWidth, height + 14);
            Style(tab, open);
            tab.Pressed += () => OpenTab(index);
            _tabs.AddChild(tab);
        }
    }

    private static void Style(Button tab, bool open)
    {
        foreach (var (state, light) in new[] { ("normal", 0f), ("hover", 0.08f), ("pressed", 0.12f), ("hover_pressed", 0.12f), ("focus", 0f) })
        {
            StyleBox box;
            if (SpellBookArt.Tab is { } art)
            {
                var texture = new StyleBoxTexture { Texture = art, ModulateColor = open ? Colors.White : new Color(0.75f, 0.7f, 0.68f) };
                texture.SetTextureMarginAll(16);
                box = texture;
            }
            else
            {
                var leather = new StyleBoxFlat
                {
                    BgColor = (open ? SpellBookArt.LeatherLight : SpellBookArt.Leather).Lightened(light),
                    BorderColor = open ? SpellBookArt.Gold : SpellBookArt.GoldDark,
                    ShadowColor = new Color(0, 0, 0, 0.45f),
                    ShadowSize = 6,
                };
                leather.SetBorderWidthAll(2);
                leather.CornerRadiusTopLeft = 12;
                leather.CornerRadiusTopRight = 12;
                box = leather;
            }

            box.ContentMarginTop = 6;
            box.ContentMarginBottom = 18;
            tab.AddThemeStyleboxOverride(state, state == "focus" ? new StyleBoxEmpty() : box);
        }

        if (UiFonts.Heading is { } heading)
        {
            tab.AddThemeFontOverride("font", heading);
        }

        tab.AddThemeFontSizeOverride("font_size", UiFonts.PlateNameSize);
        var text = open ? SpellBookArt.Gold : SpellBookArt.Gold.Darkened(0.3f);
        foreach (var colour in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            tab.AddThemeColorOverride(colour, colour == "font_color" ? text : SpellBookArt.Gold.Lightened(0.2f));
        }
    }

    private void BuildBookmarks()
    {
        _bookmarks.ClearChildren();
        for (var i = 0; i < _chapterList.Count; i++)
        {
            var index = i;
            var chapter = _chapterList[i];
            var mark = new Bookmark(chapter.Title, chapter.Colour, chapter.Emblem) { Open = i == _chapter, Faded = Entries(chapter).Count == 0 };
            mark.Position = BookAt + new Vector2(Sheet.End.X - 4, 58 + (i * 72));
            mark.Pressed += () => OpenChapter(index);
            _bookmarks.AddChild(mark);
        }
    }

    private void OpenTab(int index)
    {
        if (index == _tab)
        {
            return;
        }

        var step = index > _tab ? 1 : -1;
        _tab = index;
        _spread = 0;
        Turned(step, Rebuild);
    }

    private void OpenChapter(int index)
    {
        if (index == _chapter)
        {
            return;
        }

        var step = index > _chapter ? 1 : -1;
        _chapter = index;
        _spread = 0;
        Turned(step, () =>
        {
            BuildBookmarks();
            BuildPages();
        });
    }

    private void Turn(int step)
    {
        var entries = Entries(OpenChapterOf).Count;
        var last = Math.Max(0, (entries - 1) / PerPage);
        var spread = Math.Clamp(_spread + step, 0, last);
        if (spread == _spread)
        {
            return;
        }

        _spread = spread;
        Turned(step, BuildPages);
    }

    /// <summary>The pages fade out sliding the way they turn, change, and fade in from the other side.</summary>
    private void Turned(int step, Action change)
    {
        _turning?.Kill();
        _message.Text = "";
        if (!ScreenMotion.Full)
        {
            change();
            _pages.Position = BookAt;
            _pages.Modulate = Colors.White;
            ScreenMotion.Enter(_pages, 0.14);
            return;
        }

        var shift = new Vector2(-18 * step, 0);
        _turning = CreateTween().SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
        _turning.TweenProperty(_pages, "modulate:a", 0f, 0.08f);
        _turning.Parallel().TweenProperty(_pages, "position", BookAt + shift, 0.08f);
        _turning.TweenCallback(Callable.From(() =>
        {
            change();
            _pages.Position = BookAt - shift;
        }));
        _turning.TweenProperty(_pages, "modulate:a", 1f, 0.14f);
        _turning.Parallel().TweenProperty(_pages, "position", BookAt, 0.14f);
    }

    private void BuildPages()
    {
        var refocus = IsVisibleInTree() && GetViewport().GuiGetFocusOwner() is SpellCell cell && _pages.IsAncestorOf(cell);
        _pages.RemoveChild(_message); // kept across the pages
        _pages.ClearChildren(detach: true);
        _pages.AddChild(_message);
        if (OpenChapterOf is not { } chapter)
        {
            return;
        }

        var entries = Entries(chapter);
        var last = Math.Max(0, (entries.Count - 1) / PerPage);
        _spread = Math.Clamp(_spread, 0, last);
        var left = new Rect2(Sheet.Position.X + 54, Sheet.Position.Y + 36, (Sheet.Size.X / 2) - 98, Sheet.Size.Y - 72);
        var right = new Rect2(Sheet.Position.X + (Sheet.Size.X / 2) + 44, left.Position.Y, left.Size.X, left.Size.Y);
        var kind = Category is { } category ? SpellCategories.Title(category) : Texts.Line("book.spell-book.all-kinds");
        var pageEntries = entries.Skip(_spread * PerPage).Take(PerPage).ToList();
        var details = new SpellBookDetails(new Vector2(right.Size.X - 24, right.Size.Y - 92))
        {
            Position = right.Position + new Vector2(12, 66),
        };
        Page(left, chapter.Title, pageEntries, chapter.Colour, chapter.Emblem, (_spread * 2) + 1, details.Show);
        Page(right, Texts.Line("book.details"), [], chapter.Colour, chapter.Emblem, (_spread * 2) + 2);
        _pages.AddChild(details);
        details.Show(pageEntries.FirstOrDefault());
        if (entries.Count == 0)
        {
            var empty = SpellBookArt.Text(Empty(chapter), UiFonts.Body, UiFonts.EmphasisSize, SpellBookArt.InkFaded);
            empty.Position = new Vector2(left.Position.X, left.GetCenter().Y - 30);
            empty.Size = new Vector2(left.Size.X, 60);
            empty.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _pages.AddChild(empty);
        }

        _message.Position = new Vector2(right.Position.X, right.End.Y - 22);
        _message.Size = new Vector2(right.Size.X, 22);
        _message.ClipText = true;
        _message.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _back.Visible = _spread > 0;
        _forward.Visible = _spread < last;
        if (refocus)
        {
            FocusFirstSpell();
        }
    }

    /// <summary>What an empty page says: "No buffs of Light in this book.", "No warcries among the summoning."</summary>
    private string Empty(SpellBookChapter chapter)
    {
        var what = Category switch
        {
            null => Texts.Line("book.spell-book.kind-any"),
            SpellCategory.Buff => Texts.Line("book.spell-book.kind-buffs"),
            SpellCategory.Debuff => Texts.Line("book.spell-book.kind-debuffs"),
            { } category => Texts.Line("book.spell-book.kind-spells", ("kind", EnumNames.InSentence(SpellCategories.Title(category)))),
        };
        if (!chapter.Spells)
        {
            return Category is { } kind ? Texts.Line("book.spell-book.no-warcries-kind", ("kind", EnumNames.InSentence(SpellCategories.Title(kind))))
                : Texts.Line("book.spell-book.no-warcries");
        }

        return _chapter == 0 ? Texts.Line("book.spell-book.no-spells", ("kind", what))
            : Texts.Line("book.spell-book.no-spells-chapter", ("kind", what), ("chapter", chapter.Title));
    }

    /// <summary>A page: its heading over a flourish, up to six spells in two columns of three, its number at its foot.</summary>
    private void Page(
        Rect2 area, string heading, IReadOnlyList<SpellBookEntry> entries, Color colour, Texture2D? emblem, int number, Action<SpellBookEntry>? inspected = null)
    {
        var title = SpellBookArt.Text(heading, UiFonts.Heading, UiFonts.TitleSize, SpellBookArt.Ink);
        title.Position = area.Position;
        title.Size = new Vector2(area.Size.X, 38);
        _pages.AddChild(title);
        var flourish = new Flourish { Position = new Vector2(area.GetCenter().X - (Flourish.FlourishSize.X / 2), area.Position.Y + 40) };
        _pages.AddChild(flourish);
        var gap = new Vector2(area.Size.X - (2 * SpellCell.CellSize.X), 10); // room for the medallions that reach past their frames
        for (var i = 0; i < entries.Count; i++)
        {
            var cell = new SpellCell(entries[i], colour, emblem)
            {
                Position = area.Position + new Vector2((i % 2) * (SpellCell.CellSize.X + gap.X), 66 + ((i / 2) * (SpellCell.CellSize.Y + gap.Y))),
            };
            if (inspected is not null)
            {
                cell.Inspected += inspected;
            }

            _pages.AddChild(cell);
        }

        var folio = SpellBookArt.Text($"— {number} —", UiFonts.Heading, UiFonts.CaptionSize, SpellBookArt.InkFaded);
        folio.Position = new Vector2(area.Position.X, area.End.Y + 2);
        folio.Size = new Vector2(area.Size.X, 22);
        _pages.AddChild(folio);
    }

    /// <summary>The painted brass corners, when they exist: the top-left one turned for the others.</summary>
    private void AddCorners()
    {
        if (SpellBookArt.Corner is not { } corner)
        {
            return;
        }

        var side = new Vector2(84, 84);
        foreach (var (x, y) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            var piece = new TextureRect
            {
                Texture = corner,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                FlipH = x,
                FlipV = y,
                MouseFilter = MouseFilterEnum.Ignore,
                Size = side,
                Position = BookAt + new Vector2(x ? BookSize.X - side.X : 0, y ? BookSize.Y - side.Y : 0),
            };
            _canvas.AddChild(piece);
        }
    }
}
