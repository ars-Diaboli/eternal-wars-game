using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Scenarios;

/// <summary>
/// The prologue (CAMP-1, ADR-118, ADR-474): Border Watch's first map and the game's tutorial. Maren Holt rides out of Greywatch along the
/// border road: piles and a sawmill, wolves on the road, bandits at the ford, then the Hollow Keep, a Necropolis vanguard's town with a small
/// hero. Taking the keep wins. The hints are map event messages marked <see cref="MessageAction.Hint"/>, which a person can turn off.
/// </summary>
public static partial class BorderWatchCampaign
{
    public const string Prologue = "Border Watch: Prologue";

    /// <summary>The story's turn: at the border, short of the ford, the keep in sight beyond it.</summary>
    private const string BorderCell = "the border";

    /// <summary>
    /// 36 × 22: Greywatch in the north-west, the border road east along row 9 to the ford (columns 20–21, rows 8–10) and on to the Hollow Keep in
    /// the north-east, on ash-grey ground.
    /// </summary>
    private static GameState CreatePrologue(ContentCatalogs content)
    {
        var rows = Enumerable.Range(0, 22)
            .Select(y => string.Concat(Enumerable.Range(0, 36).Select(x => PrologueGround(x, y))))
            .ToList();
        var sketch = new MapSketch(content, Prologue, "Ride the border road from Greywatch, clear it, and take the undead keep beyond the ford.", rows);
        sketch.Map.SetRoad(new MapPosition(4, 8), RoadType.Dirt);
        Road(sketch.Map, 9, 4, 25);
        for (var y = 10; y <= 12; y++)
        {
            sketch.Map.SetRoad(new MapPosition(25, y), RoadType.Dirt);
        }

        Road(sketch.Map, 12, 26, 30);
        var greywatch = Settle(sketch.AddTown(TownIds.Haven, 1, 1, Blue, "Greywatch"), content);
        var keep = Settle(sketch.AddTown(TownIds.Necropolis, 27, 5, Red, "Hollow Keep"), content);
        keep.Garrison.Set(0, new CreatureStack("necropolis.skeleton", 20));
        keep.Garrison.Set(1, new CreatureStack("necropolis.ghoul", 3));

        PlaceMine(sketch, ResourceType.Lumber, 10, 6);
        PlaceMine(sketch, ResourceType.Ore, 14, 11);
        sketch.Pile(ResourceType.Gold, 8, 11, 500);
        sketch.Pile(ResourceType.Lumber, 9, 7, 5);
        sketch.Pile(ResourceType.Ore, 13, 13, 5);
        sketch.Place(BuiltInMapObjects.TreasureChest, 17, 7);
        sketch.Monster(BuiltInCreatures.Wolf, 8, 13, 9);
        sketch.Monster("neutral.bandit", 8, 20, 9);
        sketch.Pile(ResourceType.Gold, 24, 16, 750);
        sketch.Pile(ResourceType.Sulfur, 31, 16, 4);

        var maren = sketch.AddHero(1, Blue, 6, 9, Maren, Army.Of(new("haven.pikeman", 27), new("haven.archer", 8)));
        var vexa = sketch.AddHero(2, Red, 29, 15, "necropolis.vexa", Army.Of(new("necropolis.skeleton", 15), new("necropolis.ghoul", 2)));

        var state = sketch.Build(Players(), [maren, vexa]);
        state.Setup.SetMapEvents(new MapEventSet
        {
            Cells = [new EventCell(8, 9, 0, "piles and mines"), new EventCell(10, 9, 0, "wolves"), new EventCell(17, 9, 0, BorderCell)],
            Events = [Welcome(), TheTown(greywatch), Piles(), Wolves(), FirstBattle(), NewWeek(), TheBorder(), KeepTaken(keep)],
        });
        return state;
    }

    /// <summary>Grass and some rough ground on Haven's side, the river with its ford, ash and dirt on the undead side.</summary>
    private static char PrologueGround(int x, int y) => x switch
    {
        20 or 21 => y is >= 8 and <= 10 ? 'd' : '~',
        > 21 => (x + 2 * y) % 7 == 0 ? 'd' : 'w',
        _ => (x * 3 + y) % 13 == 0 ? 'r' : 'g',
    };

    private static void PlaceMine(MapSketch sketch, ResourceType resource, int x, int y) => sketch.Place(BuiltInMapObjects.MineId(resource), x, y);

    /// <summary>A hint (ADR-474): a message a person may turn off.</summary>
    private static MessageAction Hint(string text) => new(text) { Hint = true };

