using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>
/// The Grail (ADR-140): where the author buried it a hero must be able to dig (an object or road put there later makes it unreachable); a buried
/// Grail without obelisks can only be found by chance; it must lie <see cref="GrailRules.EdgeDistance"/> cells from the edge, so a map smaller than
/// <see cref="GrailRules.MinMapSize"/> has none and its obelisks are pointless; a map holds at most <see cref="GrailRules.MaxObelisks"/> obelisks.
/// </summary>
internal sealed class GrailCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Objects;

    public IEnumerable<MapIssue> Check(GameState scenario)
    {
        var obelisks = scenario.ObjectsOf<Obelisk>().ToList();
        if (obelisks.Count > GrailRules.MaxObelisks)
        {
            yield return new(IssueSeverity.Error, Texts.Plural("check.grail.too-many-obelisks", obelisks.Count, ("max", GrailRules.MaxObelisks)),
                obelisks[GrailRules.MaxObelisks].Position);
        }

        if (obelisks.Count > 0 && !GrailRules.HoldsGrail(scenario.Map))
        {
            yield return new(IssueSeverity.Warning,
                Texts.Plural("check.grail.map-too-small", GrailRules.MinMapSize), obelisks[0].Position);
        }

        if (scenario.Grail.Position is not { } grail)
        {
            yield break;
        }

        if (!GrailRules.FarFromEdge(scenario.Map, grail))
        {
            yield return new(IssueSeverity.Error, Texts.Plural("check.grail.near-edge", GrailRules.EdgeDistance), grail);
        }

        if (GrailRules.CheckGround(scenario, grail) is { } problem)
        {
            yield return new(IssueSeverity.Error, Texts.Line("check.grail.cannot-dig", ("problem", problem)), grail);
        }

        if (!scenario.ObjectsOf<Obelisk>().Any())
        {
            yield return new(IssueSeverity.Warning, Texts.Line("check.grail.no-obelisks"), grail);
        }
    }
}
