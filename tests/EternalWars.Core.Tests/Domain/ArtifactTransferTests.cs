using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The exchange's moves of everything at once (ADR-407): <see cref="TransferArtifactsCommand"/>, <see cref="UnequipAllCommand"/> and
/// <see cref="GiveWarMachinesCommand"/>, with relics, full slots and a full backpack.
/// </summary>
public class ArtifactTransferTests
{
    private const string Magi = "ring-of-the-magi"; // a ring that blocks the neck and the cloak
    private static readonly ArtifactId[] FullBackpack = [.. Enumerable.Repeat(new ArtifactId("iron-band"), ArtifactSlots.BackpackSize)];

    private static Hero Outfit(GameState state, HeroId id, ArtifactId[]? worn = null, ArtifactId[]? backpack = null)
    {
        var hero = state.GetHero(id);
        hero.Artifacts.ReplaceWith(worn ?? [], backpack ?? [], state.Artifacts);
        return hero;
    }

    /// <summary>A and C of Blue met: their exchange is open.</summary>
    private static (GameSession Session, Hero A, Hero C) Meeting(Action<GameState> outfit)
    {
        var state = Create("AC.B");
        outfit(state);
        var session = Start(state);
        session.Step(A, Direction.East);
        Assert.IsType<EternalWars.Core.Domain.Decisions.HeroExchangeDecision>(state.PendingDecision);
        return (session, state.GetHero(A), state.GetHero(C));
    }

    private static string? Transfer(GameSession session, HeroId from, HeroId to, ArtifactTransfer kind) =>
        session.Execute(new TransferArtifactsCommand(Blue, from, to, kind)).Error;

    private static string Doll(Hero hero) => hero.Artifacts.ToString();

    // Give all ------------------------------------------------------------------------------------------------

    [Fact]
    public void GiveAll_WearsWhatFitsTheReceiver_CarriesTheRest_AndMovesTheBackpack()
    {
        var (session, a, c) = Meeting(state =>
        {
            Outfit(state, A, worn: ["centaurs-ax", "scholars-cap", "iron-band"], backpack: ["pilgrims-boots"]);
            Outfit(state, C, worn: ["rusted-blade"]);
        });
        var events = new List<IEvent>();
        session.Events.Subscribe<ArtifactGiven>(events.Add);
        session.Events.Subscribe<ArtifactEquipped>(events.Add);

        Assert.Null(Transfer(session, A, C, ArtifactTransfer.All));

        Assert.True(a.Artifacts.IsEmpty);
        Assert.Equal(a.Attack, a.TotalAttack);
        Assert.Equal(["rusted-blade"], c.Artifacts.Worn(ArtifactSlot.Weapon)); // its weapon slot was taken: the axe is carried
        Assert.Equal(["scholars-cap"], c.Artifacts.Worn(ArtifactSlot.Head));
        Assert.Equal(["iron-band"], c.Artifacts.Worn(ArtifactSlot.Ring));
        Assert.Equal(["pilgrims-boots", "centaurs-ax"], c.Artifacts.Backpack); // carried stays carried
        Assert.Equal(4, events.OfType<ArtifactGiven>().Count());
        Assert.Equal(2, events.OfType<ArtifactEquipped>().Count());
    }

    [Fact]
    public void GiveAll_TakesBothCopiesOfAnArtifactWornAndCarried()
    {
        var (session, a, c) = Meeting(state =>
        {
            Outfit(state, A, worn: ["centaurs-ax"], backpack: ["centaurs-ax", "iron-band"]);
            Outfit(state, C, worn: ["rusted-blade"]);
        });

        Assert.Null(Transfer(session, A, C, ArtifactTransfer.All));
        Assert.True(a.Artifacts.IsEmpty);
        Assert.Equal(["centaurs-ax", "iron-band", "centaurs-ax"], c.Artifacts.Backpack); // the carried ones, then the worn one with no free slot
        Assert.Equal(["rusted-blade"], c.Artifacts.Worn(ArtifactSlot.Weapon));
    }

    [Fact]
    public void GiveAll_MovesAWornRelicWhole_WornWhenItsBlockedSlotsAreFree_ElseCarried()
    {
        var (session, a, c) = Meeting(state =>
        {
            Outfit(state, A, worn: [Magi]);
            Outfit(state, C, worn: ["iron-band", "ring-of-the-wayfarer"]); // both ring places taken
        });

        Assert.Null(Transfer(session, A, C, ArtifactTransfer.All));
        Assert.Equal([new ArtifactId(Magi)], c.Artifacts.Backpack);
        Assert.Equal(0, c.Artifacts.Blocked(ArtifactSlot.Neck));
        Assert.Equal(0, a.Artifacts.Blocked(ArtifactSlot.Neck)); // the giver's blocked slots are free again
    }

