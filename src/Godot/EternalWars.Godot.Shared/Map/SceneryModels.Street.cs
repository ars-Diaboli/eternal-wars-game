using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SceneryModels
{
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
