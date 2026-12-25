using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using static EternalWars.Core.Domain.Commands.CommandGuard;

namespace EternalWars.Core.Domain.Artifacts;

/// <summary>What <see cref="Commands.TransferArtifactsCommand"/> moves between the two heroes of an exchange (ADR-407).</summary>
public enum ArtifactTransfer
{
    /// <summary>Everything: the worn ones worn by the receiver where it has room, the rest carried (HXS-4).</summary>
    All,

    /// <summary>The backpack, into the receiver's backpack.</summary>
    Backpack,

    /// <summary>The two worn sets change places; the backpacks stay.</summary>
    SwapWorn,
}

/// <summary>
/// Artifacts in play (ADR-061): wearing, taking off and giving between heroes (owner's turn, free of movement points),
/// pickups from the map, loot from a defeated hero, and rolling the pickups the map left open. Whatever changes what a hero wears or carries
/// publishes its own events (what happened), then one <see cref="HeroArtifactsChanged"/> for each hero changed: the event every view of a
/// hero's artifacts refreshes on. The hero's <see cref="Heroes.Hero.Bonus"/> follows by itself.
/// </summary>
public sealed class ArtifactService(GameState state, IEventPublisher events)
{
    /// <summary>The artifacts of a tier the rolls may give, by id: without the map's bans, unless they ban the whole tier (ADR-126).</summary>
    private IReadOnlyList<ArtifactDefinition> OfTier(ArtifactTier tier) =>
        MapBans.Allowed(state.Artifacts.OfTier(tier).OrderBy(a => a.Id).ToList(), a => state.Rules.Bans.BansArtifact(a.Id));

    /// <summary>
    /// A blank spell scroll with a spell written on it (ADR-136): a random spell of its level from the game's random source, without the map's
    /// banned spells unless they ban the whole level. Any other artifact, or a written scroll, comes back as it is.
    /// </summary>
    internal Common.ArtifactId Inscribe(Common.ArtifactId artifact)
    {
        if (!IsBlankScroll(artifact) || state.Artifacts.Get(artifact).ScrollLevel is not { } level)
        {
            return artifact;
        }

        var spells = MapBans.Allowed(state.Artifacts.ScrollSpells(level), state.Rules.Bans.BansSpell);
        return spells.Count == 0 ? artifact : ArtifactCatalog.WithSpell(artifact, spells[state.Random.Next(spells.Count)]);
    }

    /// <summary>
    /// Game start: every pickup the map left open gets an artifact of its tier, minus those already placed on the map or carried (relics stay
    /// unique); then every blank scroll on a pickup or a hero gets its spell (<see cref="Inscribe"/>; the generator and the editor's chosen spells
    /// are kept, ADR-136). In a tournament (ADR-366) the artifacts are unique per start zone, so both zones can hold the same one
    /// (<see cref="ZoneOf(MapPosition)"/>).
    /// </summary>
    internal void RollUnsetPickups()
    {
        var taken = new Dictionary<int, HashSet<Common.ArtifactId>>();
        HashSet<Common.ArtifactId> Taken(PlayerId? zone) =>
            taken.TryGetValue(zone?.Value ?? -1, out var set) ? set : taken[zone?.Value ?? -1] = [];
        foreach (var hero in state.Heroes)
        {
            Taken(ZoneOf(hero)).UnionWith(hero.Artifacts.AllWorn.Select(w => w.Id).Concat(hero.Artifacts.Backpack));
        }

        foreach (var placed in state.ObjectsOf<ArtifactPickup>().Where(p => p.Artifact is not null))
        {
            Taken(ZoneOf(placed.VisitPosition)).Add(placed.Artifact!.Value);
        }

        foreach (var pickup in state.ObjectsById<ArtifactPickup>().Where(p => p.Artifact is null).ToList())
        {
            var tier = OfTier(pickup.Tier);
            var zoneTaken = Taken(ZoneOf(pickup.VisitPosition));
            var free = tier.Where(a => !zoneTaken.Contains(a.Id)).ToList();
            var pool = free.Count > 0 ? free : [.. tier];
            if (pool.Count == 0)
            {
                continue;
            }

            var rolled = ArtifactRolls.Pick(pool, state.Random).Id;
            pickup.Artifact = rolled;
            zoneTaken.Add(rolled);
        }

        foreach (var pickup in state.ObjectsById<ArtifactPickup>().Where(p => p.Artifact is not null))
        {
            pickup.Artifact = Inscribe(pickup.Artifact!.Value);
        }

        foreach (var hero in state.Heroes.OrderBy(h => h.Id.Value))
        {
            InscribeCarried(hero);
        }
    }

