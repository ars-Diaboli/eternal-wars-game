using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>A player with more heroes than it may have: the editor refuses this; a map made elsewhere loses the surplus when the game starts (ADR-068).</summary>
internal sealed class HeroLimitCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Rules;

    public IEnumerable<MapIssue> Check(GameState scenario) =>
        scenario.Players.Where(p => scenario.HeroesOf(p.Id).Count() > scenario.HeroLimit(p.Id))
            .Select(player => new MapIssue(IssueSeverity.Warning,
                Texts.Line("check.player.too-many-heroes", ("player", player.Name), ("hero-limit", scenario.HeroLimit(player.Id)))));
}