    [Fact]
    public void GiveAll_PutsARelicOnTheReceiver_WithItsBlockedSlots()
    {
        var (session, a, c) = Meeting(state => Outfit(state, A, worn: [Magi]));
        var power = a.Bonus.SpellPower; // the relic's and its pieces'

        Assert.Null(Transfer(session, A, C, ArtifactTransfer.All));
        Assert.Equal([new ArtifactId(Magi)], c.Artifacts.Worn(ArtifactSlot.Ring));
        Assert.Equal(1, c.Artifacts.Blocked(ArtifactSlot.Neck));
        Assert.Equal(1, c.Artifacts.Blocked(ArtifactSlot.Cloak));
        Assert.Empty(c.Artifacts.Backpack);
        Assert.Equal(c.SpellPower + power, c.TotalSpellPower);
        Assert.Equal(a.SpellPower, a.TotalSpellPower);
    }

    [Fact]
    public void GiveAll_IntoAFullBackpack_IsRefusedWhole()
    {
        var (session, a, c) = Meeting(state =>
        {
            Outfit(state, A, worn: ["scholars-cap"], backpack: ["pilgrims-boots"]);
            Outfit(state, C, backpack: FullBackpack);
        });
        var before = (Doll(a), Doll(c));

        Assert.Contains("room for 0", Transfer(session, A, C, ArtifactTransfer.All)); // the cap would fit, the boots would not
        Assert.Equal(before, (Doll(a), Doll(c)));
    }

    [Fact]
    public void GiveAll_WithNothing_OrWithoutAnExchange_IsRefused()
    {
        var state = Create("AC.B");
        Outfit(state, A, worn: ["scholars-cap"]);
        var session = Start(state);

        Assert.Contains("exchange", Transfer(session, A, C, ArtifactTransfer.All));
        session.Step(A, Direction.East);
        Assert.Contains("no artifacts", Transfer(session, C, A, ArtifactTransfer.All));
        Assert.Contains("itself", Transfer(session, A, A, ArtifactTransfer.All));
        Assert.Contains("does not belong", session.Execute(new TransferArtifactsCommand(Blue, A, B, ArtifactTransfer.All)).Error);
    }

    // The backpack and the worn sets --------------------------------------------------------------------------

    [Fact]
    public void GiveBackpack_MovesOnlyTheCarried_WhenTheReceiverHasRoom()
    {
        var (session, a, c) = Meeting(state =>
        {
            Outfit(state, A, worn: ["scholars-cap"], backpack: ["pilgrims-boots", "iron-band"]);
            Outfit(state, C, backpack: FullBackpack[..49]);
        });

        Assert.Contains("room for 1 more artifact, not 2", Transfer(session, A, C, ArtifactTransfer.Backpack));
        session.Execute(new EquipArtifactCommand(Blue, C, "iron-band")).ThrowIfRejected(); // one ring out of the backpack: room for two now
        Assert.Null(Transfer(session, A, C, ArtifactTransfer.Backpack));
        Assert.Equal(["scholars-cap"], a.Artifacts.Worn(ArtifactSlot.Head));
        Assert.Empty(a.Artifacts.Backpack);
        Assert.Equal(["pilgrims-boots", "iron-band"], c.Artifacts.Backpack.TakeLast(2));
        Assert.Contains("carries nothing", Transfer(session, A, C, ArtifactTransfer.Backpack));
    }

    [Fact]
    public void SwapWorn_TradesTheWornSets_RelicsAndBlockedSlotsIncluded_TheBackpacksStaying()
    {
        var (session, a, c) = Meeting(state =>
        {
            Outfit(state, A, worn: [Magi, "iron-band", "centaurs-ax"], backpack: ["pilgrims-boots"]);
            Outfit(state, C, worn: ["rusted-blade", "badge-of-courage", "weathered-cloak", "ring-of-the-wayfarer"], backpack: FullBackpack);
        });
        var wornA = a.Artifacts.AllWorn.ToList();
        var wornC = c.Artifacts.AllWorn.ToList();

        Assert.Null(Transfer(session, A, C, ArtifactTransfer.SwapWorn)); // a full backpack does not matter

        Assert.Equal(wornC, a.Artifacts.AllWorn);
        Assert.Equal(wornA, c.Artifacts.AllWorn);
        Assert.Equal(1, c.Artifacts.Blocked(ArtifactSlot.Neck));
        Assert.Equal(0, a.Artifacts.Blocked(ArtifactSlot.Neck));
        Assert.Equal(["pilgrims-boots"], a.Artifacts.Backpack);
        Assert.Equal(ArtifactSlots.BackpackSize, c.Artifacts.Backpack.Count);
        Assert.Equal(c.Attack + 2, c.TotalAttack); // the axe
    }

