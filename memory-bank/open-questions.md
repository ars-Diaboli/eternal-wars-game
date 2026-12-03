# Open questions

Design questions still to answer. Answers move into the [design docs](../docs/design/overview.md) and
[the decision index](decisions/README.md); the question then leaves this file and gets one line under [Answered](#answered).

Every question has a stable id (`RMG-8`, `TOWN-4`, …) so the roadmap and ADRs can point at it. A question covers **one
design area**; its lettered points (a, b, …) are parts of the same decision. **🚧** marks a question that stops a roadmap
item; the others can wait. Each question ends with a **proposal** the agent will use if the owner agrees.

**Updated 2026-11-29**: RMG-14 to RMG-22 (random map density) answered (ADR-417).

## 🚧 Blocking now

Nothing blocking.

## Heroes

<a id="hero-5"></a>
**HERO-5 Names and drafts.** Hero names, school names and specialties in `heroes.csv`; primary stat odds and starting values (ADR-055).

## Towns

<a id="town-12"></a>
**TOWN-12 More unique buildings** (owner, 2026-11-04: the first set in ADR-126 is "just one set", more come later). Which further
faction-specific buildings does each town get (HoMM3 has 2–4 a town)?

**Proposal**: open; the owner adds them here.

## Game flow and content

<a id="cont-1"></a>
**CONT-1 Lore names.** Working titles (Light, Darkness, Wild, Primordial) or the lore names (Dawn Covenant, Ashen Court, Unbound, Firstborn)?

<a id="cont-2"></a>
**CONT-2 Roster review.** Names, capabilities and numbers in `creatures.csv`. The size pass is done (ADR-074): 9 Large, the seven dragons and
the Behemoth line; whether a non-dragon line stays Large (Behemoths, Hydras or none) is decided once there are visuals.

<a id="cont-4"></a>
**CONT-4 More twists.** Which other systems should depart from HoMM3 ([departures.md](../docs/design/departures.md))?

<a id="cont-5"></a>
**CONT-5 Primal Fury names.** One name for both towns, or a Swamp name? "Warcry" for Stronghold and "Spiritual Totems" for Swamp Bestiary, or one?

<a id="map-38"></a>
**MAP-38 A garrison's flag and sight.** A town, mine, map dwelling or resource provider that changes hands reveals the ground around it to
its new owner; a map garrison does not (it only updates what players remember of it), though it scouts like a mine (ADR-442). Should it?
Proposal: yes, like the others; it changes fog and the AI's games, so it needs the sim A/B.

<a id="ui-4"></a>
**UI-4 The theme's near values** (ADR-459). a) Should the editor's fixed sizes shrink with its 14 px font (the game's is 16)? It is one
number, `UiSizes.CompactScale = 14f / 16`; wrapping texts get narrower. b) Unify the near font sizes (17 / 18 names; 20 / 22 small window
titles; 24 / 26 / 28 screen titles; 11 / 12 / 13 the editor's small print), widths (six wrapping widths 360–560; seed fields 220 / 170;
lobby chats 300×320 / 320×360; table windows 760×420 / 720×360; cards 250 / 240) and dims (0.45 / 0.5; fades 0.35–0.55; 0.85 / 0.9)?
c) Should `EventsPanel`'s error and warning colours follow the high contrast like the problem list's?
**Proposal**: a) no, the editor's sizes stay (its panels were laid out at them, ADR-250); b) two wrapping widths (420, 520), one screen
title size (28), one window dim (0.5); c) yes.
Answer - generally no need to adapt editor for very small screens and/or high magnifications because its a desktop app expected to run on relatively medium to large screens; for the rest - use proposals;

