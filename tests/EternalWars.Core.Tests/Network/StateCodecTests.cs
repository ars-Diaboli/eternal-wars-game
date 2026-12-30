using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using EternalWars.Core.Network;

namespace EternalWars.Core.Tests.Network;

/// <summary>The pieces of a game a LAN host sends cross the wire whole (ADR-193): written, read back and written again, they read the same.</summary>
public class StateCodecTests
{
    [Fact]
    public void BattleSpellsTravelAsItemsWithoutTheirLazyCaches()
    {
        var spells = new ActiveSpellList
        {
            new ActiveSpell("arcana.magic-arrow", BattleSide.Defender, new SpellModifiers(Attack: 3, Status: SpellStatus.Controlled), 4),
        };
        var state = TestWorld.Create("A..B");
        var codec = new StateCodec(state);
        var before = codec.Write(spells)!.ToJsonString();
        Assert.Equal(3, spells.Modifiers.Attack);
        Assert.Equal(BattleSide.Defender, spells.Controller);
        Assert.Equal(before, codec.Write(spells)!.ToJsonString());
        var back = RoundTrip(state, spells);
        Assert.Equal(spells[0], Assert.Single(back));
        Assert.Equal(spells.Modifiers, back.Modifiers);
        Assert.Equal(spells.Controller, back.Controller);
        back.Clear();
        Assert.Null(back.Controller);
    }

    public static TheoryData<string> SmokeMaps() =>
        [.. Directory.GetFiles(SmokeFolder(), "*.ewmap.json").Select(Path.GetFileName).OfType<string>().Order()];

    [Fact]
    public void MixedLayouts_KeepTheirActualEntranceAndCatalogIdentity()
    {
        var state = TestWorld.Create("A..B");
        var current = state.ObjectCatalog.Get(BuiltInMapObjects.Marketplace);
        var legacy = BuiltInMapObjects.Legacy(current);
        Assert.Same(current, RoundTrip(state, current));
        Assert.Same(legacy, RoundTrip(state, legacy));
        Assert.Same(BuiltInMapObjects.LegacyVerticalCombatPlace, RoundTrip(state, BuiltInMapObjects.LegacyVerticalCombatPlace));
        Assert.False(legacy.Footprint.IsAdjacent);
        Assert.True(current.Footprint.IsAdjacent);
        var custom = current with { Footprint = new Footprint(["BA"]) };
        var back = RoundTrip(state, custom);
        Assert.True(back.Footprint.IsAdjacent);
        Assert.Equal(custom.Footprint.Rows, back.Footprint.Rows);
    }

    [Theory]
    [InlineData(GameStateDigest.EighthVersion, BuiltInCreatures.Imp, 3)]
    [InlineData(GameStateDigest.CurrentVersion, BuiltInCreatures.Imp, 2)]
    [InlineData(GameStateDigest.CurrentVersion, BuiltInCreatures.Archer, 2)]
    public void Dwelling_KeepsItsRecordedLayoutAndRecruitInSightAndInMemory(int version, string creature, int width)
    {
        var state = TestWorld.Create("A...B", ".....", ".....");
        var site = TestWorld.AddDwelling(state, creature, 2, 1);
        GameSession.FromRecord(state, version);
        var live = RoundTrip(state, site);
        Assert.Equal(width, live.Footprint.Width);
        Assert.Same(site.Definition, live.Definition);
        var remembered = RoundTrip(state, KnownObject.Of(site));
        var placeholder = Assert.IsType<CreatureDwelling>(remembered.CreatePlaceholder());
        Assert.Same(site.Definition, placeholder.Definition);
        Assert.Equal(site.Creature, placeholder.Creature);
        Assert.Equal(site.VisitPosition, placeholder.VisitPosition);
        Assert.Equal(width * 2, remembered.Cells().Count());
    }