    [Fact]
    public void SwapWorn_OfTheSameWornSets_IsRefused_AndNotLogged()
    {
        var (session, a, _) = Meeting(state =>
        {
            Outfit(state, A, worn: ["iron-band", "centaurs-ax"]);
            Outfit(state, C, worn: ["iron-band", "centaurs-ax"]);
        });
        var logged = session.CommandLog.Count;
        var doll = Doll(a);

        Assert.Contains("the same artifacts", Transfer(session, A, C, ArtifactTransfer.SwapWorn));
        Assert.Equal(logged, session.CommandLog.Count);
        Assert.Equal(doll, Doll(a));
    }

    [Fact]
    public void EquippingAnArtifact_OverTheSameOneWornInItsFullSlot_IsRefused_AndNotLogged()
    {
        var (session, a, _) = Meeting(state => Outfit(state, A, worn: ["centaurs-ax"], backpack: ["centaurs-ax"]));
        var logged = session.CommandLog.Count;
        var doll = Doll(a);

        Assert.Contains("already", session.Execute(new EquipArtifactCommand(Blue, A, new ArtifactId("centaurs-ax"))).Error);
        Assert.Equal(logged, session.CommandLog.Count);
        Assert.Equal(doll, Doll(a));
    }

    [Fact]
    public void SwapWorn_WithNothingWorn_IsRefused()
    {
        var (session, _, _) = Meeting(state => Outfit(state, A, backpack: ["iron-band"]));

        Assert.Contains("Neither", Transfer(session, A, C, ArtifactTransfer.SwapWorn));
    }

    [Fact]
    public void Transfers_ReadyARelicTheReceiverNowWearsEveryPieceOf()
    {
        var (session, _, _) = Meeting(state =>
        {
            Outfit(state, A, worn: ["ring-of-conjuring"]);
            Outfit(state, C, worn: ["collar-of-conjuring", "cape-of-conjuring"]);
        });
        var ready = new List<RelicReady>();
        session.Events.Subscribe<RelicReady>(ready.Add);

        Assert.Null(Transfer(session, A, C, ArtifactTransfer.All));
        Assert.Equal([new RelicReady(C, Magi)], ready);
    }

    // Take off everything -------------------------------------------------------------------------------------

    [Fact]
    public void UnequipAll_PutsEverythingWornInTheBackpack_ARelicWhole_WhenThereIsRoom()
    {
        var state = Create("A..B");
        var a = Outfit(state, A, worn: [Magi, "scholars-cap"], backpack: FullBackpack[..47]);
        var session = Start(state);
        var off = new List<ArtifactUnequipped>();
        session.Events.Subscribe<ArtifactUnequipped>(off.Add);

        session.Execute(new UnequipAllCommand(Blue, A)).ThrowIfRejected();

        Assert.Empty(a.Artifacts.AllWorn);
        Assert.Equal(0, a.Artifacts.Blocked(ArtifactSlot.Neck));
        Assert.Equal([new ArtifactId("scholars-cap"), new ArtifactId(Magi)], a.Artifacts.Backpack.TakeLast(2)); // in paper-doll order
        Assert.Equal(a.SpellPower, a.TotalSpellPower);
        Assert.Equal(2, off.Count);
        Assert.Contains("wears nothing", session.Execute(new UnequipAllCommand(Blue, A)).Error);
    }

    [Fact]
    public void UnequipAll_WithoutRoomForAll_ChangesNothing()
    {
        var state = Create("A..B");
        var a = Outfit(state, A, worn: ["scholars-cap", "iron-band"], backpack: FullBackpack[..49]);
        var session = Start(state);
        var before = Doll(a);

        Assert.Contains("room for 1", session.Execute(new UnequipAllCommand(Blue, A)).Error);
        Assert.Equal(before, Doll(a));
        Assert.False(session.Execute(new UnequipAllCommand(Blue, B)).IsAccepted); // Red's hero
    }

    // War machines --------------------------------------------------------------------------------------------

