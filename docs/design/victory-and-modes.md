# Victory, defeat and game modes

> Part of the [game design](overview.md). Everything here is built unless tagged *(planned)*. Open items ❓:
> [open-questions.md](../../memory-bank/open-questions.md).

## Victory and defeat
ADR-057, ADR-073, ADR-075, ADR-094.
- **Default**: a player with no towns and no heroes is out at once; one that lost its last town has 7 days (configurable grace period) to own
  one again; the last team standing wins.
- A map can switch these off and add conditions; any one of them decides (map format v25):
  - **Victory**: capture a town, defeat a hero, gather resources, survive until a day, capture a given map object (any flaggable one owned by
    the team: mine, dwelling, provider, garrison, town), obtain a given artifact (a hero of the team carries it, worn or in the backpack),
    release a given hero from its prison.
  - **Defeat**: lose a town, lose a hero, a time limit, lose a given artifact (no hero of the player carries it).
  - A hero in a town's garrison counts as in the game for all of these: it is not lost or defeated, it carries its artifacts, a freed
    prisoner counts there too.
  - **Deadlines**: a victory condition may carry an absolute day; the day after it, the players it applies to are defeated.
- **Teams**: a team wins while at least one of its **human** players survives; eliminated human teammates share the win; a surviving computer
  ally does not win for them (ADR-083).
- **Players without a town**: a campaign-like map may start a player with heroes only: set the grace period to 0 and add "lose a hero"; the
  validator warns about a townless start while the grace period is on (not on an arena map, which eliminates nobody).
- A defeated player's heroes leave (those in town garrisons too), its towns, mines, providers and map dwellings turn neutral and its caravans vanish; the game then refuses
  its commands and the app shows the result.
- **Campaign maps** (ADR-241): a campaign map ends by its own conditions or by a map event that ends the game (ADR-242); the person's team
  winning goes on to the next map, any other end offers to try the map again from its start.

## Victory screen, ranking and replays
ADR-092, ADR-101, built ADR-102 … ADR-104, the viewer ADR-164.
- **Results** (ADR-681) lead with victory, defeat or draw from the local players' perspective, their names and the score for a ranked win
  or the day the game ended. The map and deciding objective follow. A standalone local game offers immediate replay, a look at the map and
  return to the main menu. Campaigns offer the next map, campaign finish or retry as appropriate. Campaign and LAN players can save a replay
  while retaining chapter progress and network seats.
- **Not ranked**: campaign-like maps (a human starts without a town, or map events give something only to humans; the editor's
  validator warns), a campaign's maps and arena maps. No editor switch.
- **Difficulty** (Easy, Normal, Hard, Expert, Master; ADR-225): chosen on the new-game screen, the map's own difficulty (Normal when not
  set) preselected. It never changes the AI.
- **Score** = max(10, 200 − days) × difficulty (Easy 80 %, Normal 100 %, Hard 130 %, Expert 160 %, Master 200 %) × turn timer (off or over
  10 min ×1.0, 6–10 ×1.05, 3–5 ×1.10, 1–2 ×1.20; placeholders). Nothing else counts. **14 rank titles** named after our creatures, weakest to
  a dragon.
- **Ranking table** (top 20, per computer): separate tables for random and shipped maps (editor maps join the shipped one as "custom"). Every
  human winner gets a row (hot-seat too): rank, name (asked on the victory screen), faction, map or template and size, difficulty, days,
  score, title, date. The leaderboard leads with the best victory and offers Watch for each available replay. Entering the ranking on
  the result screen opens a tab with the new placements highlighted.
- **Replays**: each row keeps its game's record; every end screen offers "Save replay" (`user://replays/*.ewreplay.json`); a replay made with
  other content fails like a save. Record format v9 adds an optional replay summary (map, final player and day, recorded time); older records
  still load and use their file and map data for a partial preview.
