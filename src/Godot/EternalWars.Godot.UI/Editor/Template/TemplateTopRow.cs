using System.Globalization;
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
    private readonly Label _title = new() { CustomMinimumSize = new Vector2(180, 0), ClipText = true };
    private readonly OptionButton _shipped = new() { TooltipText = "Open a shipped template, read-only: Save keeps a copy in your templates folder" };
    private readonly OptionButton _size = new();
    private readonly LineEdit _seed = new() { CustomMinimumSize = new Vector2(170, 0) };
    private TemplateEditorSession _session = null!;
    private TemplateEditorHost _host = null!;
    private Action<string> _say = null!;

    /// <summary>Builds the row; <paramref name="generate"/> runs Generate, <paramref name="say"/> takes what happened.</summary>
    public void Bind(
        TemplateEditorSession session, TemplateEditorHost host, TemplateGraphEdits edits, ZonePresetMenus presets, Action generate, Action<string> say)
    {
        (_session, _host, _say) = (session, host, say);
        AddChild(_title);
        Button(this, "New", () => _host.Files.New(), UiIcon.New);
        Button(this, "Open…", () => _host.Files.Open(), UiIcon.Load);
        _shipped.AddItem("Shipped…");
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
        Button(this, "Save", () => _host.Files.Save());
        Button(this, "Save as", () => _host.Files.SaveAs(), UiIcon.SaveAs);
        AddChild(new VSeparator());
        AddZone("+ Start", ZoneType.PlayerStart);
        AddZone("+ AI start", ZoneType.AiStart);
        AddZone("+ Treasure", ZoneType.Treasure);
        AddZone("+ Junction", ZoneType.Junction);
        AddChild(presets.Menu("+ Preset", "Add a zone with a preset's settings", presets.Add, userOnly: false));
        AddChild(new VSeparator());
        AddChild(_size);
        _seed.Text = ((ulong)System.Random.Shared.NextInt64()).ToString(CultureInfo.InvariantCulture);
        AddChild(_seed);
        Button(this, "Generate", generate, UiIcon.Generate);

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
            _say("Enter a numeric seed.");
            return null;
        }

        if (!TemplateValidator.IsValid(_session.Template, _host.Content))
        {
            _say("Fix the errors first.");
            return null;
        }

        return (_session.Template, _size.GetSelectedId(), seed);
    }
}
