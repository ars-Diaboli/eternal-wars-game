using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>
/// The map's bans (ADR-126): each must name something that exists; what the author placed by hand that a ban names stays in the game, so it is
/// pointed out (a hero of a banned type or with banned artifacts, spells or skills, a prisoner, an artifact on the map, a shrine's spell, a guild's
/// fixed spell, a witch hut's skill).
/// </summary>
internal sealed class BansCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Content;

    public IEnumerable<MapIssue> Check(GameState scenario)
    {
        var bans = scenario.Rules.Bans;
        if (bans.IsEmpty)
        {
            yield break;
        }

        foreach (var (message, ids, known) in new (Func<string, string>, IReadOnlyList<string>, Func<string, bool>)[]
                 {
                     (id => Texts.Line("check.bans.unknown-hero", ("id", id)), bans.Heroes, id => scenario.HeroRoster.Contains(id)),
                     (id => Texts.Line("check.bans.unknown-artifact", ("id", id)), bans.Artifacts, id => scenario.Artifacts.Contains(id)),
                     (id => Texts.Line("check.bans.unknown-spell", ("id", id)), bans.Spells, id => scenario.Spells.TryGet(id, out _)),
                     (id => Texts.Line("check.bans.unknown-skill", ("id", id)), bans.Skills, id => Heroes.BuiltInSkills.Contains(id)),
                 })
        {
            foreach (var id in ids.Where(i => !known(i)))
            {
                yield return new(IssueSeverity.Error, message(id));
            }
        }

        // What the author placed by hand stays.
        foreach (var hero in scenario.Heroes)
        {
            if (!hero.IsPlaceholder && hero.Definition is { } type && bans.BansHero(type))
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.bans.hero-type", ("hero", hero.Name)), hero.Position);
            }

            foreach (var artifact in hero.Artifacts.AllWorn.Select(w => w.Id).Concat(hero.Artifacts.Backpack).Where(bans.BansArtifact).Distinct())
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.bans.hero-artifact", ("hero", hero.Name), ("artifact", artifact)), hero.Position);
            }

            foreach (var spell in hero.IsPlaceholder ? [] : hero.Spells.Keys.Where(bans.BansSpell))
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.bans.hero-spell", ("hero", hero.Name), ("spell", spell)), hero.Position);
            }

            foreach (var skill in hero.IsPlaceholder ? [] : hero.Skills.Levels.Keys.Where(bans.BansSkill))
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.bans.hero-skill", ("hero", hero.Name), ("skill", skill)), hero.Position);
            }
        }

        foreach (var mapObject in scenario.Objects)
        {
            var name = (mapObject as Town)?.Name ?? mapObject.Definition.Name;
            var banned = mapObject switch
            {
                Prison { Hero: { } prisoner } when bans.BansHero(prisoner) => Texts.Line("check.bans.holds-hero", ("object", name), ("hero", prisoner)),
                ArtifactPickup { Artifact: { } artifact } when bans.BansArtifact(artifact) =>
                    Texts.Line("check.bans.is-artifact", ("object", name), ("artifact", artifact)),
                Shrine { Spell: { } spell } when bans.BansSpell(spell) => Texts.Line("check.bans.teaches-spell", ("object", name), ("spell", spell)),
                WitchHut hut when hut.Skills.Where(bans.BansSkill).Select(s => (Common.SkillId?)s).FirstOrDefault() is { } skill =>
                    Texts.Line("check.bans.teaches-skill", ("object", name), ("skill", skill)),
                Town town when town.FixedGuildSpells.Where(bans.BansSpell).Select(s => (Common.SpellId?)s).FirstOrDefault() is { } spell =>
                    Texts.Line("check.bans.guild-spell", ("object", name), ("spell", spell)),
                PandorasBox box when box.Contents.Artifacts.Where(bans.BansArtifact).Select(a => (Common.ArtifactId?)a).FirstOrDefault() is { } artifact =>
                    Texts.Line("check.bans.holds-artifact", ("object", name), ("artifact", artifact)),
                _ => null,
            };
            if (banned is not null)
            {
                yield return new(IssueSeverity.Warning, banned, mapObject.Position);
            }
        }
    }
}
