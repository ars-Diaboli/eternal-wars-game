using System.Xml.Linq;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.UI;

/// <summary>
/// Two layers of original path art on a 64-unit square (ADR-700). The optional third layer keeps semantic
/// white, such as a flag, in either finish. The caller caches the result alongside other UI textures.
/// </summary>
internal readonly record struct IconShape(string Body, string Detail, string? White = null)
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private static readonly XElement Metal = new(Svg + "linearGradient", new XAttribute("id", "metal"),
        new XAttribute("x2", 0.22), new XAttribute("y2", 1),
        Stop(0, "#fafafa"), Stop(0.34, "#c5c6ca"), Stop(0.55, "#9a9ba0"), Stop(0.83, "#e0e0df"), Stop(1, "#98999e"));

    private static XElement Stop(double offset, string shade) =>
        new(Svg + "stop", new XAttribute("offset", offset), new XAttribute("stop-color", shade));

    private static XElement Layer(string path, string fill) =>
        new(Svg + "path", new XAttribute("d", path), new XAttribute("fill", fill));

    public Texture2D Render(int size)
    {
        var inverse = IconLibrary.Icons == IconStyle.Beige;
        var beige = $"#{UiTheme.Accent.ToHtml(false)}";
        const string metal = "url(#metal)";
        var svg = new XElement(Svg + "svg", new XAttribute("width", 64), new XAttribute("height", 64),
            new XAttribute("viewBox", "0 0 64 64"), new XElement(Svg + "defs", new XElement(Metal)),
            new XElement(Svg + "g", new XAttribute("fill-rule", "evenodd"), new XAttribute("stroke", "#131316"),
                new XAttribute("stroke-width", 1.25), new XAttribute("stroke-linejoin", "round"),
                Layer(Body, inverse ? beige : metal), Layer(Detail, inverse ? metal : beige),
                White is null ? null : Layer(White, "#f4f4f2")));
        using var image = new Image();
        if (image.LoadSvgFromString(svg.ToString(SaveOptions.DisableFormatting), size * 3f / 64) != Error.Ok)
        {
            throw new InvalidOperationException($"Cannot render UI symbol {Body}.");
        }

        image.Resize(size, size, Image.Interpolation.Lanczos);
        return ImageTexture.CreateFromImage(image);
    }
}
