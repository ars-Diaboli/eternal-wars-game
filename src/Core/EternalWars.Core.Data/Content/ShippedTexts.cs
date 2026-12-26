using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Stamps;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Data.Content;

/// <summary>An English text of the shipped content and where it is first found: <c>skill/archery/description</c>.</summary>
public sealed record ShippedText(string Where, string English);

/// <summary>
/// Every English text of the shipped content that a player or a map's author reads (ADR-773): the names and descriptions of the content tables, of
/// the content written in code and of the shipped maps, campaigns, templates and landscape stamps. Each is once, by its words, in the order a
/// translator reads it: what other texts name comes first. The content texts of a language (<c>data/text/content/&lt;language&gt;.csv</c>) hold a
/// row for each; <c>tools/texts.cs</c> lists the ones a language lacks.
/// </summary>
public static class ShippedTexts
{
    public static IReadOnlyList<ShippedText> List()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return [.. Names().Concat(Descriptions()).Concat(Stories()).Where(t => !string.IsNullOrWhiteSpace(t.English) && seen.Add(t.English))];
    }

    private static IEnumerable<ShippedText> Names() =>
    [
        .. BuiltInMapObjects.All.Where(o => o.Town is { }).Select(o => new ShippedText($"town/{o.Town}", BuiltInMapObjects.TownName(o.Town!.Value))),
        .. BuiltInCreatures.All.Select(c => new ShippedText($"creature/{c.Id}", c.Name)),
        .. WarMachines.All.Select(c => new ShippedText($"war-machine/{c.Id}", c.Name)),
        .. BuiltInSkills.Groups.Select(g => new ShippedText($"skill-group/{g.Id}", g.Name)),
        .. BuiltInSkills.All.Select(s => new ShippedText($"skill/{s.Id}", s.Name)),
        .. SpellCatalog.Default.All.Select(s => new ShippedText($"spell/{s.Id}", s.Name)),
        .. ArtifactCatalog.Default.All.Select(a => new ShippedText($"artifact/{a.Id}", a.Name)),
        .. ArtifactCatalog.Default.Sets.Select(s => new ShippedText($"artifact-set/{s.Id}", s.Name)),
        .. BuildingTable.Parse(BuiltInBuildings.EmbeddedTable()).Select(b => new ShippedText($"building/{b.Building}", b.Name)),
        .. BuiltInMapObjects.All.Select(o => new ShippedText($"object/{o.Id}", o.Name)),
        .. BuiltInHeroes.All.Select(h => new ShippedText($"hero/{h.Id}", h.Name)),
        .. Player.ColourNames.Select(c => new ShippedText("player", c)),
        .. BuiltInCreatures.All.SelectMany(c => c.Tags).Select(t => new ShippedText("creature-tag", t)),
        .. SpellCatalog.Default.All.SelectMany(s => s.Tags).Select(t => new ShippedText("spell-tag", t)),
    ];

    private static IEnumerable<ShippedText> Descriptions() =>
    [
        .. BuiltInSkills.All.Select(s => new ShippedText($"skill/{s.Id}/description", s.Description)),
        .. SpellCatalog.Default.All.Select(s => new ShippedText($"spell/{s.Id}/description", s.Notes)),
        .. ArtifactCatalog.Default.All.Select(a => new ShippedText($"artifact/{a.Id}/description", a.Notes)),
        .. ArtifactCatalog.Default.Sets.Select(s => new ShippedText($"artifact-set/{s.Id}/description", s.Notes)),
    ];

    private static IEnumerable<ShippedText> Stories()
    {
        foreach (var region in Rumours.Regions)
        {
            yield return new("rumour/where", region);
        }

        foreach (var rumour in Rumours.Default)
        {
            yield return new("rumour", rumour);
        }

        foreach (var riddle in RiddleTable.Default)
        {
            foreach (var text in new[] { riddle.Question, riddle.Answer, riddle.Wrong1, riddle.Wrong2 })
            {
                yield return new("riddle", text);
            }
        }

        foreach (var line in SignPlacer.Lines)
        {
            yield return new("generated-map/sign", line);
        }

        foreach (var text in FilledTexts.All)
        {
            yield return new("filled", text);
        }

        foreach (var template in BuiltInTemplates.All)
        {
            yield return new($"template/{template.Name}", template.Name);
            yield return new($"template/{template.Name}/description", template.Description);
        }

        foreach (var stamp in BuiltInStamps.All)
        {
            yield return new("stamp", stamp.Document.Name);
        }

        var campaign = BorderWatchCampaign.Campaign;
        yield return new($"campaign/{campaign.Name}", campaign.Name);
        yield return new($"campaign/{campaign.Name}/description", campaign.Description);
        foreach (var map in campaign.Maps)
        {
            yield return new($"campaign/{campaign.Name}/map", map.Title);
            yield return new($"campaign/{campaign.Name}/{map.Title}/before", map.Intro);
            yield return new($"campaign/{campaign.Name}/{map.Title}/after", map.Outro);
        }

        IEnumerable<GameState> maps =
        [
            DemoScenario.Create(),
            .. SampleMaps.All.Select(m => m.Create(null)),
            .. BorderWatchCampaign.Maps.Select(m => BorderWatchCampaign.CreateMap(m)),
            .. BuiltInMaps.All.Select(m => m.Create()),
        ];
        foreach (var map in maps)
        {
            foreach (var text in MapTexts.List(map))
            {
                yield return new($"map/{map.Map.Name}/{text.Kind}", text.Text);
            }

            foreach (var quest in map.MapEvents.Set.Events.Where(e => e.Stages.Count > 0))
            {
                yield return new($"map/{map.Map.Name}/quest", quest.Name);
            }
        }
    }
}