- **End-of-game summary** (ADR-490): every end screen shows, one tab each, graphs of each player's **army strength** (the fight value of
  all its creatures, with its heroes and in its towns' garrisons), **gold** and **territory** (the towns, mines, dwellings and other
  flagged objects it owns), taken at the start, at the start of each week and at the end, every player's line in its colour with a
  distinct marker beside its name and final value. **Statistics** gives each player's adventure turns started (once per day, including
  the final turn if it began), battles won and lost, creatures killed and fallen, towns taken, places flagged,
  artifacts found, spells cast, buildings built and strongest army. New **achievements** have their own tab. The game keeps this
  chronicle as it goes (no rule reads it), so a loaded save, a LAN client and a replay show the same.
- **Achievements and statistics** (ADR-491): a game finished at this computer counts into the person's **lifetime statistics** (games
  finished, won and lost, the fastest win, days played, battles, creatures, towns, artifacts, spells, buildings, the highest hero level,
  the strongest army, grails) and may earn **achievements**, 20 of them (`AchievementCatalog`): a win; a win on Hard or harder; a win on
  Master; a win within the first month; a battle won without a loss; ten such in one game; in one game five enemy heroes beaten (in battle:
  the heroes that leave with a defeated player are beaten by no one), five
  towns taken, ten artifacts found, fifty spells cast, thirty buildings built; eight towns or thirty flagged places held at once; 100 000
  gold at the start of a week; armies of fight value 500 000 at once; the Grail dug up; a hero at level 20; over all games ten finished,
  ten won and 10 000 creatures slain. Counted for the human playing here who won (else the first one), once per game
  (loading the ended game again counts nothing); replays count nothing. Kept per computer in `user://records.json`, not in saves; a
  play-test or a run with its own saves folder keeps its own. Shown under **Leaderboard**: the ranking tables, then **Achievements** (the
  earned first, with the day each was earned) and **Statistics**. Both personal tabs open with victories, games finished and fastest win.