<a id="loc-1"></a>
**LOC-1 How texts are localised** (the code health plan's last Phase 5 item; ADR-239, ADR-467). The information windows (`InfoSheets`, about
160 lines of text) and most of Core's words (refusals, prompts, the validator's issues) are English sentences built in code; the views
show them as they come. Turning `InfoSheets` into structured lines first needs: a) Will the game be translated at all, and when (before
1.0, after, never)? b) Keys and a table (`info.creature.count` → "Count: {0}") in Core, or Godot's own translation (`tr()`, `.po` /
`.csv`) in the views? c) Plurals and numbers: one form with a number ("Count: 12") as now, or plural rules per language? d) Which texts
move first: the information windows only, or every Core sentence?
**Proposal**: a) not before 1.0, but nothing new that blocks it; b) keys and an English table in Core (`TextTable`, embedded like the content
tables, a designer override as for the CSVs), so the sim, the tests and both apps share it and Core stays Godot-free; a line is a key with
typed arguments, written out by the table; c) the CLDR plural forms by key (`one` / `other` in English); d) `InfoSheets` first (its tests
read lines and would read keys), then the refusals and the validator. Until answered, `InfoSheets` keeps its English lines.

Answer - localisation generally not before 1.0; for the rest - use proposals;

## Numbers to tune (not questions)
Placeholders that wait for play-testing (kept as they are, ADR-118): caravan cost (ADR-054); the difficulty's starting resources (ADR-063, ADR-225);
Stewardship and governor percentages (ADR-063); siege Ballistics (ADR-063); zone guard and garrison powers, `GuardPicker` ranges (ADR-064);
building costs; the growth buildings (+5 / +2, ADR-071); war machine stats and prices (CMB-3); morale 2 % and luck 4 % per point (ADR-053);
deposit prices and the map marketplace threshold (ADR-070); the AI's retreat threshold; the fairness tolerances and slacks (ADR-117);
the creatures' Fight Values (ADR-187);
the gate's cap and Defense, Earthquake, summon amounts, a creature caster's Spell Power (count / 2) and the Phoenix's 30 %, shrine values
(ADR-120); the relics' added effects, their slots, the AI's piece bonus and the glaivethrower's 20–26 (ADR-121); the AI's buff values
and the *(proposal)* choices of ADR-123.

## Answered
One line per question; the ADR holds the detail.

- **Scope**: fidelity ADR-008; art [presentation.md](../docs/design/presentation.md); modes, platforms, harness, slice ADR-034; lore drafted by Claude.
- **Adventure map**: scale ADR-020, camera ADR-022, terrain ADR-011/045, native terrain ADR-032, roads ADR-024/032, movement ADR-018/037, fog
  ADR-017/031, gates ADR-026, meeting heroes ADR-027, resources ADR-019, chests ADR-039, mines ADR-034, guards ADR-040/065, no sea ADR-051,
  relief ADR-075/181, MAP-37 ADR-182.
