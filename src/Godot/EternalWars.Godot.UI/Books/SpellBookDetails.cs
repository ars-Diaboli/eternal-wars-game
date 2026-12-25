using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Books;

/// <summary>The selected spell's bounded information on the free page of the book.</summary>
internal sealed partial class SpellBookDetails : Control
{
    private readonly Label _title = SpellBookArt.Text("", UiFonts.Heading, UiFonts.TitleSize, SpellBookArt.Ink, HorizontalAlignment.Left);
    private readonly Label _kind = SpellBookArt.Text("", UiFonts.Body, UiFonts.CompactBodySize, SpellBookArt.InkFaded, HorizontalAlignment.Left);
    private readonly Label _detail = SpellBookArt.Text("", UiFonts.Body, UiFonts.CompactBodySize, SpellBookArt.InkFaded, HorizontalAlignment.Left);
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly VBoxContainer _lines = new();

    public SpellBookDetails(Vector2 size)
    {
        Size = size;
        MouseFilter = MouseFilterEnum.Ignore;
        _title.Position = Vector2.Zero;
        _title.Size = new Vector2(size.X, 36);
        AddChild(_title);
        _kind.Position = new Vector2(0, 34);
        _kind.Size = new Vector2(size.X, 22);
        AddChild(_kind);
        _detail.Position = new Vector2(0, 58);
        _detail.Size = new Vector2(size.X, 24);
        AddChild(_detail);
        _scroll.Position = new Vector2(0, 88);
        _scroll.Size = new Vector2(size.X, size.Y - 88);
        AddChild(_scroll);
        _lines.CustomMinimumSize = new Vector2(Math.Max(0, size.X - 12), 0);
        _lines.AddThemeConstantOverride("separation", 8);
        _scroll.AddChild(_lines);
    }

    /// <summary>Shows the entry's costs, refusal and current information sheet; null clears stale details.</summary>
    public void Show(SpellBookEntry? entry)
    {
        _lines.ClearChildren(detach: true);
        if (entry is null)
        {
            _title.Text = Texts.Key("book.details-prompt");
            _kind.Text = "";
            _detail.Text = "";
            AddLine(Texts.Line("book.details-hint"), SpellBookArt.InkFaded);
            return;
        }

        var sheet = entry.Info?.Invoke(InfoWindow.Current?.Detailed ?? false);
        _title.Text = sheet?.Title ?? entry.Name;
        _kind.Text = sheet?.Kind ?? "";
        _detail.Text = entry.Detail;
        if (entry.Refusal is { } refusal)
        {
            AddLine(Texts.Line("book.unavailable", ("reason", refusal)), SpellBookArt.InkRed);
        }

        if (sheet is null)
        {
            AddLine(entry.Tip, SpellBookArt.Ink);
            return;
        }

        foreach (var line in sheet.Lines.Where(line => line.Parts is not [{ Stat: InfoStat.Mana }])) // the page shows the cost itself
        {
            AddLine(line.Text, SpellBookArt.Ink);
        }
    }

    private void AddLine(string text, Color colour)
    {
        var line = SpellBookArt.Text(text, UiFonts.Body, UiFonts.CompactBodySize, colour, HorizontalAlignment.Left);
        line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        line.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _lines.AddChild(line);
    }
}