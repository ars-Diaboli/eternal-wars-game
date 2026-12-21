using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
    // The battle needs only a handful of trees and rocks. Restrict its opening batch
    // to self-contained imports so no two workers can wait on a shared dependency.
    internal IEnumerable<string> BattleSources(IEnumerable<string> names)
    {
        foreach (var name in names.Distinct(StringComparer.Ordinal))
        {
            var art = SceneryArt.Default.Models.FirstOrDefault(a => a.Model == name);
            if (art is null || art.Role == SceneryRole.Clutter) continue;
            var files = ScreeArt.For(name) is { } scree
                ? FilesOf(ScreeFolder(scree), scree.Mesh) : FilesOf(FolderOf(art), name);
            if (files is [var path, ..] && !_loaded.ContainsKey(path)
                && ResourceLoader.GetDependencies(path).Length == 0) yield return path;
        }
    }

    internal SceneryModel? BattleProp(string name)
    {
        var art = SceneryArt.Default.Models.FirstOrDefault(a => a.Model == name);
        return art is not null ? FindArt(art) : SceneryVariants.All.Any(v => v.Model == name) ? LoadVariant(name) : null;
    }

    /// <summary>Use the actual town's authored buildings, independent of any visible adventure-map neighbours.</summary>
    internal SceneryModel? StreetHouse(TownTypeId? town, string id)
    {
        var name = id switch
        {
            BuiltInMapObjects.MapTavern => "object_tavern",
            BuiltInMapObjects.Marketplace => "object_marketplace",
            BuiltInMapObjects.Dwelling => "object_dwelling",
            _ => throw new ArgumentOutOfRangeException(nameof(id)),
        };
        if (town is { } type && RegionalArchitecture.Styles(id).Contains(type.Value) &&
            Load(ObjectFolder, name + "_" + type.Value) is { } model)
        {
            return model;
        }

        return Load(ObjectFolder, name);
    }
}
