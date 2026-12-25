using System.Globalization;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Generation;
using Godot;
using static EternalWars.Godot.UI.Editor.Template.TemplateEditorControls;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>
/// The template editor's top row, wrapping on a narrow window or at a large UI scale (ADR-277): the template's name (an asterisk over unsaved
/// work), New, Open, a shipped template (read-only), Save and Save as (the <see cref="TemplateFileService"/>, ADR-269), the zones to add
/// (ADR-273's presets among them), and the size and seed Generate takes (ADR-274).
/// </summary>
internal sealed partial class TemplateTopRow : HFlowContainer
{
    private readonly Label _title = new() { CustomMinimumSize = UiSizes.Width(180), ClipText = true };
    private readonly OptionButton _shipped = new() { TooltipText = Texts.Key("template.top.shipped-tip") };
    private readonly OptionButton _size = new();
    private readonly LineEdit _seed = new() { CustomMinimumSize = UiSizes.Width(170) };
    private TemplateEditorSession _session = null!;
    private TemplateEditorHost _host = null!;
    private Action<string> _say = null!;

    /// <summary>Builds the row; <paramref name="generate"/> runs Generate, <paramref name="say"/> takes what happened.</summary>
    public void Bind(
        TemplateEditorSession session, TemplateEditorHost host, TemplateGraphEdits edits, ZonePresetMenus presets, Action generate, Action<string> say)
    {
        (_session, _host, _say) = (session, host, say);
        AddChild(_title);
        Button(this, Texts.Line("template.top.new"), () => _host.Files.New(), UiIcon.New);
        Button(this, Texts.Line("template.top.open"), () => _host.Files.Open(), UiIcon.Load);
        _shipped.AddItem(Texts.Line("template.top.shipped"));
        foreach (var template in _host.Files.Shipped)
        {
            _shipped.AddItem(template.Name);
        }

        _shipped.ItemSelected += index =>
        {
            _shipped.Select(0);
            if (index > 0)
            {
                _host.Files.OpenShipped(_host.Files.Shipped[(int)index - 1]);
            }
        };
        AddChild(_shipped);
        Button(this, Texts.Key("common.save"), () => _host.Files.Save());
        Button(this, Texts.Line("template.top.save-as"), () => _host.Files.SaveAs(), UiIcon.SaveAs);
        AddChild(new VSeparator());
        AddZone(Texts.Line("template.top.add-start"), ZoneType.PlayerStart);
        AddZone(Texts.Line("template.top.add-ai-start"), ZoneType.AiStart);
        AddZone(Texts.Line("template.top.add-treasure"), ZoneType.Treasure);
        AddZone(Texts.Line("template.top.add-junction"), ZoneType.Junction);
        AddChild(presets.Menu(Texts.Line("template.top.add-preset"), Texts.Line("template.top.add-preset-tip"), presets.Add, userOnly: false));
        AddChild(new VSeparator());
        AddChild(_size);
        _seed.Text = ((ulong)System.Random.Shared.NextInt64()).ToString(CultureInfo.InvariantCulture);
        AddChild(_seed);
        Button(this, Texts.Line("template.top.generate"), generate, UiIcon.Generate);

        void AddZone(string text, ZoneType type) => Button(this, text, () =>
        {
            if (edits.Add(type) is { } refusal)
            {
                _say(refusal);
            }
        }, ZoneIcon(type));
    }

    /// <summary>The template's name, an asterisk over unsaved work.</summary>
    public void ShowTitle() => _title.Text = _host.Files.Title;

    /// <summary>The sizes to generate at: the template's, or the standard ones when it names none; the middle one selected.</summary>
    public void ShowSizes()
    {
        _size.Clear();
        foreach (var size in _session.Template.Sizes.Count > 0 ? _session.Template.Sizes : MapSizes.Standard)
        {
            _size.AddItem($"{size}×{size}", size);
        }

        _size.Select(_size.ItemCount / 2);
    }

    /// <summary>A seed picked elsewhere (a batch's map) goes to the seed field.</summary>
    public void ShowSeed(ulong seed) => _seed.Text = seed.ToString(CultureInfo.InvariantCulture);

    /// <summary>The template, size and seed of the row; null (and why, said) when they cannot be generated.</summary>
    public (MapTemplate Template, int Size, ulong Seed)? Request()
    {
        if (!ulong.TryParse(_seed.Text.Trim(), CultureInfo.InvariantCulture, out var seed))
        {
            _say(Texts.Line("editor.generate.enter-seed"));
            return null;
        }

        if (!TemplateValidator.IsValid(_session.Template, _host.Content))
        {
            _say(Texts.Line("template.top.fix-first"));
            return null;
        }

        return (_session.Template, _size.GetSelectedId(), seed);
    }
}
