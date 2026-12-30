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

    // A fresh town layout owns this batch. The first TakeResource collects it,
    // just as for another viewer. Only request independent imports.
    private Queue<string>? _town;

    internal void RequestTown(IEnumerable<string> names)
    {
        var files = BattleSources(names).Distinct().ToArray();
        _town = new Queue<string>(files);
        var levels = files.Select(SceneryLod.LevelsFor).OfType<string>();
        Request(files.Concat(levels).Distinct().Where(path =>
            ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InvalidResource));
    }

    // After the images arrive, bind at most one static prop's maps per idle
    // frame. A town opened earlier takes the same models through LoadSource.
    internal void AdvanceTown()
    {
        if (IsPreparing)
        {
            Advance();
            return;
        }

        if (_town is null || !_town.TryDequeue(out var path) || !_prefetched.ContainsKey(path)) return;
        var name = path.GetFile().GetBaseName();
        if (IsTownProp(path, MaterialCatalog.Default.For(name) is not null) && ScreeArt.For(name) is null)
            BattleProp(name);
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