    /// <summary>
    /// The start zone whose artifacts are kept apart from the others' (ADR-366): in a tournament the zone of <paramref name="position"/>; null (one
    /// pool for the whole map) on other maps.
    /// </summary>
    private PlayerId? ZoneOf(MapPosition position) => TournamentRules.ZoneOf(state, position);

    /// <summary>The zone a hero's artifacts count in: in a tournament its owner's when it has a start zone, null otherwise.</summary>
    private PlayerId? ZoneOf(Hero hero) => TournamentRules.ZoneOf(state, hero.Owner);

    private bool IsBlankScroll(Common.ArtifactId artifact) => state.Artifacts.TryGet(artifact, out var definition) && definition is { IsScroll: true, Spell: null };

    /// <summary>Writes the spells of the blank scrolls the hero wears and carries.</summary>
    private void InscribeCarried(Hero hero)
    {
        foreach (var blank in hero.Artifacts.AllWorn.Select(w => w.Id).Where(IsBlankScroll).ToList())
        {
            hero.Artifacts.RemoveWorn(blank);
            hero.Artifacts.Wear(state.Artifacts.Get(Inscribe(blank)));
        }

        foreach (var blank in hero.Artifacts.Backpack.Where(IsBlankScroll).ToList())
        {
            hero.Artifacts.RemoveFromBackpack(blank);
            hero.Artifacts.AddToBackpack(Inscribe(blank));
        }
    }

    /// <summary>
    /// Draws an artifact of a tier for a map reward (ADR-068): the tier's scroll in <see cref="ArtifactRolls.ScrollPercent"/> of the draws, with its
    /// spell written (ADR-136). Treasure, Minor and Major artifacts may repeat. Relics come from a pool: neither one drawn
    /// before nor one lying on the map or carried by a hero; when none is left, the pool is refilled and the draw starts anew, so a hero may end
    /// up with two of one relic. Null only when the catalog has no artifact of the tier. In a tournament (ADR-366) each player draws relics from a pool of
    /// its own (<paramref name="finder"/>'s): only what lies in its zone or its heroes carry is left out.
    /// </summary>
    internal Common.ArtifactId? Draw(ArtifactTier tier, PlayerId? finder = null)
    {
        var all = OfTier(tier);
        if (all.Count == 0)
        {
            return null;
        }

        if (tier != ArtifactTier.Relic)
        {
            return Inscribe(ArtifactRolls.Pick(all, state.Random).Id);
        }

        var zone = finder is { } who ? TournamentRules.ZoneOf(state, who) : null;
        var drawnRelics = state.DrawnRelicsOf(zone);
        var present = state.Heroes.Where(h => ZoneOf(h) == zone).SelectMany(h => h.Artifacts.AllWorn.Select(w => w.Id).Concat(h.Artifacts.Backpack))
            .Concat(state.ObjectsOf<ArtifactPickup>().Where(p => ZoneOf(p.VisitPosition) == zone).Select(p => p.Artifact).OfType<Common.ArtifactId>())
            .ToHashSet();
        var pool = all.Where(a => !drawnRelics.Contains(a.Id) && !present.Contains(a.Id)).ToList();
        if (pool.Count == 0)
        {
            drawnRelics.Clear();
            pool = all.Where(a => !present.Contains(a.Id)).ToList();
            pool = pool.Count > 0 ? pool : [.. all];
        }

        var drawn = ArtifactRolls.Pick(pool, state.Random).Id;
        drawnRelics.Add(drawn);
        return Inscribe(drawn);
    }

