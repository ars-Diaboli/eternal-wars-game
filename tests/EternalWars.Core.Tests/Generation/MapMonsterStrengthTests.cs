using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>The map's monster strength (RMG-17, ADR-420): weak, normal or strong multiplies every guard the generator places.</summary>
public class MapMonsterStrengthTests
{
    [Fact]
    public void TheStrength_MultipliesAGuardsPower()
    {
        Assert.Equal([MapMonsterStrength.Weak, MapMonsterStrength.Normal, MapMonsterStrength.Strong], MapMonsters.Choices);
        Assert.Equal(1000, MapMonsters.Apply(1000, MapMonsterStrength.Normal));
        Assert.Equal(500, MapMonsters.Apply(1000, MapMonsterStrength.Weak));
        Assert.Equal(1500, MapMonsters.Apply(1000, MapMonsterStrength.Strong));
        Assert.Equal(1, MapMonsters.Apply(1, MapMonsterStrength.Weak)); // a guard keeps some power
        Assert.Equal(0, MapMonsters.Apply(0, MapMonsterStrength.Strong)); // no guard stays none
    }

    /// <summary>Every guard's power on the map: monsters, mine guards and garrisons, as count × fight value.</summary>
    private static long GuardPower(GeneratedMap map)
    {
        var creatures = CreatureCatalog.Default;
        long Power(EternalWars.Core.Domain.Common.CreatureId creature, int? count) => (long)creatures.Get(creature).FightValue * (count ?? 0);
        return map.Objects.OfType<MonsterGuard>().Sum(g => Power(g.Creature, g.Count))
               + map.Objects.OfType<Mine>().Where(m => m.Guard is not null).Sum(m => Power(m.Guard!.Creature, m.Guard.Count ?? 0))
               + map.Objects.OfType<Town>().Where(t => t.Owner is null).SelectMany(t => t.Garrison.Stacks).Sum(s => Power(s.Stack.Creature, s.Stack.Count));
    }

    [Theory]
    [InlineData(MapMonsterStrength.Weak, 0.4, 0.65)]
    [InlineData(MapMonsterStrength.Strong, 1.35, 1.65)]
    public void AWeakOrStrongMap_HasItsGuardsThatMuchWeakerOrStronger(MapMonsterStrength strength, double low, double high)
    {
        var template = BuiltInTemplates.Find("duel")!;
        var normal = Enumerable.Range(1, 4).Sum(seed => GuardPower(MapGenerator.Generate(template, 96, (ulong)seed)));
        var changed = Enumerable.Range(1, 4).Sum(seed => GuardPower(MapGenerator.Generate(template, 96, (ulong)seed, monsters: strength)));

        Assert.InRange((double)changed / normal, low, high);
    }

    [Fact]
    public void TheStrength_LeavesTheTreasureAndTheLayoutAsTheyAre()
    {
        var template = BuiltInTemplates.Find("duel")!;
        var normal = MapGenerator.Generate(template, 72, 5);
        var strong = MapGenerator.Generate(template, 72, 5, monsters: MapMonsterStrength.Strong);

        Assert.Equal(MapMonsterStrength.Strong, strong.Monsters);
        Assert.Equal(normal.Piles.Select(p => (p.Zone, p.Value, p.Guard is null)), strong.Piles.Select(p => (p.Zone, p.Value, p.Guard is null)));
        Assert.Equal(normal.Passages.Select(p => p.Anchor), strong.Passages.Select(p => p.Anchor));
    }

    [Fact]
    public void AGeneratedGame_SavesItsMonsterStrength_AndAnOlderSaveReadsAsNormal()
    {
        var template = BuiltInTemplates.Find("duel")!;
        var (state, generation) = MapGenerator.Build(template, 72, 6, [new PlayerSetup(0, "Red", true, TownIds.Haven), new PlayerSetup(1, "Blue", false, TownIds.Inferno)],
            new GameOptions(Seed: 6), monsters: MapMonsterStrength.Weak);
        var session = new GameSession(state);
        session.Start();
        session.Execute(new EndTurnCommand(state.CurrentPlayer.Id)).ThrowIfRejected();

        var record = GameReplay.Record(MapConverter.ToDocument(state), session, generated: GenerationInfo.Of(template.Name, 72, 6, generation.Attempt, MapMonsterStrength.Weak));
        var json = GameRecordSerializer.Serialize(record);
        var loaded = GameRecordSerializer.Deserialize(json);

        Assert.Equal(MapMonsterStrength.Weak, loaded.Generated!.Monsters);
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        Assert.Equal("Weak", (string?)node["generated"]!["monsters"]);
        node["generated"]!.AsObject().Remove("monsters"); // a version 7 file
        node["formatVersion"] = 7;
        Assert.Equal(MapMonsterStrength.Normal, GameRecordSerializer.Deserialize(node.ToJsonString()).Generated!.Monsters);
    }

    [Fact]
    public void TheEditorsDescription_NamesAStrengthOtherThanNormal()
    {
        var template = BuiltInTemplates.Find("duel")!;

        Assert.Contains("strong monsters", EditorMapGenerator.Generate(template, 72, 2, monsters: MapMonsterStrength.Strong).Scenario.Map.Description, StringComparison.Ordinal);
        Assert.DoesNotContain("monsters", EditorMapGenerator.Generate(template, 72, 2).Scenario.Map.Description, StringComparison.Ordinal);
    }
}