    /// <summary>Day 1: the story, then how to move and end the day.</summary>
    private static MapEventDefinition Welcome() => new("welcome", MapEventKind.Player,
    [
        new IfAction(new AllCondition([new PlayerIsHumanCondition(), Day(1)]),
        [
            new DialogueAction(
            [
                new DialogueLine("", "Greywatch, on Haven's eastern border. Beyond the river lie the ash fields of the Ashen Court."),
                new DialogueLine(Maren, "Riders say the dead have raised a keep on the far bank. Before we hold the border, we must learn its road."),
            ]),
            Hint("Your hero is Maren Holt. Click a tile to see her path, then click it again, or press Space, to walk. The part of the path she "
                + "can walk today is marked; the rest she walks on the days after."),
            Hint("When she has walked as far as she can today, end the day with End turn (Z). Each new day her movement comes back."),
            new EnableEventAction(null, false),
        ]),
    ]);

    /// <summary>Day 1, the town: building and hiring.</summary>
    private static MapEventDefinition TheTown(Town greywatch) => new("greywatch", MapEventKind.Town,
    [
        new IfAction(new AllCondition([new PlayerIsCondition(Blue.Value), Day(1)]),
        [
            Hint("Greywatch is yours. Open it from the town list to build, one building a day, and to hire the creatures its dwellings raise. "
                + "Gold comes in every day; the town hall raises more."),
        ]),
        new EnableEventAction(null, false),
    ]) { Towns = [greywatch.Id.Value] };

    /// <summary>On the road, before the first pile and the sawmill.</summary>
    private static MapEventDefinition Piles() => new("piles and mines", MapEventKind.Hero,
    [
        new IfAction(new PlayerIsHumanCondition(),
        [
            Hint("Gold, wood and ore lie about the land. Walk onto a pile to take it. A mine is worth more: walk into its entrance, raise your "
                + "flag, and it pays every day until someone takes it from you."),
            new RemoveCellAction(),
        ]),
    ]);

    /// <summary>Before the wolves on the road.</summary>
    private static MapEventDefinition Wolves() => new("wolves", MapEventKind.Hero,
    [
        new IfAction(new PlayerIsHumanCondition(),
        [
            new DialogueAction([new DialogueLine(Maren, "Wolves, on the road itself. The dead have driven them west.")]),
            Hint("Monsters guard roads and treasure, and attack a hero who walks next to them. Right-click one to see how many there are and how "
                + "strong; walk into them to fight. In battle your stacks take turns: click a tile to move, an enemy to attack."),
            new RemoveCellAction(),
        ]),
    ]);

    /// <summary>After the person's first won battle.</summary>
    private static MapEventDefinition FirstBattle() => new("first battle", MapEventKind.Battle,
    [
        new IfAction(new PlayerIsHumanCondition(),
        [
            Hint("A won battle gives experience. With enough of it a hero gains a level: a primary skill, and a secondary skill you choose. "
                + "Fallen creatures do not come back; hire more in your towns."),
            new EnableEventAction(null, false),
        ]),
    ]);

    /// <summary>Day 8: the week's growth.</summary>
    private static MapEventDefinition NewWeek() => new("new week", MapEventKind.Player,
    [
        new IfAction(new AllCondition([new PlayerIsHumanCondition(), Day(8)]),
        [
            Hint("A new week: the dwellings in your towns have raised new creatures. Hire them in Greywatch, then bring them to Maren, or let "
                + "her walk back to fetch them."),
            new EnableEventAction(null, false),
        ]),
    ]);

    /// <summary>Short of the ford: the bandits on it and the keep beyond it in sight.</summary>
    private static MapEventDefinition TheBorder() => new(BorderCell, MapEventKind.Hero,
    [
        new IfAction(new PlayerIsHumanCondition(),
        [
            new DialogueAction(
            [
                new DialogueLine("", "Past the ford the grass turns to ash. On a rise to the north-east stands the Hollow Keep."),
                new DialogueLine(Maren, "Bandits hold the ford, and the dead hold the keep. Then we take both."),
            ]),
            Hint("An enemy town is taken by walking into its gate and beating the troops that hold it. Then it is yours, with its buildings, its "
                + "income and its creatures. Take the Hollow Keep to win."),
            new RemoveCellAction(),
        ]),
    ]);

    /// <summary>The keep falls to Blue: the map is won.</summary>
    private static MapEventDefinition KeepTaken(Town keep) => new("keep taken", MapEventKind.Captured,
    [
        new IfAction(new PlayerIsCondition(Blue.Value),
        [
            new DialogueAction([new DialogueLine(Maren, "The keep is ours. Send word to Greywatch: the dead are gathering at the Grey Ford.")]),
            new EndGameAction(Won: true) { Text = "The Hollow Keep has fallen: the border road is open." },
        ]),
    ]) { Towns = [keep.Id.Value] };
}
