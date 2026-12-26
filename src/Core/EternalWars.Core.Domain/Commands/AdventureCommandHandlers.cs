using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Turns;

namespace EternalWars.Core.Domain.Commands;

/// <summary>The adventure map's commands: moving, ending the turn, a guard's offer, a level-up, a hero's army, dismissing a hero, adventure spells and digging.</summary>
internal static class AdventureCommandHandlers
{
    internal static void Register(
        CommandHandlers handlers, HeroMovementService movement, TurnService turns, GuardService guards, ProgressionService progression, ArmyService armies,
        AdventureMagicService magic, GrailService grail, HeroDismissalService dismissals)
    {
        handlers.AddWithOutcome<StepHeroCommand>(c => movement.TryStep(c.Hero, c.Direction, c.Passing));
        handlers.AddWithOutcome<MoveHeroCommand>(c => movement.MoveTo(c.Hero, c.Target, c.StopAfter));
        handlers.Add<EndTurnCommand>(_ => turns.EndTurn());
        handlers.Add<RespondToGuardCommand>(c => guards.Respond(c.Accept));
        handlers.Add<ChooseSkillCommand>(c => progression.Choose(c.Skill));
        handlers.Add<MoveStackCommand>(c => armies.MoveStack(c.Player, c.FromHero, c.FromSlot, c.ToHero, c.ToSlot, c.Count));
        handlers.AddWithOutcome<ArrangeArmyCommand>(c => armies.Arrange(c.Player, c.Army, c.Slot, c.Arrangement, c.Other, c.Count));
        handlers.Add<SetFormationCommand>(c => armies.SetFormation(c.Hero, c.Formation));
        handlers.Add<DismissStackCommand>(c => armies.Dismiss(c.Player, c.Slot, c.Hero, c.Town));
        handlers.Add<DismissHeroCommand>(c => dismissals.Dismiss(c.Player, c.Hero));
        handlers.Add<CastAdventureSpellCommand>(c => magic.Cast(c.Player, c.Hero, c.Spell, c.Target));
        handlers.Add<DigCommand>(c => grail.Dig(c.Hero));
    }
}
