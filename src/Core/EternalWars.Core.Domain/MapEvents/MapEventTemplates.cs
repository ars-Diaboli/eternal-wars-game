using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.MapEvents;

/// <summary>
/// The starting points the editor's "Events" tab offers (EVT-6): a blank event of each kind, an action of every type and the usual conditions, each
/// valid on the map it is made for (ids taken from its catalogs), to be changed afterwards.
/// </summary>
public static class MapEventTemplates
{
    /// <summary>A new event: a hero event shows a message, a quest has one stage (reach level 2; a Quest Gate's quest as it must be), the rest are empty.</summary>
    public static MapEventDefinition Blank(string name, MapEventKind kind, IReadOnlyList<int>? towns = null) => kind switch
    {
        MapEventKind.Hero => new(name, kind, [new MessageAction(Texts.Line("event.starter.message"))]),
        MapEventKind.Quest => new(name, kind, []) { Stages = [QuestForms.Level(2, Texts.Line("event.starter.quest", ("level", 2)))] },
        MapEventKind.Town or MapEventKind.Captured => new(name, kind, []) { Towns = towns ?? [] },
        _ => new(name, kind, []),
    };

    /// <summary>One action of every type, with a label for the menu.</summary>
    public static IReadOnlyList<(string Label, EventAction Action)> Actions(GameState state, string? otherEvent = null, string? variable = null)
    {
        var creature = state.Creatures.All.OrderBy(c => c.Tier).ThenBy(c => c.Id).FirstOrDefault()?.Id ?? "creature";
        var line = state.Creatures.All.Where(c => !state.Creatures.IsUpgrade(c.Id)).OrderBy(c => c.Tier).ThenBy(c => c.Id).FirstOrDefault()?.Id ?? creature;
        var artifact = state.Artifacts.All.OrderBy(a => a.Id).FirstOrDefault()?.Id ?? "artifact";
        var spell = state.Spells.All.OrderBy(s => s.Level).ThenBy(s => s.Id).FirstOrDefault()?.Id ?? "spell";
        var hero = state.HeroRoster.All.OrderBy(h => h.Id).FirstOrDefault()?.Id ?? "hero";
        var x = variable ?? "x";
        return
        [
            (Texts.Line("event.add.message"), new MessageAction(Texts.Line("event.starter.write-message")) { Rewards = [new ResourceAction(ResourceType.Gold, new NumberExpr(500))] }),
            (Texts.Line("event.add.question"), new QuestionAction(Texts.Line("event.starter.write-question"),
                [new EventAnswer(Texts.Line("event.starter.yes"), []), new EventAnswer(Texts.Line("event.starter.no"), [])])),
            (Texts.Line("event.add.dialogue"), new DialogueAction([new DialogueLine(hero.Value, Texts.Line("event.starter.first-line")),
                new DialogueLine("", Texts.Line("event.starter.narrator"))])),
            (Texts.Line("event.add.end-game"), new EndGameAction(Won: true) { Text = Texts.Line("event.starter.goal") }),
            (Texts.Line("event.add.if"), new IfAction(new PlayerIsHumanCondition(), [])),
            (Texts.Line("event.add.repeat"), new RepeatAction(new NumberExpr(2), [])),
            (Texts.Line("event.add.while"), new WhileAction(new CompareCondition(new VariableExpr(x), CompareOp.Less, new NumberExpr(3)),
                [new SetVariableAction(x, VariableOp.Add, new NumberExpr(1))])),
            (Texts.Line("event.add.run"), new RunEventAction(otherEvent ?? "event")),
            (Texts.Line("event.add.stop"), new StopAction()),
            (Texts.Line("event.add.set-variable"), new SetVariableAction(x, VariableOp.Add, new NumberExpr(1))),
            (Texts.Line("event.add.disable"), new EnableEventAction(null, false)),
            (Texts.Line("event.add.remove-cell"), new RemoveCellAction()),
            (Texts.Line("event.add.resources"), new ResourceAction(ResourceType.Gold, new NumberExpr(500))),
            (Texts.Line("event.add.experience"), new ExperienceAction(new NumberExpr(500))),
            (Texts.Line("event.add.stat"), new PrimaryStatAction(PrimaryStat.Attack, new NumberExpr(1))),
            (Texts.Line("event.add.skill"), new SkillAction(BuiltInSkills.Logistics, SkillLevel.Basic)),
            (Texts.Line("event.add.artifact"), new ArtifactAction(artifact)),
            (Texts.Line("event.add.machine"), new WarMachineAction(WarMachineSlot.Tent)),
            (Texts.Line("event.add.spell-book"), new SpellBookAction()),
            (Texts.Line("event.add.spell"), new SpellAction(spell)),
            (Texts.Line("event.add.mana"), new ManaAction(new NumberExpr(10))),
            (Texts.Line("event.add.movement"), new MovementAction(new NumberExpr(500))),
            (Texts.Line("event.add.morale"), new MoraleAction(1, 0)),
            (Texts.Line("event.add.creatures"), new CreaturesAction(creature, new NumberExpr(5))),
            (Texts.Line("event.add.hire"), new AvailableCreaturesAction(line, new NumberExpr(5))),
            (Texts.Line("event.add.build"), new BuildAction(BuiltInBuildings.Tavern)),
            (Texts.Line("event.add.battle"), new BattleAction([new CreatureStack(creature, 10)])),
            (Texts.Line("event.add.reveal"), new RevealAction(0, 0, 0, 5)),
            (Texts.Line("event.add.hero"), new GiveHeroAction(hero)),
        ];
    }

    /// <summary>The usual conditions, for the "insert a condition" menu.</summary>
    public static IReadOnlyList<(string Label, EventCondition Condition)> Conditions(string? variable = null) =>
    [
        (Texts.Line("event.add.compare"), new CompareCondition(new VariableExpr(variable ?? "x"), CompareOp.GreaterOrEqual, new NumberExpr(1))),
        (Texts.Line("event.add.hero-level"), new CompareCondition(new QuantityExpr(Quantity.HeroLevel), CompareOp.GreaterOrEqual, new NumberExpr(5))),
        (Texts.Line("event.add.gold"), new CompareCondition(new QuantityExpr(Quantity.Resource, nameof(ResourceType.Gold)), CompareOp.GreaterOrEqual,
            new NumberExpr(1000))),
        (Texts.Line("event.add.day"), new CompareCondition(new QuantityExpr(Quantity.Day), CompareOp.Equal, new NumberExpr(7))),
        (Texts.Line("event.add.chance"), new CompareCondition(new RandomExpr(1, 2), CompareOp.Equal, new NumberExpr(1))),
        (Texts.Line("event.add.person"), new PlayerIsHumanCondition()),
        (Texts.Line("event.add.slot"), new PlayerIsCondition(0)),
        (Texts.Line("event.add.all"), new AllCondition([new PlayerIsHumanCondition(),
            new CompareCondition(new QuantityExpr(Quantity.Day), CompareOp.GreaterOrEqual, new NumberExpr(2))])),
        (Texts.Line("event.add.any"), new AnyCondition([new PlayerIsCondition(0), new PlayerIsCondition(1)])),
        (Texts.Line("event.add.not"), new NotCondition(new PlayerIsHumanCondition())),
    ];
}
