namespace EternalWars.Core.Domain.Heroes;

/// <summary>A skill on the hero screen's table: what the hero learned of it, and with what its artifacts add.</summary>
/// <param name="Skill">The skill.</param>
/// <param name="Learned">The level the hero learned.</param>
/// <param name="Level">The level it fights and travels with: learned, plus what its artifacts add.</param>
public sealed record SkillCell(SkillDefinition Skill, SkillLevel Learned, SkillLevel Level)
{
    /// <summary>Whether the hero has the skill at all (learned, or from an artifact); the table shows the rest half visible.</summary>
    public bool Known => Level > SkillLevel.None;
}

/// <summary>A group's row on the hero screen's table: its points ("Might 4/10") and all three of its skills, learned or not.</summary>
public sealed record SkillGroupRow(SkillGroup Group, int Points, IReadOnlyList<SkillCell> Skills);

/// <summary>
/// The hero screen's secondary skills (ADR-463): each group the hero has (a skill of it learned, or added by an artifact) as a whole row of its
/// three skills in the catalogue's order, the groups in the catalogue's order too.
/// </summary>
public static class HeroSkillTable
{
    public static IReadOnlyList<SkillGroupRow> Of(Hero hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        var rows = new List<SkillGroupRow>();
        foreach (var group in BuiltInSkills.Groups)
        {
            var cells = BuiltInSkills.SkillsOf(group.Id).Select(s => new SkillCell(s, hero.Skills.Level(s.Id), hero.SkillLevelOf(s.Id))).ToList();
            if (cells.Any(c => c.Known))
            {
                rows.Add(new SkillGroupRow(group, PointsIn(hero, group), cells));
            }
        }

        return rows;
    }

    /// <summary>The points the hero has learned in a group's skills, without what artifacts add: at most <see cref="SkillGroup.Points"/>.</summary>
    public static int PointsIn(Hero hero, SkillGroup group)
    {
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(group);
        return BuiltInSkills.SkillsOf(group.Id).Sum(s => (int)hero.Skills.Level(s.Id));
    }
}
