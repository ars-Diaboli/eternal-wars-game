# Modes delivery history

## LAN multiplayer (ADR-088, ADR-098; before 1.0, after the Phase 3 and 4 exits)
- [x] Network layer (ADR-192): host and clients over the LAN (TCP); clients send commands, the host runs them and plays the computer
      players (MP-1)
- [x] Per-player view (ADR-193): a client starts from the map's static content; the host sends each client only the events it may see (fog);
      the client keeps a partial copy of the state for its views; under the fog stays as last seen; both sides see a whole battle, others
      its result (MP-3, ADR-099)
- [x] Lobby (ADR-194): LAN discovery and typing an address, map or random map with its options (ADR-086), colours, computer players;
      text chat (MP-1). The simultaneous first week's switch is shown, off, until that item
- [x] Battles between two remote humans, each side live (ADR-195); a player who drops out (pause, the host lets the computer take over or
      waits for a rejoin) (MP-1)
- [x] Saves (ADR-196): the host's save loads in multiplayer, single player or hot-seat; a client's save (the whole record, sent by the host)
  loads in single player; replays are the host's record (MP-3, ADR-099)
- [x] Start zones in the map (ADR-197): the generator writes them, the editor paints them, validator (touching, overlapping, no start town);
      map format bump (MP-4, ADR-099)
- [x] Simultaneous first week on maps with start zones (ADR-197): conflicts (entering another start zone, touching an object another player touched
      that day, seeing another player's hero) discard the day for everyone, which is played again turn by turn (MP-2, ADR-098)
- [x] The turn timer in multiplayer and in simultaneous days (ADR-198): one timer, the day ends when all have ended their turn (FLOW-3, MP-2)
- [x] Arena maps in the lobby (ADR-199): day 1 hidden by each player's own view, turn by turn or simultaneous with start zones; the shipped
      arenas have start zones; "Play again" for all (ADR-100, ARN-1)
- [x] Joining only with the same protocol, view schema and content tables (ADR-218, ADR-780)

**Exit**: two players on two computers play a random map from the lobby to the end, save it and load it again.

## Tournament mode (ADR-366; [plan](../../docs/papers/tournament-plan.md#plan), TRN-1 … TRN-9 answered)
Two players build up apart, each in a cut-off zone against the neutrals, for a length chosen at the start; then their heroes fight one
battle with no retreat or surrender, and its winner wins. Lengths: 1–14 days, then whole weeks up to 12. It is played against the computer, hot-seat and over the LAN (every day at once).
- [x] Step 0: the owner's answers to TRN-1 … TRN-9 recorded in ADR-366 (2026-11-27)
- [x] Step 1: Core rules:
      - the switch, the length option (1–14 days, 3–12 weeks) and the format bump (v45); the map's checks and the start's refusal (done);
      - the game flow: the battle on day N + 1 before any turn, shared with the arena's as the deciding battle; conditions ignored; never
        ranked (done);
      - the battle's own rules: no retreat or surrender, neutral ground, the coin toss, the hero's army only; the endings (done);
      - isolation: sight and spells clipped to the zone, per-player taverns, the Grail and artifact rolls per zone, no trading (done);
      - `TournamentTests` (done).
- [x] Step 2: Random maps and validation:
      - tournament templates, their validator and the generator's tournament (two players, each part connected inside, none between
        them; the rules, one hero, each part as its player's start zone; template format v10) (done);
      - the mirrored Twin Vales Small, Twin Vales and Twin Vales Large, checked by `sim maps` (done);
      - the map validator's checks for hand-made maps: a start zone each, no way between them, a much richer zone warned of (done).
- [x] Step 3: Simultaneous days:
      - every tournament day before the battle at once on the LAN, always: the lobby has no switch for a tournament (done);
      - per-player battle and question slots on every simultaneous day (any LAN game's first week and an arena's day 1 too, TRN-7);
        a LAN week replayed exactly (done).
- [x] Step 4: The computer:
      - its zone played for the deadline: no enemy looked for, the hero kept within a walk of home and out of costly fights in the last
        days, mines and buildings weighed by the days left, the last days' gold on the army, the last day's army gathered into the hero
        (Town Portal home when out of reach) (done);
      - `sim game --length` and the champions' armies at the battle; the median army at the battle 3–22× the old AI's (done).
- [x] Step 5: The game app:
      - the Tournaments tab with the length stepper and the two players; the calendar's countdown and the last day's notice; "Hero 1/1"
        and the taverns' reason; no Thieves' Guild or sending; smoke `game-tournament-setup` (done);
      - the battle without retreat or surrender, the result screen; smoke `game-tournament` (done);
      - the hot-seat hand-over: each person's turn behind a screen until they take it, the clock still meanwhile (done)
- [x] Step 6: The editor: the Tournament switch, the validator's problems and fix-its, the template inspector's flag
- [x] Step 7: Seen in Godot against the computer (smokes `game-tournament`, `game-tournament-week`), hot-seat
      (`game-tournament-hot-seat`) and on the LAN (two processes on one computer); 120 AI runs, every one to the battle; the rules in
      victory-and-modes.md and the plan turned into the report. Fixed: the computer's battles shown to the person, the final battle not
      opening on a LAN client, the host telling of the other's battles

## Phase 6: Story campaign
- [x] Prologue / tutorial: one small map, Haven against neutrals and a Necropolis vanguard, hints through the map events, a "Hints" setting; playable from the main menu as "Prologue" (ADR-116, ADR-118): Border Watch's first map, its lessons as hint messages (map format v47), "Hints" in the settings (ADR-474)
- [x] Scenario chaining and hero carry-over (ADR-241): campaigns of maps won one after another, carried heroes and campaign variables, campaign
      files, saves that go on with their campaign, the sample campaign Border Watch
- [x] Dialogue and campaign triggers (ADR-242): dialogues, ending the game from an event, captured and battle events (map format v42)
