using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Scenarios;

/// <summary>
/// A shipped map the editor offers to open as a start (ADR-259): its name, a line about it (its key in the text tables, or a map file's own
/// description) and how it is made.
/// </summary>
public sealed record SampleMap(string Name, string About, Func<ContentCatalogs?, GameState> Create);

/// <summary>
/// The sample maps written in code (ADR-259), which the editor offers beside the shipped map files (its empty state, Help &gt; Sample maps) to
/// open as a new, unsaved map to look at or change. The game lists the same maps on its new-game screen.
/// </summary>
public static class SampleMaps
{
    public static IReadOnlyList<SampleMap> All { get; } =
    [
        new(EmberMarchScenario.Name, Texts.Key("editor.sample.ember-march"), EmberMarchScenario.Create),
        new(TownsScenario.Name, Texts.Key("editor.sample.towns"), TownsScenario.Create),
        new(ProvingGroundsScenario.Name, Texts.Key("editor.sample.proving-grounds"), ProvingGroundsScenario.Create),
        new(FrostfangPassScenario.Name, Texts.Key("editor.sample.frostfang-pass"), FrostfangPassScenario.Create),
        new(FourBannersScenario.Name, Texts.Key("editor.sample.four-banners"), FourBannersScenario.Create),
    ];
}