- **Main menu**: Continue (the newest save that loads, naming any newer one that did not; disabled without a save), New game, Load, Multiplayer (LAN games), Campaign, Watch a replay,
  Leaderboard, Quit (unbuilt ones disabled), on a picture ([presentation.md](presentation.md#camera-and-ui)); reached from the end
  screen and the F10 menu.
- **Replay selection** (ADR-679, ADR-699). "Watch a replay" lists two tabs, **Replays** (`user://replays`) and **Saves** (autosaves too), newest
  first. Compact rows show map, player, day, saved time and header compatibility. The selection preview adds clipped
  values and compatibility warnings on demand. In the save menu use a bin for Delete and a play arrow for Resume.
  Keep Delete named and require confirmation. Header compatibility is only an early
  filter; loading or watching still validates the entire record and digest. Damaged and newer-format entries remain visible with an explanation,
  but cannot be watched; legacy records remain available. Confirmations name the selected save or replay, and show its preview before deletion;
  overwrite confirmation names the existing save or replay and shows its current preview. The two autosave slots cannot be deleted or overwritten by name.
- **Replay viewer** (ADR-164, ADR-679): a record that does not replay to its digest is refused with the reason (other content). The viewer plays the record command by
  command on the map and in battles, computer turns and battles in full; it issues no command of its own. A bar along the bottom:
  one day scrub bar with calendar markers, play / pause (Space), four speeds (heroes and battles alike), previous and next event, next turn and
  next day ("Day 5 / 34"; a click or a let-go drag goes to that day: forward, the game plays on to it at once; back, it is replayed from the
  start to that day's first turn), the whole map or a player's eyes, and the main menu. Takeover and playback are separate: **"Play from here"**
  starts a distinct game branch and never changes the saved replay. In a battle, **"Skip to the result"** plays its moves at
  once and shows the result, which closes by itself after a moment (Enter at once). On a simultaneous day (ADR-366) it shows one battle at a
  time, to its end; another person's battle fought meanwhile is shown from where it is once that one closes. A save plays to its last
  command and stops. Nothing is ranked, saved or autosaved unless the player takes over on the map; that branch continues under normal game rules.
- **"Play from here"**, in a battle: the battle goes on by hand as a separate game, not ranked, the computer's side played as usual; when
  its result screen is left, the viewer comes back paused where it was, the replay unchanged. A battle a person commands goes on from the
  move shown, one ended by quick combat from just before it. A battle only the computer fights starts again from its start, the viewer
  commanding the attacker (the defender stays the computer's; the battlefield width is the one the computer fought on).
- **"Play from here"**, on the adventure map (ADR-185): while the game is not over and a person is still in it. The viewer closes and the
  game goes on from that command as the player's own, as if a save made there were loaded: saving, autosave, the end screen and the ranking
  as usual; the players stay as recorded, and on a computer's turn the computer plays on first. The replay file does not change.

## Game modes
In priority order:
1. **Single scenario vs. AI**.
2. **Hot-seat**: several humans share the machine; battles between humans on the same screen.
3. **Story campaign** (ADR-241): maps played one after another by one person at one difficulty, each won before the next, with an intro
   before and an outro after each. The next map takes in the heroes it names and its strongest others (level, experience, stats, skills,
   spells, war machines; armies and artifacts as the map chooses): each becomes the person's hero of the same roster hero, else a hero
   placeholder; one without a place waits for a later map. The [map events](adventure-map.md#pandoras-box-and-map-events)' kept variables
   carry on, dialogues tell the story and an event can end the map (ADR-242). Campaign files (`*.ewcampaign.json`) name map files beside
   them; the game ships the sample campaign Border Watch. A save of a campaign map goes on with its campaign, at the map it is of even when the
   campaign's maps moved.
4. **Prologue** (CAMP-1, ADR-118, ADR-474), the tutorial: Border Watch's first map, also started from the main menu's "Prologue" (at Easy).
   One small map of about two weeks, Haven (Maren Holt) against neutral monsters on the border road, then a computer-held Necropolis town
   with a small hero; taking it wins, and Maren rides on into the Grey Ford. Its lessons are map event hints (moving and ending the day, the
   town, piles and mines, monsters and battle, experience, the new week, taking a town), which the "Hints" setting turns off.
- **Arena** (ADR-097, ADR-100, ADR-158), as in HotA; the map's "Arena" switch (map format v38) turns it on:
  - **Day 1 is preparation**: heroes have nearly unlimited movement (1 000 000 points) and towns build any number of buildings, with the
    usual starting resources (the difficulty's, or the map's own). The map's victory and defeat conditions, the last team standing and the
    elimination do not count: nobody is out before the battle.
  - **Day 2 is the battle**, before anyone's turn. The **defender** is the first player in turn order with a hero beside a
    [combat place](adventure-map.md#special-sites), including diagonally. The first such marker by object ID sets the battlefield.
    The **attacker** is the first enemy in turn order. With no hero beside a marker, the first player attacks and the next enemy defends
    at the first marker. Each team sends its **strongest hero** by army value (count × Fight Value, lower hero ID on a tie).
    If nobody is on the map, a garrison hero comes out with the garrison.
  - **Starting cells**. The combat place occupies one blocked cell. Champions take open cells beside it, preferring west and east, then
    north and south, then opposite diagonals. Any other available pair works. If there is no safe pair, both champions fight from their
    existing positions. The marker supplies the terrain in every case. Older two-cell places retain their fixed starts and the hero on
    the entrance claims the defence. The battle gives **no experience** and never becomes a siege. The computer never retreats or surrenders.
  - **The end**: the battle's winner's team wins the game; retreat or surrender loses; both armies fallen is a **draw**, a loss for
    everyone, and so is a side without a hero (or no enemy to fight). A side without an army loses without a battle. Never ranked.
  - **In the game** (ADR-159): an arena map on the new-game screen says what the mode is, and each player is set to Human or Computer
    (hot-seat, or against the computer; at least one human). Day 2's battle opens by itself, both armies shown in full, and the status line
    names the two champions. The result screen tells who attacked whom, that arena maps are not ranked, and offers **"Play again"** (the
    same map, players, teams, factions and options, a new seed) and "Save replay".
  - **The computer on day 1** (ADR-160) spends everything on the battle's army: its towns buy what waits, then build the dwellings (with
    the buildings they need) whose first creatures they can still buy, and the dwelling upgrades worth it, best army per gold first, then
    hire with what is left. Its heroes take what helps today (piles, chests, artifacts, buffs, training, map dwellings, joining monsters) and
    skip what pays later (mines, providers, flags, obelisks); they fight only for small losses and never go for enemy heroes or towns
    (beating the enemy's heroes would leave nobody for the battle). At the end of the day its strongest hero visits every own town and every
    other hero brings it its army and war machines.
  - **What day 1 shows** (ADR-161): on the preparation day a right click on a Pandora's Box shows its contents and guard (its "Open it?"
    prompt too), on a Shrine its spell, on a Witch Hut its skills, on a quest object its current stage (what it asks, wants, takes and gives).
  - **In the editor** (ADR-161): the "Arena" switch is on the map settings window's General tab; while it is on, the Victory and loss tab's rows are greyed out
    (kept, not counted). Combat places are ordinary objects of the Object tool. The validator reports an error without a combat place,
    when a marker lacks two passable neighboring cells free of objects, or when a legacy attack cell is impassable. It warns when two
    enemies' heroes can reach the same ground on day 1 (from their heroes and town
    entrances, through gates; monsters, garrisons and barriers count as passable), for map events that do something only after day 1 (by
    the date in their conditions) and for conditions (ignored). Outside an arena it warns about a combat place
    unless the marker indicates an [optional challenge](../technical/map-composing.md#optional-routes-and-challenges).
  - **Shipped maps** (ADR-180), hand-made (no generator template), on the new-game screen's Arenas tab: **Proving Grounds**
    (two players, each picking its faction for a random town and hero, mirrored halves, a sealed combat place); **Frostfang Pass** (two
    players and no towns: a Haven and a Necropolis mage buy their armies at map dwellings); **Four Banners** (two against two, allies sharing
    a half, each half with its own combat place). Random heroes there start with the same neutral army. Their halves are kept apart by
    rock five tiles wide, with closed hollows, which a hero's sight does not cross, and each player has a start zone (its half, or its quarter
    on Four Banners). Scenery there makes no way from a hero's
    start to a site longer (ADR-758).
  - **Over the LAN** (ADR-199): an arena map in the host's lobby offers each colour as Here, LAN player (the default after the first) or
    Computer. Each player prepares in its own view; day 1 is played turn by turn, or at once with the simultaneous switch on a map with a
    start zone for every person. Day 2's battle opens by itself on both sides' computers and is fought live. The result screen tells each
    computer its own victory or defeat; the host's "Play again" starts the rematch for everyone, with the same colours.
- **Tournament** (ADR-366): two players build up apart, each in a zone of their own against the map's neutrals, then their heroes fight one
  battle that decides the game. The map's "Tournament" switch (map format v45) turns it on; random maps get it from a tournament template (the
  shipped Twin Vales Small, Twin Vales and Twin Vales Large, mirrored, see [random-maps.md](random-maps.md)).
  - **The map**: exactly two players who are not allies, at most one hero each (a hero in a town's garrison counts), never an arena too.
    Each player has a start zone, and no passage, gate, portal or teleporter joins the two. The map's victory and defeat conditions, the
    last team standing and the elimination do not count: nobody is out before the battle.
  - **The length** is chosen when the game is created: 1 to 14 days, then whole weeks up to 12 (14 days by default).
  - **The building days** are ordinary days. The calendar counts down ("Battle in 5 days", then "Last day before the battle"), and each
    person's last day opens with a notice to gather the troops into the hero. A fallen hero may be replaced from the player's own tavern
    pool, still one at a time.
  - **Isolation**: a player never sees, reveals or reaches the other's zone (tiles in no zone stay in reach). Sight, scouting, revealing
    objects and the adventure spells stop at the zone's edge: none is aimed outside it, Town Portal goes only to towns inside it, and
    Distant Vision, Detect Magic and Grave Whisper show only it. Each player has its own tavern pools, a Grail of its own when its zone has
    an obelisk, and its own artifact rolls. There is no trading; the Thieves' Guild and the Den of Thieves tell nothing, and rumours name
    only treasures in the player's own reach. The week's events stay shared. The players know each other's name, colour and town and
    nothing more: while the game is played the computer's battles are shown on no screen, and over the LAN only the chat's line says when
    the other has ended the day.
  - **The battle**, at the start of the day after the last, before anyone's turn: each player's champion is its one hero, on the map or
    else in a town's garrison, with its own army only. It is fought on neutral ground (sand, beach or dirt, from the game's random numbers),
    never as a siege, and a coin toss from the game's random numbers makes one player the attacker. Neither side may retreat or surrender
    (the buttons greyed out, the first prompt saying why), and it gives no experience.
  - **The end**: the battle's winner wins. A side without a hero, or whose champion has no army, loses without a battle; when both sides
    are so, or both armies fall, it is a draw. Never ranked. The result screen is the arena's: who won the coin toss and attacked whom, how
    long the building up lasted, "Tournaments are not ranked", "Play again" and "Save replay".
  - **Where it is played**: against the computer, which plays its zone for the deadline; hot-seat, each turn showing its player's zone and
    the battle fought on the shared screen. In hot-seat each person's turn opens behind the **hand-over screen**, which covers the map and
    the HUD with "Blue's turn", the day and the countdown, and "Hand the screen to Blue. Everyone else looks away". "Start Blue's turn"
    (or Enter or Space) shows that person's zone, and the turn timer stands still until then; and over the LAN, where every day before the battle is played at once (below) and the battle is
    fought live on both computers.
  - **In the editor**: the map settings' Tournament switch and Problems' fix for a missing start zone ([tools.md](tools.md)); the
    template inspector's Tournament row ([random-maps.md](random-maps.md)).
- **LAN multiplayer** *(before 1.0, ADR-088, ADR-098; MP-3, MP-4 ❓; network, view, lobby, live battles, drop-outs, saves, start zones, the simultaneous first week, the turn timer and arena maps built: ADR-192 to ADR-199; lobby readiness and pause detail: ADR-677)*: the **host** runs
  the game and computer players. Clients send commands and get only what they may see. Each player sees their own site
  visits and whether shared rewards are still available. Only the player facing a sphinx receives the question and
  choices. The host checks the answer (ADR-690). **Lobby**: Multiplayer lists the games found on the
  network (or an address is typed); the host sets the game up on the new-game screen, each colour played here, by a LAN player or by the
  computer; a joined player takes an open colour; a player whose game is another version, or has other prices, creatures or other content than the host's, is turned away and told why (ADR-780); the host's choices, never the seed, are shown to all; a colour nobody has joined at the
  start waits for a player during the game; the chat stays over the map and the battle. The multiplayer browser groups hosting apart from game
  discovery. The lobby shows connection status, host, seats and readiness, marks the local seat and names players waiting because no colour is
  open. **Ready** is a separate, advisory action from **Leave**: it applies only to the lobby setup revision the client saw, and setup or seat
  changes clear it; the host still confirms when starting with unclaimed colours. The joined chat's bounded history and unsent draft carry into the
  game, and chat input stays disabled until the host accepts the connection. **Battles** open only on the computers of their
  sides; between players on two computers each commands its own side live and there is no quick combat. **A player who drops out** pauses
  the game for everyone, and so does a colour nobody has joined when its turn or its battle comes: every command waits until a player joins
  that colour or the host lets the computer play it from then on (mid-battle too). The pause identifies each waiting colour and why it waits;
  joining or a host handover resumes the game automatically. Idle connections send a heartbeat every five seconds.
  Twenty seconds of silence releases the seat. Reconnecting from the same running game client to the same address can replace a stale connection.
  **Saves**. The host can always save. Client saves include the entire map and all commands, so clients can request them only after the game
  ends unless the host enables live client saves on the Multiplayer screen. Any save goes on in a LAN game ("Host a saved game":
  each colour a person plays is played here, by a LAN player or by the computer) or on one computer (a save with several people's colours
  asks which play here, hot-seat, and which the computer plays from then on; F9 keeps them all here and asks before leaving a LAN game. Quick load is unavailable in battle, setup and replay). **Simultaneous first week** (the host's switch in the lobby, always on without one in a tournament; maps with
  a start zone for every person, which random maps have and the editor paints; one colour played on the host; the lobby says when the map
  lacks one): the people play each day of the first week (an arena's preparation day; a tournament's every day before its battle, ADR-366) at once, each on their own computer, and the computer players after them. A line in the chat tells everyone when a person has ended the day. Each person fights their own battles and answers their own
  questions while the others play on: nobody waits for another's battle or question (ADR-366). A hero entering another person's start zone,
  a person seeing another person's hero it did not see when the day began, a hero visiting an object another person's hero visited that day
  (an ally's zone, hero or visit never is), a battle between two people's armies, or a battle against a hero, monster or town another
  person is fighting at that moment (an ally's too) discards the day for all: the host goes back to the day's start, the battles open then going with the day, and it is played again
  turn by turn (no second income), and so is every day after it. A save made during a simultaneous day goes on turn by turn when loaded on
  one computer, each battle or question still open waiting for its person's turn. The turn timer is the host's, one clock for all; when it
  is up, each turn ends but one whose battle or question has no default answer. No internet play.

## Game options
The new-game screen has five tabs (ADR-201): **Scenarios** (hand-made maps played to win: the [shipped ones](../content/shipped-maps.md) and the editor's), **Random
maps** (the templates), **Arenas**, **Tournaments** (the tournament templates and maps, ADR-366: the length as a stepper, a day a step up to
14 days, then a week a step up to 12 weeks, and each player Human or Computer) and **Campaign** (campaign-like maps: a person starts without
a town, a map event favours people, or the map keeps or takes campaign variables; `MapKinds`). Each tab lists its maps on the left and shows the chosen one's size, players,
description and player setup on the right; the options below are shared by every tab. Every list sorts by **Name** (A–Z, the default) or
**Size** (small first), a second press reversing it, and filters by **Size** (All or one preset, 48 … 256; a map counts as the smallest
preset holding its larger side, a template under every size it supports); the choice is kept in `settings.json` for all tabs (ADR-204).
The options (ADR-225): **Game difficulty**, a row of five square chess-piece buttons (Easy … Master; a map's own difficulty, else Normal,
preselected; the hovered one's name, starting resources and score factor on the status bar); **Fog of war** (Permanent reveal or Refog)
with the **hero limit** beside it; a **turn timer** checkbox with the minutes beside it when ticked; the **seed** only in debug builds. On a
random map "+" under the players adds one and "−" on a player's row removes it, within the template's range. Each player row picks the
player's **colour** (taking another's swaps them), its town from a 2 × 4 panel of crests and, on a random map, its hero from the town's
heroes' portraits, the mages then the warriors, four a row (ADR-433); on a hand-made map it shows the hero the player starts with, its
portrait and name faded and not clickable ("Random" for a hero placeholder, a dash without a hero). The screen closes with an "×" at its top
right (or Esc).

Chosen on the new-game screen and recorded in saves and replays (ADR-058): map or template (with size and players: human or computer, town,
hero, team; ADR-086; a template's monster strength, [random-maps.md](random-maps.md#pipeline), ADR-420), fog mode ([adventure-map.md](adventure-map.md#fog-of-war)), difficulty ([starting resources](towns-and-economy.md#starting-resources)), the players' colours,
seed, turn timer. For a map, a player whose faction the map leaves open (a random town, or a hero placeholder without a town) picks a town
or "Random" ([random placeholders](adventure-map.md#map-bans-and-random-placeholders), ADR-133).
- **Teams** (ADR-070): **2 to 8 teams** (8 = free for all; free for all when nothing is defined). The map or template sets defaults and may
  fix the teams (story maps) or limit the team count; setup may change them unless locked; the map editor may override a template's.
- **Turn timer** (ADR-088, ADR-091): off, or 1–30 minutes a turn for humans; a loaded game restarts the turn at full time. Warnings at 1
  min, 30, 15, 5 s (shown as presentation.md's turn banner and timer say). Runs on the map and in battles against computer or neutrals (finished first); stops in human-vs-human battles. At zero,
  pending choices take their default (chest gold; leave or stay as offered; neutrals' offers taken), a level-up or riddle waits, and the
  turn ends. A LAN game has **one clock, the host's** (ADR-198): every computer shows it, and the host ends a client's turn on it. A
  **simultaneous day** has one clock for the day: it runs while any person's turn is open (one who has ended waits for the others), and at
  zero every open turn ends.