    /// <summary>
    /// Puts a found artifact in the hero's backpack, a blank scroll (a map event's, a Pandora's Box's) with its spell written (ADR-136), and
    /// publishes <see cref="ArtifactGained"/> and <see cref="HeroArtifactsChanged"/>; false when the backpack is full (nothing happens but an
    /// <see cref="ArtifactBackpackFull"/>). A caller granting several at once passes <paramref name="announce"/> false and calls
    /// <see cref="Announce"/> once after them.
    /// </summary>
    internal bool Grant(Hero hero, Common.ArtifactId artifact, ArtifactSource source, bool announce = true)
    {
        artifact = Inscribe(artifact);
        if (!hero.Artifacts.AddToBackpack(artifact))
        {
            events.Publish(new ArtifactBackpackFull(hero.Id, artifact));
            return false;
        }

        events.Publish(new ArtifactGained(hero.Id, artifact, source));
        if (announce)
        {
            Announce(hero);
        }

        return true;
    }

    /// <summary>Publishes <see cref="HeroArtifactsChanged"/>: what the hero wears or carries changed (after the events that say how).</summary>
    internal void Announce(Hero hero) => events.Publish(new HeroArtifactsChanged(hero.Id));

    /// <summary>
    /// Takes an artifact away from the hero (given up or taken by the map): from the backpack, else off the body, or the other way round with
    /// <paramref name="wornFirst"/>. False when the hero has none. Publishes <see cref="ArtifactLost"/> and <see cref="HeroArtifactsChanged"/>, what every
    /// view of the hero refreshes on, whoever takes it (an altar, the map, the Grail building); the caller publishes what the loss means.
    /// </summary>
    internal bool Remove(Hero hero, Common.ArtifactId artifact, bool wornFirst = false)
    {
        var removed = wornFirst
            ? hero.Artifacts.RemoveWorn(artifact) || hero.Artifacts.RemoveFromBackpack(artifact)
            : hero.Artifacts.RemoveFromBackpack(artifact) || hero.Artifacts.RemoveWorn(artifact);
        if (removed)
        {
            events.Publish(new ArtifactLost(hero.Id, artifact));
            Announce(hero);
        }

        return removed;
    }

    /// <summary>
    /// A defeated hero's artifacts, worn and carried, all go into the winner's backpack. When they do not all fit, the most
    /// valuable ones come first (<see cref="ArtifactValue.BestFirst"/>) and the rest are lost. An assembled relic (ADR-121) goes over whole when
    /// the winner can wear it (its slot and the slots it blocks are free), otherwise as its pieces into the backpack. One
    /// <see cref="HeroArtifactsChanged"/> for the winner at the end when it took anything.
    /// </summary>
    internal void Loot(Hero from, Hero to)
    {
        var all = ArtifactValue.BestFirst(state.Artifacts, from.Artifacts.AllWorn.Select(w => w.Id).Concat(from.Artifacts.Backpack)).ToList();
        var took = false;
        foreach (var artifact in all)
        {
            var definition = state.Artifacts.TryGet(artifact, out var known) ? known : null;
            if (definition is { IsAssembled: true })
            {
                if (to.Artifacts.Wear(definition, state.Artifacts.BlockedSlots(definition)))
                {
                    took = true;
                    events.Publish(new ArtifactGained(to.Id, artifact, ArtifactSource.Loot));
                    events.Publish(new ArtifactEquipped(to.Id, artifact, definition.Slot));
                    continue;
                }

                foreach (var piece in definition.Pieces)
                {
                    Take(piece);
                }

                continue;
            }

            Take(artifact);
        }

        if (took)
        {
            Announce(to);
        }

        void Take(Common.ArtifactId artifact)
        {
            if (to.Artifacts.AddToBackpack(artifact))
            {
                took = true;
                events.Publish(new ArtifactGained(to.Id, artifact, ArtifactSource.Loot));
            }
            else
            {
                events.Publish(new ArtifactLost(to.Id, artifact));
            }
        }
    }