    [Fact]
    public void GiveWarMachines_HandsOverEveryMachineTheReceiverLacks()
    {
        var (session, a, c) = Meeting(state =>
        {
            state.GetHero(A).SetWarMachines([WarMachineSlot.Offensive, WarMachineSlot.Tent, WarMachineSlot.Cart]);
            state.GetHero(C).SetWarMachines([WarMachineSlot.Tent]);
        });
        var given = new List<WarMachineGiven>();
        session.Events.Subscribe<WarMachineGiven>(given.Add);

        session.Execute(new GiveWarMachinesCommand(Blue, A, C)).ThrowIfRejected();

        Assert.Equal([WarMachineSlot.Tent], a.WarMachines);
        Assert.Equal([WarMachineSlot.Offensive, WarMachineSlot.Tent, WarMachineSlot.Cart], c.WarMachines.Order());
        Assert.Equal(2, given.Count);
        Assert.Contains("already has every machine", session.Execute(new GiveWarMachinesCommand(Blue, A, C)).Error);
    }

    [Fact]
    public void GiveWarMachines_OnlyWhileTheExchangeIsOpen()
    {
        var state = Create("AC.B");
        state.GetHero(C).SetWarMachines([]);
        var session = Start(state);

        Assert.Contains("exchange", session.Execute(new GiveWarMachinesCommand(Blue, A, C)).Error);
        session.Step(A, Direction.East);
        Assert.Contains("has no war machine", session.Execute(new GiveWarMachinesCommand(Blue, C, A)).Error);
    }

    // The spine's greyed reasons ------------------------------------------------------------------------------

    /// <summary>The preview says what the command would: the same refusal, or null when it is taken.</summary>
    private static void AssertPreviewMatches(GameSession session, HeroId from, HeroId to, ArtifactTransfer? kind)
    {
        var preview = kind is { } transfer
            ? ExchangeTransferPreview.Artifacts(session.State, Blue, from, to, transfer)
            : ExchangeTransferPreview.Machines(session.State, Blue, from, to);
        var error = kind is { } sent
            ? session.Execute(new TransferArtifactsCommand(Blue, from, to, sent)).Error
            : session.Execute(new GiveWarMachinesCommand(Blue, from, to)).Error;
        Assert.Equal(error, preview?.Text);
    }

    [Fact]
    public void Preview_GivesTheCommandsRefusal_OrNullWhenItIsTaken()
    {
        var state = Create("AC.B");
        Outfit(state, A, worn: ["scholars-cap"], backpack: ["pilgrims-boots"]);
        Outfit(state, C, backpack: FullBackpack);
        state.GetHero(A).SetWarMachines([WarMachineSlot.Tent]);
        state.GetHero(C).SetWarMachines([]);
        var session = Start(state);

        AssertPreviewMatches(session, A, C, ArtifactTransfer.All); // no exchange yet
        AssertPreviewMatches(session, A, C, null);
        session.Step(A, Direction.East);
        AssertPreviewMatches(session, A, A, ArtifactTransfer.All); // itself
        AssertPreviewMatches(session, A, B, ArtifactTransfer.All); // Red's hero
        AssertPreviewMatches(session, A, B, null);
        AssertPreviewMatches(session, A, C, ArtifactTransfer.All); // the boots find no room
        AssertPreviewMatches(session, A, C, ArtifactTransfer.Backpack);
        AssertPreviewMatches(session, C, A, null); // C has no machine

        Assert.Null(ExchangeTransferPreview.Artifacts(session.State, Blue, C, A, ArtifactTransfer.SwapWorn));
        AssertPreviewMatches(session, C, A, ArtifactTransfer.SwapWorn); // taken: the cap goes to C
        Assert.Null(ExchangeTransferPreview.Machines(session.State, Blue, A, C));
        AssertPreviewMatches(session, A, C, null); // taken: the tent goes to C
        AssertPreviewMatches(session, A, C, null); // now C has it
    }

    [Fact]
    public void Preview_OfSwapWorn_WithNothingWorn_AndOfAnEmptyGiver()
    {
        var (session, _, _) = Meeting(state =>
        {
            Outfit(state, A, backpack: ["iron-band"]);
            Outfit(state, C);
        });

        AssertPreviewMatches(session, A, C, ArtifactTransfer.SwapWorn);
        AssertPreviewMatches(session, C, A, ArtifactTransfer.All);
        AssertPreviewMatches(session, C, A, ArtifactTransfer.Backpack);
        Assert.Null(ExchangeTransferPreview.Artifacts(session.State, Blue, A, C, ArtifactTransfer.All));
    }
}
