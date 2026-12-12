using Godot;

namespace EternalWars.Godot.Shared.Art;

/// <summary>
/// Reads a picture straight from its imported file (ADR-534): a picture imported as WebP or PNG (without loss, <c>compress/mode=0</c>,
/// as every terrain picture is) is held there after a fixed header, so its pixels are had without a texture made in video memory and
/// read back. Safe to call from any thread.
/// </summary>
public static class ImportedPictures
{
    /// <summary>The imported file's lossless data formats (Godot's <c>CompressedTexture2D</c>).</summary>
    private const uint PngData = 1, WebpData = 2;

    /// <summary>
    /// The picture at <paramref name="path"/> at its full size, without mipmaps, or null when its imported file holds another kind of data
    /// or does not read (the caller then loads the texture). <paramref name="mipmaps"/> tells whether the import makes mipmaps for it.
    /// </summary>
    public static Image? Read(string path, out bool mipmaps)
    {
        mipmaps = false;
        var import = new ConfigFile();
        if (import.Load(path + ".import") != Error.Ok || import.GetValue("remap", "path", "").AsString() is not { Length: > 0 } imported)
        {
            return null;
        }

        using var file = global::Godot.FileAccess.Open(imported, global::Godot.FileAccess.ModeFlags.Read);
        // "GST2", version 1, size, flags, mipmap limit, three reserved; then the data's format, size, mipmaps, pixel format, and each level's
        // byte count and bytes, the full size first.
        if (file is null || file.GetBuffer(4) is not [(byte)'G', (byte)'S', (byte)'T', (byte)'2'] || file.Get32() != 1)
        {
            return null;
        }

        file.Seek(36);
        var (dataFormat, _, _, levels, _, length) = (file.Get32(), file.Get16(), file.Get16(), file.Get32(), file.Get32(), file.Get32());
        if (dataFormat is not (PngData or WebpData) || length > file.GetLength() - file.GetPosition())
        {
            return null;
        }

        var image = new Image();
        var bytes = file.GetBuffer(length);
        if ((dataFormat == PngData ? image.LoadPngFromBuffer(bytes) : image.LoadWebpFromBuffer(bytes)) != Error.Ok)
        {
            return null;
        }

        mipmaps = levels > 0;
        return image;
    }
}
