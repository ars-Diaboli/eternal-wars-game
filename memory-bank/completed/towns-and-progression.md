# Towns and progression delivery history

## Phase 3: Towns and progression (closed out, ADR-114)

### Towns
- [x] Built: towns, buildings, dwellings, growth, capture and income (ADR-030, ADR-046, ADR-050); building effects (Fort ADR-066,
      marketplace ADR-067, blacksmith ADR-056, mage guild ADR-071 / ADR-110, growth buildings and war lodge ADR-071 / ADR-112, spell
      buildings ADR-072 / ADR-114, Capitol ADR-074, per-town buildings ADR-074 / ADR-112); map dwellings and caravans (ADR-054,
      ADR-073, ADR-075, ADR-079); flaggable providers and resource caravans (ADR-079); kingdom overview (ADR-084); town screen and its
      polish (ADR-050, ADR-114)
- [x] Every town's unique building: the first set (ADR-126, ADR-138)
### Heroes and skills
- [x] Built: hero roster and specialties (ADR-048, ADR-093, ADR-107, ADR-114), skills and level-ups, primary stats (ADR-055),
      Stewardship and governors (ADR-059, ADR-063), Treasury / Prospecting (ADR-062), Primal Fury (ADR-067), complexity levels (ADR-063,
      ADR-083), Ballistics in sieges (ADR-109), skill specialties (ADR-072, ADR-083), deployment and machine footprints (ADR-076);
      skill rework with Scouting, the distance penalty, Marksmanship, Necromancy and the Amplifier (ADR-069, ADR-072, ADR-073, ADR-078);
      hero screen (ADR-085)
### Tavern ✅
Hiring and pools (ADR-060, ADR-070, ADR-081), surrender and AI retreat (ADR-081), hero limit and garrison heroes (ADR-072, ADR-081,
ADR-112), tavern screen (ADR-114), Thieves' Guild (ADR-079).

### Artifacts
Content draft: [artifacts.md](../../docs/content/artifacts.md).
- [x] Built: artifact tables, paper doll and backpack, effects, pickups and loot, AI use (ADR-061, ADR-068); the re-draft (101 artifacts,
      ADR-099, ADR-100, ADR-111); assembled relics (ADR-108, ADR-121); editor rows (ADR-114)
- [x] The Crown of the Waning Eye's +1 to the best magic skill (ADR-147)
- [x] Artifact exchange screen between heroes: both paper dolls and backpacks, click to give, wear or carry (ADR-153)
- [x] Drag and drop on the paper doll and the exchange screen (ADR-162)

### Game flow
- [x] Built: victory and loss conditions (ADR-057, ADR-073, ADR-094, ADR-083), save / load and autosave (ADR-058), score, ranking,
      victory screen and main menu (ADR-101 … ADR-104), week and month events (ADR-084), turn timer (ADR-091), auto combat (ADR-090)
- [x] Replay viewer: Replays and Saves tabs; reveal-all or a player's eyes; play, pause, speeds, next turn / day, back to a day; battles
      with "skip to the result"; "Play from here" in battles (ADR-101, UI-2, ADR-164)
- [x] Replay viewer: "Play from here" on the adventure map, the game played on as the player's own (ADR-185)
- [x] Replay viewer: a battle where only the computer fights taken over by the viewer, from its start (ADR-233)
- [x] Save/load: replay times measured (5 s for eight players to month 5); the viewer's forward jumps play on instead of replaying, no state
      snapshot until loading itself is too slow (ADR-234)
- [x] Load/save/replay selection: compact map, player, day, time and compatibility rows; selected-entry previews; named overwrite/delete confirmations;
      damaged and newer records stay visible, and autosaves are protected (ADR-679)
- [x] Replay playback controls: one day scrub bar with day marks, speeds and previous/next event; takeover is separate and explains its new branch
      (ADR-679)

### Arena mode (ADR-097, ADR-100; before 1.0, after the Phase 3 exit)
- [x] Core: the arena switch in the map (no victory or loss conditions), combat places; day 1 with unlimited movement and building (the
      map's starting resources); the battle at the start of day 2 (HotA's hero choice, heroes moved, no experience, retreat and surrender
      lose), its winner wins the game, a draw is a loss for both; map format bump (ARN-1, ARN-2; ADR-158)
- [x] Game app: arena maps on the new-game screen, hot-seat and against the computer; the battle starts by itself, both armies shown;
  result screen with "Play again" and "Save replay", not ranked (ARN-1; ADR-159)
- [x] AI: prepares on day 1 (visits, hires, builds) for the battle; never leaves the battle (ADR-158, ADR-160)
- [x] Editor: the arena switch on the conditions tab, combat places; validator (no combat place, players that can meet on day 1, map
      events that run only later); Pandora's Boxes, quests, Witch Huts and Shrines show their contents on day 1 (ARN-2; ADR-161)
- [x] Three shipped arena maps, hand-made; no arena template for the generator (ARN-2; ADR-180)
- Arena over the LAN: in [LAN multiplayer](modes.md#lan-multiplayer-adr-088-adr-098-before-10-after-the-phase-3-and-4-exits)

### Adventure AI
- [x] Built: command-only deterministic AI (ADR-036, ADR-059): economy, exploration, fights, captures, town defence, several heroes,
      war machines, `sim game`; generated maps (ADR-119)
- [x] Adventure spells: Town Portal, Dimension Door, Pathfinder's Call, Ashwalk, View Terrain, Grave Whisper, Veil; not the spells that
      only show something (ADR-184)
- [x] Marketplace use: buys what the building it saves for lacks, sells spare stock when only gold is missing; not map marketplaces (ADR-189)
- [x] Balance the AI further over several maps (`sim game --runs`): dear wins over enemy heroes, sorties from a held town, a guard left at
      home, a townless player's last try, hiring when beaten, troops that call a hero home only when the gold buys them (ADR-475)
### Adventure map objects ✅
First catalogue (ADR-068), second catalogue (ADR-069, ADR-082, Shrines ADR-120), third catalogue (ADR-077, ADR-079, ADR-080), Pandora's
Box (MAP-35, ADR-105), hero limit (MAP-14), generator placement (`TreasurePlacer`) and AI use. See the
[catalogue](../../docs/design/adventure-map.md).

### Content for the slice
- [x] Built: Ember March scenario; Haven and Inferno played to the end by the AI on both sides (ADR-114)