    /// <summary>The assembled relics whose every piece the hero wears (ADR-121), in id order.</summary>
    public static IEnumerable<ArtifactDefinition> Assemblable(ArtifactCatalog catalog, Hero hero) =>
        catalog.Relics.Where(r => r.Pieces.All(hero.Artifacts.IsWorn));

    /// <summary>Joins the worn pieces into the relic (ADR-121): the pieces go, the relic sits in the first piece's slot and blocks the others'.</summary>
    internal void Assemble(PlayerId player, HeroId heroId, Common.ArtifactId relic)
    {
        var hero = Own(player, heroId, exchangeAllowed: true);
        var definition = RequireArtifact(relic);
        if (!definition.IsAssembled)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.not-assembled", ("artifact", definition.Name)));
        }

        if (definition.Pieces.Where(p => !hero.Artifacts.IsWorn(p)).Select(p => (Common.ArtifactId?)p).FirstOrDefault() is { } missing)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.wear-first", ("hero", hero.Name),
                ("piece", state.Artifacts.Get(missing).Name), ("artifact", definition.Name)));
        }

        foreach (var piece in definition.Pieces)
        {
            hero.Artifacts.RemoveWorn(piece);
        }

        hero.Artifacts.Wear(definition, state.Artifacts.BlockedSlots(definition));
        events.Publish(new RelicAssembled(hero.Id, relic, definition.Pieces));
        Announce(hero);
    }

    /// <summary>
    /// Takes the relic apart (ADR-121): a worn one into its pieces, worn in their slots again; a carried one into pieces in the backpack, which needs
    /// the room.
    /// </summary>
    internal void TakeApart(PlayerId player, HeroId heroId, Common.ArtifactId relic)
    {
        var hero = Own(player, heroId, exchangeAllowed: true);
        var definition = RequireArtifact(relic);
        if (!definition.IsAssembled)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.not-assembled", ("artifact", definition.Name)));
        }

        if (hero.Artifacts.IsWorn(relic))
        {
            hero.Artifacts.RemoveWorn(relic);
            foreach (var piece in definition.Pieces)
            {
                hero.Artifacts.Wear(state.Artifacts.Get(piece));
            }

            events.Publish(new RelicTakenApart(hero.Id, relic, definition.Pieces, Worn: true));
            Announce(hero);
            return;
        }

        if (!hero.Artifacts.Backpack.Contains(relic))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.missing", ("hero", hero.Name), ("artifact", definition.Name)));
        }

        if (hero.Artifacts.Backpack.Count - 1 + definition.Pieces.Count > ArtifactSlots.BackpackSize)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.no-room-for-pieces", ("hero", hero.Name), ("artifact", definition.Name)));
        }

        hero.Artifacts.RemoveFromBackpack(relic);
        foreach (var piece in definition.Pieces)
        {
            hero.Artifacts.AddToBackpack(piece);
        }

        events.Publish(new RelicTakenApart(hero.Id, relic, definition.Pieces, Worn: false));
        Announce(hero);
    }

    internal void Equip(PlayerId player, HeroId heroId, Common.ArtifactId artifact)
    {
        var hero = Own(player, heroId, exchangeAllowed: true);
        var definition = RequireArtifact(artifact);
        if (!hero.Artifacts.Backpack.Contains(artifact))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.not-carried", ("hero", hero.Name), ("artifact", definition.Name)));
        }

        var (blocks, swap) = Fit(hero, definition);
        if (swap && hero.Artifacts.Worn(definition.Slot)[0] == artifact)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.worn-there", ("hero", hero.Name),
                ("artifact", definition.Name))); // a swap with itself (ADR-525)
        }

        hero.Artifacts.RemoveFromBackpack(artifact);
        PutOn(hero, definition, blocks, swap);
        Announce(hero);
    }

    /// <summary>
    /// Where the artifact would go on the hero: the slots an assembled relic blocks (they must be free already), and whether the one worn in its
    /// full slot goes to the backpack to make room. Throws when it cannot be worn.
    /// </summary>
    private (IReadOnlyList<ArtifactSlot> Blocks, bool Swap) Fit(Hero hero, ArtifactDefinition definition)
    {
        var blocks = state.Artifacts.BlockedSlots(definition);
        var swap = !hero.Artifacts.HasRoomToWear(definition.Slot) && hero.Artifacts.Worn(definition.Slot).Count > 0;
        if (blocks.Append(definition.Slot).GroupBy(s => s)
                .FirstOrDefault(g => hero.Artifacts.Free(g.Key) + (swap && g.Key == definition.Slot ? 1 : 0) < g.Count()) is { } full)
        {
            throw new CommandRefusedException(full.Key == definition.Slot && !swap
                ? KeyedLine.Of("refusal.artifact.slot-blocked", ("slot", definition.Slot))
                : KeyedLine.Of("refusal.artifact.needs-slot", ("artifact", definition.Name), ("slot", full.Key)));
        }

        return (blocks, swap);
    }

    /// <summary>
    /// Wears an artifact that is in neither the backpack nor a slot (checked by <see cref="Fit"/>); a swapped one goes to the backpack. The caller
    /// announces the change (<see cref="Announce"/>).
    /// </summary>
    private void PutOn(Hero hero, ArtifactDefinition definition, IReadOnlyList<ArtifactSlot> blocks, bool swap)
    {
        if (swap)
        {
            var replaced = hero.Artifacts.Worn(definition.Slot)[0];
            hero.Artifacts.RemoveWorn(replaced);
            hero.Artifacts.AddToBackpack(replaced);
            events.Publish(new ArtifactUnequipped(hero.Id, replaced));
        }

        if (!hero.Artifacts.Wear(definition, blocks))
        {
            throw new InvalidOperationException($"{definition.Name} does not fit.");
        }

        events.Publish(new ArtifactEquipped(hero.Id, definition.Id, definition.Slot));
        if (state.Artifacts.RelicOf(definition.Id) is { } relic && Assemblable(state.Artifacts, hero).Any(r => r.Id == relic))
        {
            events.Publish(new RelicReady(hero.Id, relic));
        }
    }

    internal void Unequip(PlayerId player, HeroId heroId, Common.ArtifactId artifact)
    {
        var hero = Own(player, heroId, exchangeAllowed: true);
        if (!hero.Artifacts.IsWorn(artifact))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.not-worn", ("hero", hero.Name), ("artifact", artifact)));
        }

        if (hero.Artifacts.BackpackFull)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.backpack-full", ("hero", hero.Name)));
        }

        hero.Artifacts.RemoveWorn(artifact);
        hero.Artifacts.AddToBackpack(artifact);
        events.Publish(new ArtifactUnequipped(hero.Id, artifact));
        Announce(hero);
    }

    /// <summary>
    /// Hands an artifact to another own hero whose exchange is open: the worn one when <paramref name="worn"/>, else from the backpack first, else
    /// off the body. It goes into the receiver's backpack, or with <paramref name="wear"/> onto its body (the one worn in a full slot goes to its
    /// backpack); nothing changes when it cannot.
    /// </summary>
    internal void Give(PlayerId player, HeroId fromId, Common.ArtifactId artifact, HeroId toId, bool worn = false, bool wear = false)
    {
        var (from, to) = ExchangePair(player, fromId, toId);
        var carried = !worn && from.Artifacts.Backpack.Contains(artifact);
        if (!carried && !from.Artifacts.IsWorn(artifact))
        {
            throw new CommandRefusedException(worn ? KeyedLine.Of("refusal.artifact.not-worn", ("hero", from.Name), ("artifact", artifact))
                : KeyedLine.Of("refusal.artifact.not-had", ("hero", from.Name), ("artifact", artifact)));
        }

        var definition = RequireArtifact(artifact);
        var fit = wear ? Fit(to, definition) : default;
        if ((!wear || fit.Swap) && to.Artifacts.BackpackFull)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.backpack-full", ("hero", to.Name)));
        }

        if (carried)
        {
            from.Artifacts.RemoveFromBackpack(artifact);
        }
        else
        {
            from.Artifacts.RemoveWorn(artifact);
        }

        if (wear)
        {
            PutOn(to, definition, fit.Blocks, fit.Swap);
        }
        else
        {
            to.Artifacts.AddToBackpack(artifact);
        }

        events.Publish(new ArtifactGiven(from.Id, to.Id, artifact));
        Announce(from);
        Announce(to);
    }

    /// <summary>
    /// Moves artifacts between the two heroes of an open exchange at once (ADR-407): <see cref="ArtifactTransfer.All"/> gives everything, the worn
    /// ones (most valuable first, an assembled relic whole) worn by the receiver where its slots are free and the rest carried;
    /// <see cref="ArtifactTransfer.Backpack"/> gives the backpack; <see cref="ArtifactTransfer.SwapWorn"/> swaps the worn sets. The receiver's
    /// backpack is checked first, so nothing changes when it cannot take its part. One <see cref="ArtifactGiven"/> per artifact.
    /// </summary>
    internal void Transfer(PlayerId player, HeroId fromId, HeroId toId, ArtifactTransfer kind)
    {
        var (from, to) = ExchangePair(player, fromId, toId);
        Refuse(ExchangeTransferPreview.Refusal(state.Artifacts, from, to, kind));
        var ready = Assemblable(state.Artifacts, to).Select(r => r.Id).ToHashSet();
        var readyFrom = Assemblable(state.Artifacts, from).Select(r => r.Id).ToHashSet();
        switch (kind)
        {
            case ArtifactTransfer.All:
                GiveAll(from, to);
                break;
            case ArtifactTransfer.Backpack:
                GiveBackpack(from, to);
                break;
            default:
                SwapWorn(from, to);
                break;
        }

        PublishReady(to, ready);
        if (kind == ArtifactTransfer.SwapWorn)
        {
            PublishReady(from, readyFrom);
        }

        Announce(from);
        Announce(to);
    }

    /// <summary>Gives everything as <see cref="ExchangeTransferPreview.PlanGiveAll"/> plans it (its refusals checked before).</summary>
    private void GiveAll(Hero from, Hero to)
    {
        var (wear, carry) = ExchangeTransferPreview.PlanGiveAll(state.Artifacts, from, to);
        foreach (var definition in wear)
        {
            from.Artifacts.RemoveWorn(definition.Id);
        }

        foreach (var id in carry)
        {
            if (!from.Artifacts.RemoveFromBackpack(id))
            {
                from.Artifacts.RemoveWorn(id);
            }
        }

        foreach (var definition in wear)
        {
            WearPlanned(to, definition);
        }

        foreach (var id in carry)
        {
            to.Artifacts.AddToBackpack(id);
        }

        wear.ForEach(d => events.Publish(new ArtifactEquipped(to.Id, d.Id, d.Slot)));
        foreach (var id in wear.Select(w => w.Id).Concat(carry))
        {
            events.Publish(new ArtifactGiven(from.Id, to.Id, id));
        }
    }

    private void GiveBackpack(Hero from, Hero to)
    {
        var carry = from.Artifacts.Backpack.ToList();
        foreach (var id in carry)
        {
            from.Artifacts.RemoveFromBackpack(id);
            to.Artifacts.AddToBackpack(id);
        }

        foreach (var id in carry)
        {
            events.Publish(new ArtifactGiven(from.Id, to.Id, id));
        }
    }

    /// <summary>Every hero wears the same paper doll, so a set one hero wears fits the other whole.</summary>
    private void SwapWorn(Hero a, Hero b)
    {
        var wornA = a.Artifacts.AllWorn.Select(w => state.Artifacts.Get(w.Id)).ToList();
        var wornB = b.Artifacts.AllWorn.Select(w => state.Artifacts.Get(w.Id)).ToList();

        wornA.ForEach(d => a.Artifacts.RemoveWorn(d.Id));
        wornB.ForEach(d => b.Artifacts.RemoveWorn(d.Id));
        wornA.ForEach(d => WearPlanned(b, d));
        wornB.ForEach(d => WearPlanned(a, d));
        wornA.ForEach(d => events.Publish(new ArtifactEquipped(b.Id, d.Id, d.Slot)));
        wornB.ForEach(d => events.Publish(new ArtifactEquipped(a.Id, d.Id, d.Slot)));
        wornA.ForEach(d => events.Publish(new ArtifactGiven(a.Id, b.Id, d.Id)));
        wornB.ForEach(d => events.Publish(new ArtifactGiven(b.Id, a.Id, d.Id)));
    }

    private ArtifactDefinition RequireArtifact(Common.ArtifactId id) =>
        state.Artifacts.TryGet(id, out var definition) ? definition : throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.unknown", ("artifact", id)));

    /// <summary>Wears an artifact whose room the plan checked; one that does not fit then is a planning fault, not a refusal.</summary>
    private void WearPlanned(Hero hero, ArtifactDefinition definition)
    {
        if (!hero.Artifacts.Wear(definition, state.Artifacts.BlockedSlots(definition)))
        {
            throw new InvalidOperationException($"{definition.Name} was planned to fit {hero.Name} and does not.");
        }
    }

    /// <summary>Takes off everything the hero wears into its backpack (ADR-407), an assembled relic whole, when the backpack has room for all of it.</summary>
    internal void UnequipAll(PlayerId player, HeroId heroId)
    {
        var hero = Own(player, heroId, exchangeAllowed: true);
        var worn = hero.Artifacts.AllWorn.Select(w => w.Id).ToList();
        if (worn.Count == 0)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.artifact.wears-nothing", ("hero", hero.Name)));
        }

        CheckRoom(hero, worn.Count);
        foreach (var id in worn)
        {
            hero.Artifacts.RemoveWorn(id);
            hero.Artifacts.AddToBackpack(id);
        }

        foreach (var id in worn)
        {
            events.Publish(new ArtifactUnequipped(hero.Id, id));
        }

        Announce(hero);
    }

    private static void CheckRoom(Hero hero, int count) => Refuse(ExchangeTransferPreview.RoomRefusal(hero, count));

    /// <summary>A <see cref="RelicReady"/> for each relic the hero can now assemble that it could not before.</summary>
    private void PublishReady(Hero hero, IReadOnlySet<Common.ArtifactId> before)
    {
        foreach (var relic in Assemblable(state.Artifacts, hero).Where(r => !before.Contains(r.Id)))
        {
            events.Publish(new RelicReady(hero.Id, relic.Id));
        }
    }

    private (Hero From, Hero To) ExchangePair(PlayerId player, HeroId fromId, HeroId toId)
    {
        Refuse(ExchangeTransferPreview.ArtifactPair(state, player, fromId, toId));
        return (state.GetHero(fromId), state.GetHero(toId));
    }

    private Hero Own(PlayerId player, HeroId id, bool exchangeAllowed)
    {
        // A garrison hero too (ADR-112): it trades in its town's exchange (HXS-6) and dresses as any hero.
        var hero = state.GetHero(id);
        if (hero.Owner != player)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.hero-not-owned", ("hero", hero.Name), ("player", player)));
        }

        NothingPending(state, pending => exchangeAllowed && pending is HeroExchangeDecision);

        return hero;
    }
}
