using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>Random monsters, towns and hero placeholders (ADR-126): a monster's tier must have creatures to draw.</summary>
internal sealed class PlaceholderCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Content;

    public IEnumerable<MapIssue> Check(GameState scenario)
    {
        foreach (var monster in scenario.ObjectsOf<MonsterGuard>().Where(m => m.RandomTier is not null))
        {
            if (monster.RandomTier is < 0 or > Creatures.CreatureDefinition.MaxTier)
            {
                yield return new(IssueSeverity.Error, Texts.Line("check.monster.random-tier", ("tier", monster.RandomTier),
                    ("max", Creatures.CreatureDefinition.MaxTier)), monster.Position);
            }
            else if (PlaceholderRules.MonsterCandidates(scenario.Creatures, monster.RandomTier!.Value).Count == 0)
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.monster.no-creature-of-tier", ("tier", monster.RandomTier),
                    ("creature", monster.Creature)), monster.Position);
            }
        }
    }
}