    [Theory]
    [MemberData(nameof(SmokeMaps))]
    public void EveryHeroAndObjectOfAStartedGame_ReadsBackTheSame(string map)
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(Path.Combine(SmokeFolder(), map))));
        session.Start();
        var state = session.State;

        foreach (var hero in state.Heroes.Concat(state.GarrisonHeroes))
        {
            RoundTrip(state, hero);
        }

        foreach (var mapObject in state.Objects)
        {
            var back = RoundTrip(state, mapObject);
            Assert.Equal(mapObject.GetType(), back.GetType());
            Assert.Same(mapObject.Definition, back.Definition);
        }

        foreach (var known in state.Players.SelectMany(p => state.Memory.Of(p.Id)))
        {
            Assert.Equal(known, RoundTrip(state, known));
        }
    }

    [Fact]
    public void ASiege_TheBattleAndItsQuestion_ReadBackTheSame()
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(Path.Combine(SmokeFolder(), "siege.ewmap.json"))));
        session.Start();
        var events = new List<IEvent>();
        session.Events.Subscribe<IEvent>(events.Add);
        var attacker = session.State.HeroesOf(session.State.CurrentPlayer.Id).First();
        var town = session.State.ObjectsOf<EternalWars.Core.Domain.Towns.Town>().First(t => t.Owner != attacker.Owner);
        session.Execute(new MoveHeroCommand(attacker.Owner, attacker.Id, town.VisitPosition)).ThrowIfRejected();

        Assert.NotNull(session.State.Battle);
        RoundTrip(session.State, session.State.Battle);
        RoundTrip<PendingDecision>(session.State, session.State.PendingDecision!);
        Assert.All(events, e => Assert.Equal(e.GetType(), RoundTrip<IEvent>(session.State, e).GetType()));
    }

    [Fact]
    public void Write_NamesAFieldAlsoInABaseType_ByItsType_AndWritesStructsAndDictionaryEntries()
    {
        var codec = new StateCodec(new GameSession(MapConverter.ToGameState(MapSerializer.Load(Path.Combine(SmokeFolder(), "siege.ewmap.json")))).State);

        var written = codec.Write(new Derived(1, 2, new Spot(3, 4), new Dictionary<string, int> { ["a"] = 5, ["b"] = 6 }))!.ToJsonString();

        Assert.Equal("""{"Base.count":1,"Derived.count":2,"spot":{"X":3,"Y":4},"entries":[["a",5],["b",6]]}""", written);
    }

    [Fact]
    public void Write_EachKindOfScalarField_AsItsNumberStringOrBoolean_TheSameWrittenStraightToAWriter()
    {
        var codec = new StateCodec(new GameSession(MapConverter.ToGameState(MapSerializer.Load(Path.Combine(SmokeFolder(), "siege.ewmap.json")))).State);
        var scalars = MakeScalars();

        var written = codec.Write(scalars)!;

        Assert.Equal(
            """{"c":65,"u":"18446744073709551615","l":-9223372036854775808,"s":-3,"f":1.5,"m":2.25,"d":0.1,"b":true,"none":null,"text":"x\u0022\u003C","side":1,"some":7,"missing":null,"creature":"haven.pikeman","count":4}""",
            written.ToJsonString());
        Assert.Equal(Bytes(writer => written.WriteTo(writer)), Bytes(writer => codec.WriteTo(writer, scalars)));
    }

    private class Base(int count)
    {
#pragma warning disable CS9124 // the parameter is kept in a field on purpose: the test needs a base field of the same name
        private readonly int count = count;
#pragma warning restore CS9124

        public int BaseCount => count;
    }

    private sealed class Derived(int baseCount, int count, Spot spot, Dictionary<string, int> entries) : Base(baseCount)
    {
        private readonly int count = count;
        private readonly Spot spot = spot;
        private readonly Dictionary<string, int> entries = entries;

        public override string ToString() => $"{count} {spot} {entries.Count}";
    }

#pragma warning disable CS9113 // the parameters are kept in fields for the codec to write
    internal sealed class Scalars(
        char c, ulong u, long l, sbyte s, float f, decimal m, double d, bool b, string? none, string text, BattleSide side, int? some, int? missing,
        CreatureId creature, uint count)
    {
        private readonly char c = c;
        private readonly ulong u = u;
        private readonly long l = l;
        private readonly sbyte s = s;
        private readonly float f = f;
        private readonly decimal m = m;
        private readonly double d = d;
        private readonly bool b = b;
        private readonly string? none = none;
        private readonly string text = text;
        private readonly BattleSide side = side;
        private readonly int? some = some;
        private readonly int? missing = missing;
        private readonly CreatureId creature = creature;
        private readonly uint count = count;

        public override string ToString() => $"{c}{u}{l}{s}{f}{m}{d}{b}{none}{text}{side}{some}{missing}{creature}{count}";
    }
#pragma warning restore CS9113

    [Fact]
    public void AHerosKeptBonus_NeverCrossesTheWire_AndAViewsCopyWorksItOutAgain()
    {
        var host = TestWorld.Create("A..B");
        var hero = host.GetHero(TestWorld.A);
        hero.Artifacts.ReplaceWith(["centaurs-ax"], [], host.Artifacts);
        var before = new StateCodec(host).Write(hero)!.ToJsonString();
        _ = hero.Bonus; // worked out and kept: the hero's state is the same
        Assert.Equal(before, new StateCodec(host).Write(hero)!.ToJsonString());
        Assert.DoesNotContain("_bonus", before, StringComparison.Ordinal);
        Assert.DoesNotContain("Version", before, StringComparison.Ordinal);

        var view = TestWorld.Create("A..B");
        var shown = view.GetHero(TestWorld.A);
        Assert.Equal(shown.Attack, shown.TotalAttack); // kept before the copy
        var codec = new StateCodec(view);
        var sent = codec.Read<Hero>(System.Text.Json.Nodes.JsonNode.Parse(before))!;
        Assert.Equal(hero.TotalAttack, sent.TotalAttack);

        StateCodec.CopyInto(shown, sent);
        Assert.Equal(hero.TotalAttack, shown.TotalAttack);
    }

    private readonly struct Spot(int x, int y)
    {
        public readonly int X = x;
        public readonly int Y = y;
    }

    private static T RoundTrip<T>(GameState state, T value)
    {
        var codec = new StateCodec(state);
        var written = codec.Write(value);
        var back = codec.Read<T>(System.Text.Json.Nodes.JsonNode.Parse(written!.ToJsonString()))!;
        Assert.Equal(written.ToJsonString(), codec.Write(back)!.ToJsonString());

        // Written straight to a writer, the bytes are those of the node (what a LAN host hashes to find what changed).
        Assert.Equal(Bytes(writer => written.WriteTo(writer)), Bytes(writer => codec.WriteTo(writer, value)));
        return back;
    }

    internal static Scalars MakeScalars() =>
        new Scalars('A', ulong.MaxValue, long.MinValue, -3, 1.5f, 2.25m, 0.1, true, null, "x\"<", BattleSide.Defender, 7, null, "haven.pikeman", 4u);

    private static byte[] Bytes(Action<System.Text.Json.Utf8JsonWriter> write)
    {
        var buffer = new System.Buffers.ArrayBufferWriter<byte>();
        using (var writer = new System.Text.Json.Utf8JsonWriter(buffer))
        {
            write(writer);
        }

        return buffer.WrittenSpan.ToArray();
    }

    private static string SmokeFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found."), "tools", "smoke");
    }
}
