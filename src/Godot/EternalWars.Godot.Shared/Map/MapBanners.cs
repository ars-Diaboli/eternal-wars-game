using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One opaque cloth mesh for every owner and charge (ADR-211, ADR-489).
/// Instance RGB dyes the fabric. Alpha selects a mipmapped layer, zero for plain cloth.</summary>
internal sealed class MapBanners
{
    private const float Width = 0.52f;
    private const float Height = 0.36f;
    private const int Size = 128;
    private static readonly IReadOnlyList<TownTypeId> Factions = BuiltInMapObjects.PlayableTowns;
    private readonly GameState _state;
    private readonly MapHeraldry _heraldry;
    private ShaderMaterial? _material;
    private ShaderMaterial? _standards;
    private Mesh? _mesh;
    private IconStyle? _style;

    public MapBanners(Node view, MapViewContext context, Action<MapObjectId> redraw)
    {
        _state = context.State;
        _heraldry = new MapHeraldry(_state);
        view.WhileInTree(
            () => { IconLibrary.StyleChanged += Refresh; Refresh(); },
            () => IconLibrary.StyleChanged -= Refresh);

        if (context.Viewer is null && !_state.IsStarted)
        {
            _heraldry.RefreshPreview();
            new RefreshScheduler(view, () => RefreshPreview(redraw)).On<UndoHistoryChanged>(context.Events);
        }
    }

    public Mesh Mesh => _mesh ??= CreateMesh();

    // The hoist stays against the mast as the town's larger cloth spreads along +X.
    // Grow the mast above the roof without lifting its foot out of open mine yards.
    public (Vector3 Pole, float Length, Transform3D Cloth) Fit(KnownObject known, SceneryModel? model, Vector3 origin)
    {
        var top = origin + new Vector3((known.Footprint.Width - 1) / 2f - 0.16f, 0.9f, 0);
        var depth = 0.55f;
        if (model is not null)
        {
            (top, depth) = model.Banner(_state.Map, known, top);
        }

        var scale = known.Definition.Town.HasValue ? 1.65f : 1f;
        var rise = Height * scale / 2 + 0.06f;
        var pole = top + Vector3.Up * ((rise - depth) / 2);
        var cloth = new Transform3D(Basis.FromScale(Vector3.One * scale), top + new Vector3(Width * scale / 2, 0.04f, 0));
        return (pole, depth + rise, cloth);
    }

    // Share the same mipmapped charge layers and live icon style with the five town flags.
    public ShaderMaterial Standards
    {
        get
        {
            if (_standards is not null) return _standards;
            _ = Mesh;
            _standards = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/map_town_flags.gdshader") };
            _standards.SetShaderParameter("charges", _material!.GetShaderParameter("charges"));
            return _standards;
        }
    }

    private Mesh CreateMesh()
    {
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/banner.gdshader") };
        Refresh();
        return new QuadMesh { Size = new Vector2(Width, Height), SubdivideWidth = 8, Material = _material };
    }

    private void RefreshPreview(Action<MapObjectId> redraw)
    {
        var changed = _heraldry.RefreshPreview();
        if (changed.Count == 0) return;

        foreach (var flag in _state.Flaggables)
        {
            if (flag.Owner is { } owner && changed.Contains(owner) && flag is MapObject site
                && site.Definition.Town is null && MapHeraldry.HasFlag(site.Definition.Kind))
            {
                redraw(site.Id);
            }
        }
    }

    public Color Colour(KnownObject known)
    {
        var dye = known.Owner is { } owner ? Palette.ForPlayer(_state, owner) : Palette.Neutral;
        return dye.SrgbToLinear() with { A = Layer(_heraldry.Charge(known)) };
    }

    private static float Layer(TownTypeId? charge)
    {
        if (charge is null) return 0;
        for (var i = 0; i < Factions.Count; i++)
        {
            if (Factions[i] == charge) return i + 1;
        }

        return 0;
    }

    private void Refresh()
    {
        if (_material is null || _style == IconLibrary.Icons) return;

        // UI art has no mipmaps. Filter a private copy for small, moving flags without changing the icons.
        global::Godot.Collections.Array<Image> layers = [];
        try
        {
            layers.Add(LayerImage(null));
            foreach (var town in Factions)
            {
                layers.Add(LayerImage(IconLibrary.Charge(town.Value)));
            }

            var charges = new Texture2DArray();
            if (charges.CreateFromImages(layers) != Error.Ok)
            {
                throw new InvalidOperationException("Could not create banner charge layers.");
            }

            _material.SetShaderParameter("charges", charges);
            _standards?.SetShaderParameter("charges", charges);
            _style = IconLibrary.Icons;
        }
        finally
        {
            foreach (var layer in layers) layer.Dispose();
        }
    }

    private static Image LayerImage(Texture2D? texture)
    {
        var image = texture?.GetImage() ?? Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        image.Convert(Image.Format.Rgba8);
        if (image.GetWidth() != Size || image.GetHeight() != Size)
        {
            image.Resize(Size, Size);
        }

        image.GenerateMipmaps();
        return image;
    }
}
