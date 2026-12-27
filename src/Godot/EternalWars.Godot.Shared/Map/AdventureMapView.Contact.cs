using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class AdventureMapView
{
    // Two pages of one image. Foundations use only colour and world height (ADR-725).
    // Scenery near the ground also samples the local moss, silt, damp and snow.
    // This field contains only terrain, never objects or visibility from another viewer.
    private static readonly Color[] Soil = Enumerable.Range(0, 256)
        .Select(i => Palette.ForTerrain((TerrainType)i).SrgbToLinear()).ToArray();
    private static ImageTexture? _boundContact;
    private Texture2D? _contactReach;
    private Image? _contactImage;
    private ImageTexture? _contact;
    private byte[]? _contactBytes;
    private bool _contactVisible;
    private bool _contactDirty;
    private int ContactWidth => (2 * _map!.Width) + 1;
    private int ContactHeight => (2 * _map!.Height) + 1;

    private void BindContact(MapViewContext context)
    {
        _contactBytes = new byte[2 * ContactWidth * ContactHeight * 8];
        void Show()
        {
            _contactVisible = context.Level == _level && context.Shows(MapLayer.Terrain);
            if (_contactVisible) UploadContact();
            else UnbindContact();
        }

        this.WhileInTree(() =>
        {
            context.LevelChanged += Show;
            context.HiddenChanged += Show;
            Show();
        }, () =>
        {
            context.LevelChanged -= Show;
            context.HiddenChanged -= Show;
            UnbindContact();
        });
    }

    private void UpdateContact(IReadOnlyList<(int X, int Y)> chunks)
    {
        if (_contactBytes is null || chunks.Count == 0) return;
        // A terrain paint can change the tint without changing a single height.
        for (var i = 0; i < chunks.Count; i++)
        {
            var (cx, cy) = chunks[i];
            if (_heights[cx, cy].Samples is { } heights)
                WriteContact(cx * _chunkTiles, cy * _chunkTiles, heights);
        }

        _contactDirty = true;
        if (_contactVisible) UploadContact();
    }

    private void WriteContact(int x, int y, float[] heights)
    {
        var map = _map!;
        var width = Math.Min(_chunkTiles, map.Width - x);
        var height = Math.Min(_chunkTiles, map.Height - y);
        var stride = (width * Subdivisions * 2) + 3;
        var data = MemoryMarshal.Cast<byte, Half>(_contactBytes.AsSpan());
        // Half-tile spacing includes the corners and centres. Skip the mesh's one-sample normal apron.
        for (var j = 0; j <= 2 * height; j++)
        {
            var row = (1 + (j * Subdivisions)) * stride;
            for (var i = 0; i <= 2 * width; i++)
            {
                var u = (2 * x) + i;
                var v = (2 * y) + j;
                var at = ((v * 2 * ContactWidth) + u) * 4;
                var (tint, deposits) = ContactTint(u, v, map.Width, map.Height);
                data[at] = (Half)tint.R;
                data[at + 1] = (Half)tint.G;
                data[at + 2] = (Half)tint.B;
                data[at + 3] = (Half)heights[row + 1 + (i * Subdivisions)];
                at += 4 * ContactWidth;
                data[at] = (Half)deposits.R;
                data[at + 1] = (Half)deposits.G;
                data[at + 2] = (Half)deposits.B;
                data[at + 3] = (Half)deposits.A;
            }
        }
    }

    private (Color Tint, Color Deposits) ContactTint(int u, int v, int width, int height)
    {
        var left = Math.Max(0, (u - 1) / 2);
        var right = Math.Min(width - 1, u / 2);
        var top = Math.Max(0, (v - 1) / 2) * width;
        var bottom = Math.Min(height - 1, v / 2) * width;
        var a = TerrainNeighborhood.TerrainId(_terrainBytes, top + left);
        var b = TerrainNeighborhood.TerrainId(_terrainBytes, top + right);
        var c = TerrainNeighborhood.TerrainId(_terrainBytes, bottom + left);
        var d = TerrainNeighborhood.TerrainId(_terrainBytes, bottom + right);
        Color Blend(Color[] table) => (table[a] + table[b] + table[c] + table[d]) * 0.25f;
        return (Blend(Soil), Blend(TerrainSplat.Deposits));
    }

    private void UploadContact()
    {
        // FogView updates this texture in place on reveals and viewer changes.
        if (_contactReach is null) return;
        if (_contactDirty)
        {
            _contactImage ??= new Image();
            _contactImage.SetData(2 * ContactWidth, ContactHeight, false, Image.Format.Rgbah, _contactBytes!);
            if (_contact is null) _contact = ImageTexture.CreateFromImage(_contactImage);
            else _contact.Update(_contactImage);
            _contactDirty = false;
        }

        if (_contact is null || _contact == _boundContact) return;
        _boundContact = _contact;
        RenderingServer.GlobalShaderParameterSet("map_contact_reach", _contactReach);
        RenderingServer.GlobalShaderParameterSet("map_contact", _contact);
        RenderingServer.GlobalShaderParameterSet("map_contact_uv", new Vector2(1f / ContactWidth, 1f / ContactHeight));
    }

    private void UnbindContact()
    {
        _contactVisible = false;
        if (_contact is null || _boundContact != _contact) return;
        RenderingServer.GlobalShaderParameterSet("map_contact_uv", Vector2.Zero);
        RenderingServer.GlobalShaderParameterSet("map_contact_reach", default);
        RenderingServer.GlobalShaderParameterSet("map_contact", default);
        _boundContact = null;
    }

    private void ReleaseContact()
    {
        UnbindContact();
        _contactReach = null;
        _contactImage?.Dispose();
        _contactImage = null;
        _contact?.Dispose();
        _contact = null;
        _contactDirty = false;
        _contactBytes = null;
    }
}
