using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Raises a secondary skill of the hero, up to its maximum, while its group has a free slot (EVT-4 a).</summary>
internal sealed class SkillHandler : HeroActionHandler<SkillAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, SkillAction action)
    {
        if (!BuiltInSkills.Contains(action.Skill))
        {
            return;
        }

        var id = BuiltInSkills.Resolve(action.Skill);
        var level = (SkillLevel)Math.Min((int)action.Level, (int)BuiltInSkills.Get(id).MaxLevel);
        if (hero.Skills.TryRaiseTo(id, level))
        {
            context.Events.Publish(new MapEventSkillGained(hero.Id, id, level));
        }
    }

    protected override KeyedLine Describe(GameState state, SkillAction action) =>
        KeyedLine.Of("event.gain.skill", ("skill", NameOf(action)), ("level", action.Level));

    protected override string Line(SkillAction action, GameState? state) => Texts.Line("event.do.skill", ("skill", NameOf(action)), ("level", action.Level));

    private static string NameOf(SkillAction action) => BuiltInSkills.Contains(action.Skill) ? BuiltInSkills.Get(action.Skill).Name : action.Skill.Value;

    protected override EventWorth Worth(IMapEventValuer valuer, SkillAction action) =>
        valuer.Hero is { } hero && BuiltInSkills.Contains(action.Skill) && BuiltInSkills.Resolve(action.Skill) is var id && hero.Skills.CanRaise(id)
            ? EventWorth.Gain(1000 * Math.Max(0, (int)action.Level - (int)hero.Skills.Level(id)))
            : EventWorth.Nothing;
}