- **Objects**: MAP-1 … MAP-14 ADR-068; MAP-15 … MAP-19, MAP-21 … MAP-24 ADR-070; MAP-20 ADR-071; MAP-23 corrected ADR-072; MAP-35 (Pandora's Box) ADR-100;
  MAP-36 (the Grail's puzzle map) ADR-140.
- **Towns**: groups ADR-010/028/029, tech tree ADR-030/046, income ADR-025, caravans ADR-054, tavern ADR-060/070, governors ADR-063, TOWN-1 fort
  ADR-066, TOWN-2 ADR-067/068/070, TOWN-3 ADR-070, TOWN-6 ADR-070, TOWN-1 growth buildings and TOWN-4 ADR-071, TOWN-7 and TOWN-8 ADR-072, TOWN-5 and base-creature map dwellings ADR-073, TOWN-5 reach ADR-075, TOWN-12 (b, the Grail buildings) ADR-130, TOWN-13 (the Undead Transformer) ADR-137.
- **Heroes**: roster ADR-048, skills ADR-048/069, stats ADR-055, schools ADR-063/069, artifacts ADR-061, HERO-2 ADR-069 (rest in HERO-7, MAG-9, MAG-10,
  CONT-5); HERO-1, HERO-3, HERO-6, HERO-7 and HERO-4 ADR-072, HERO-4's war machines ADR-073; HERO-8 (rarer specialties, the proposals for now) ADR-107; HERO-9 (Scouting reveals information) ADR-125.
- **Combat**: CMB-5 (sieges before 1.0) ADR-099; CMB-11 (siege rules) ADR-106; grid and sizes ADR-005/021/070, battlefield ADR-033, turn order ADR-009, damage ADR-033, cover ADR-035, tuning ADR-038, speeds ADR-037,
  morale and luck ADR-053, machines ADR-056/063, victory ADR-057, CMB-1/3/4/6 ADR-070, CMB-7/8 ADR-071, CMB-6 check order ADR-072, CMB-2 ADR-075, CMB-9 (movement as a circle) ADR-089, CMB-10 (auto combat) ADR-090, CMB-12 (health bars, dividing obstacles) ADR-118; CMB-13 (a cleverer battle AI) ADR-188.
- **Magic**: MAG-13 (guild spell draw, spell elements, summons) ADR-106; MAG-1 (the spell list re-drafted) ADR-099; MAG-4 ADR-070/071; MAG-2, MAG-3 (mana refill, Spell Power role, potency), MAG-5 (levels), MAG-6 (resistance) ADR-071; MAG-1 (Spell Power formula), MAG-3, MAG-5, MAG-6 … MAG-12 ADR-072; MAG-5 (fixed 500 points) and MAG-10 (even stat odds) ADR-073.
- **Random maps**: ADR-023, ADR-034, ADR-064; RMG-1 … RMG-7 ADR-064/065; RMG-9, RMG-10, teams ADR-070; RMG-8, RMG-12, RMG-13 ADR-071; RMG-11 ADR-070/072; RMG-14 … RMG-22 (map density) ADR-417.
- **Data**: DATA-1 ADR-071.
- **Presentation**: UI-1 (speed settings) ADR-090, built ADR-095; UI-2 (replays, main menu) ADR-101; UI-3 (layout, information windows) ADR-118; HUD-1 (notice cards) and HUD-2 (long answer lists) ADR-317.
- **LAN multiplayer**: MP-1 (before 1.0, host, clients that see only their view, lobby, saves) and MP-2 (simultaneous first week) ADR-098;
  MP-3 (clients' view, saves, smooth fog) and MP-4 (start zones) ADR-099.
- **Content**: CONT-3 (artifacts re-drafted) ADR-099; CONT-6 (HoMM names, assembled relics) ADR-100; CONT-7 (assembled relic rules, six more relics) ADR-108.
- **New ideas** (ADR-077): TOWN-9 … TOWN-11, MAP-25, MAP-26, MAP-28 ADR-079; MAP-27, MAP-29 … MAP-34 ADR-080 (MAP-32 built after the week
  events).
- **Game flow**: victory ADR-057; FLOW-1 (conditions, deadlines, teams) and FLOW-2 (week and month events) ADR-073, the conditions built ADR-094, FLOW-1's campaign hooks ADR-241; FLOW-2 event start and town-less players ADR-075; FLOW-3 (turn timer) ADR-091; FLOW-4 (victory screen, ranking) ADR-101.
- **Map events**: EVT-1 … EVT-6 (scope and plan, triggers, conditions, actions, quests, AI and editor: the proposals) ADR-115.
- **Campaign**: CAMP-1 (the prologue) ADR-118.
- **Editor overhaul**: EDIT-1 … EDIT-12 (the plan's proposals) ADR-250.
- **Town screen overhaul**: TOWN-15 (plots, the Capitol's dwellings) ADR-291; TOWN-14, TOWN-16 … TOWN-23 ADR-292.
- **Arena**: ARN-1 and ARN-2 (before 1.0, with LAN, three shipped maps) ADR-100.
- **Tournament**: TRN-1 … TRN-9 (maps, lengths, the battle, draws, a lost hero, what players know, battles at the same time on every
  simultaneous day, shared content, score) ADR-366.
- **Assumptions** of ADR-070 … ADR-072: confirmed in ADR-073; of ADR-073: confirmed in ADR-075.
~~~~