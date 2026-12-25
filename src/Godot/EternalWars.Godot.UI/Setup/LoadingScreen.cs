using Godot;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Godot.UI.Setup;

/// <summary>ADR-642. Draw milestones directly so even a synchronous session replacement can present them
/// without processing input, timers or commands on a partially bound game.</summary>
public partial class LoadingScreen : CanvasLayer
{
    private const string WarCouncil = "res://shared/textures/ui/backgrounds/bg_war_council.png";
    private const string Necropolis = "res://shared/textures/ui/backgrounds/bg_necropolis.png";

    /// <summary>
    /// The shade that keeps the lines readable over the painting, by height. Drawn as corner colours, not as a gradient texture: Godot fills one
    /// in only at the end of a frame, and a draw forced before that shows the engine's black and purple stand-in over the whole screen.
    /// </summary>
    private static readonly (float Height, Color Shade)[] Wash =
        [(0f, new("070b1000")), (0.48f, new("070b100a")), (0.76f, new("070b10da")), (0.96f, new("070b10ef")), (1f, new("070b10ef"))];

    private static readonly string[] Tips = [Texts.Key("loading.tip-roads"), Texts.Key("loading.tip-wood"), Texts.Key("loading.tip-hero")];

    private readonly Control _surface = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private Rid _painting;
    private Texture2D? _picture;
    private bool _resume;
    private Font _body = null!;
    private Font _heading = null!;
    private Tween? _fade;
    private string _title = "";
    private string _detail = "";
    private string _stage = "";
    private float _progress;
    private int _tip;
    private bool _generating;

    public LoadingScreen()
    {
        Name = "Loading";
        Layer = 40;
        Visible = false;
        AddChild(_surface);
        _surface.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    public override void _Ready()
    {
        _painting = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(_painting, _surface.GetCanvasItem());
        _surface.Resized += Paint;
        _body = UiFonts.Body ?? ThemeDB.FallbackFont;
        _heading = UiFonts.Heading ?? _body;
    }

    public override void _ExitTree()
    {
        _surface.Resized -= Paint;
        Clear();
        RenderingServer.FreeRid(_painting);
    }

    public void Clear()
    {
        Hide();
        RenderingServer.CanvasItemClear(_painting);
        _picture?.Dispose();
        _picture = null;
    }

    public void Begin(string title, string detail = "", bool generating = false, bool resume = false)
    {
        _fade?.Kill();
        _fade = null;
        _surface.Modulate = Colors.White;
        // A quick load can interrupt the previous map's fade.
        if (_resume != resume)
        {
            Clear();
            _resume = resume;
        }

        var artwork = resume ? Necropolis : WarCouncil;
        _picture ??= ResourceLoader.Exists(artwork) ? ResourceLoader.Load<Texture2D>(artwork, cacheMode: ResourceLoader.CacheMode.Ignore) : null;
        (_title, _detail, _generating) = (title, detail, generating);
        _tip = (int)(Time.GetTicksMsec() / 6000 % (ulong)Tips.Length);
        Visible = true;
    }

    public void Stage(string text, float progress)
    {
        var tip = (int)(Time.GetTicksMsec() / 6000 % (ulong)Tips.Length);
        if (_generating && (_stage, _progress, _tip) == (text, progress, tip))
        {
            return;
        }

        (_stage, _progress, _tip) = (text, progress, tip);
        Paint();
        if (!_generating)
        {
            RenderingServer.ForceDraw();
        }
    }

    public void Finish()
    {
        (_stage, _progress) = (Texts.Line("loading.ready"), 1f);
        Paint();
        if (ScreenMotion.Seconds(0.35) == 0)
        {
            Clear();
            return;
        }

        _fade = CreateTween();
        _fade.TweenProperty(_surface, "modulate:a", 0f, ScreenMotion.Seconds(0.35)).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _fade.TweenCallback(Callable.From(Clear));
    }

    private void Paint()
    {
        if (!Visible || !_painting.IsValid)
        {
            return;
        }

        var size = GetViewport().GetVisibleRect().Size;
        var canvas = _painting;
        var gold = UiTheme.Accent;
        var ivory = new Color("fff3dc");
        void Rect(float x, float y, float w, float h, Color colour) =>
            RenderingServer.CanvasItemAddRect(canvas, new Rect2(x, y, w, h), colour);
        void Line(string text, float y, Font font, int height, Color colour) =>
            font.DrawString(canvas, new Vector2(24, y), text, HorizontalAlignment.Center, size.X - 48, height, colour);

        RenderingServer.CanvasItemClear(canvas);
        Rect(0, 0, size.X, size.Y, Colors.Black); // all there is without the painting
        if (_picture is { } picture)
        {
            var fit = size / picture.GetSize();
            var cover = picture.GetSize() * Math.Max(fit.X, fit.Y);
            picture.DrawRect(canvas, new Rect2((size - cover) / 2, cover), false);
            foreach (var (upper, lower) in Wash.Zip(Wash.Skip(1)))
            {
                var (top, bottom) = (upper.Height * size.Y, lower.Height * size.Y);
                RenderingServer.CanvasItemAddPolygon(canvas, [new(0, top), new(size.X, top), new(size.X, bottom), new(0, bottom)],
                    [upper.Shade, upper.Shade, lower.Shade, lower.Shade]);
            }
        }

        var y = size.Y - (_generating ? 144 : 106);
        var width = Math.Min(570, size.X * 0.68f);
        var left = (size.X - width) / 2;
        Line(_title, y - 78, _heading, UiFonts.MenuTitleSize, gold);
        Line(_detail, y - 44, _body, UiFonts.EmphasisSize, gold);
        Rect(left, y, width, 5, new Color("554737"));
        Rect(left, y + 1, width * _progress, 3, gold);
        foreach (var x in new[] { left, left + width })
        {
            RenderingServer.CanvasItemAddPolygon(canvas,
                [new(x - 7, y + 2), new(x, y - 5), new(x + 7, y + 2), new(x, y + 9)], [gold]);
        }

        Line(_stage, y + 36, _body, UiFonts.PanelTitleSize, ivory);
        Line(Texts.Line(Tips[_tip]), size.Y - 26, _body, UiFonts.EmphasisSize, gold); // drawn, so nothing translates it
    }
}
