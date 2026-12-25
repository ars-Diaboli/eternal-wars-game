using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.UI.Editor.Tools;

public sealed class AtmosphereTool(EditorToolContext context) : TileBrushTool(context)
{
    private ZoneAtmosphere _settings = new();
    private bool _erase;
    private bool _fill;
    private bool _preview = true;

    public override string Id => "atmosphere";

    public override string Name => Texts.Line("air.tool");

    public override string ClickHint => Texts.Line("air.hint");

    public override UiIcon? Icon => UiIcon.Overlays;

    protected override string StrokeDescription => Texts.Line("air.paint");

    private ZoneAtmosphere? PaintValue => _erase ? null : _settings;

    public override void Activate() => Context.PreviewAtmosphere(_preview);

    public static string Caption(AtmospherePreset preset) => Texts.Line(Atmospheres.CaptionKey(preset));

    public override void BuildOptions(ToolOptions options)
    {
        options.Choice(Texts.Line("air.preset"), Enum.GetValues<AtmospherePreset>().Select(p => (Caption(p), p)),
            _settings.Preset, p => _settings = _settings with { Preset = p });
        BrushOptions(options);
        Check(Texts.Line("air.fill"), _fill, v => _fill = v);
        Check(Texts.Line("air.erase"), _erase, v => _erase = v);
        Check(Texts.Line("air.preview"), _preview, v => Context.PreviewAtmosphere(_preview = v));
        Number(Texts.Line("air.intensity"), _settings.Intensity, 0, 100, v => _settings = _settings with { Intensity = v });
        Number(Texts.Line("air.blend"), _settings.Blend, 1, 12, v => _settings = _settings with { Blend = v });
        Number(Texts.Line("air.variation"), _settings.Variation, 0, 100, v => _settings = _settings with { Variation = v });
        Number(Texts.Line("air.wind"), _settings.Wind, 0, 100, v => _settings = _settings with { Wind = v });
        Check(Texts.Line("air.week"), _settings.FollowWeek, v => _settings = _settings with { FollowWeek = v });
        Check(Texts.Line("air.particles"), _settings.Particles, v => _settings = _settings with { Particles = v });
        Check(Texts.Line("air.sound"), _settings.Sound, v => _settings = _settings with { Sound = v });

        void Number(string label, int value, int min, int max, Action<int> set)
        {
            var spin = new SpinBox { MinValue = min, MaxValue = max, Value = value };
            spin.ValueChanged += n => set((int)n);
            options.Labelled(label, spin);
        }

        void Check(string label, bool value, Action<bool> set)
        {
            var box = new CheckBox { Text = label, ButtonPressed = value };
            box.Toggled += set.Invoke;
            options.Add(box);
        }
    }

    public override void Press(MapPosition tile)
    {
        if (_fill)
        {
            Editor.Terrain.FillAtmosphere(tile, PaintValue);
        }
        else
        {
            base.Press(tile);
        }
    }

    protected override void Paint(IEnumerable<MapPosition> tiles) => Editor.Terrain.PaintAtmosphere(tiles, PaintValue);
}
