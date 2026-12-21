# Engineering delivery history

## December code review

- [x] Project skills, decision registry checks and shared invariant review ([ADR-745](../decisions/architecture.md#adr-745-project-skills-and-invariant-review-2026-12-21)).

- [x] Architecture and SOLID A1–A10 ([ADR-640](../decisions/architecture.md#adr-640-review-boundaries-for-rules-and-views-2026-12-18)).
- [x] Code quality and maintainability Q1–Q8 ([ADR-652](../decisions/architecture.md#adr-652-rendered-ci-and-deterministic-checks-2026-12-19)).
- [x] Algorithmic complexity C1–C8 ([ADR-655](../decisions/architecture.md#adr-655-bounded-searches-and-frame-work-2026-12-19)).
- [x] Memory allocations and GC pressure M1–M11 ([ADR-660](../decisions/architecture.md#adr-660-map-resource-lifetime-and-buffer-ownership-2026-12-19)).
- [x] Rendering performance R1–R7 ([ADR-663](../decisions/presentation.md#adr-663-map-rendering-and-editor-refresh-costs-2026-12-19)).
- [x] Generator v40 fixtures, explicit LAN views, LAN and save localisation, hot-seat handovers and sustained probes ([ADR-666](../decisions/architecture.md#adr-666-explicit-lan-views-and-hot-seat-resource-lifetime-2026-12-19)).
- [x] Durable memory handoff for new mechanics, substantial features, direction changes and project-wide changes ([ADR-671](../decisions/architecture.md#adr-671-durable-memory-for-significant-changes-2026-12-20)).
## Interface
- [x] Bound windowed height to 720–2560 pixels and offer 100/150/200 % UI scales at 720p/1080p/1440p ([ADR-672](../decisions/presentation.md#adr-672-resolution-based-ui-scales-and-window-bounds-2026-12-20)).
- [x] Organize game preferences into scrollable categories with aligned rows, pre-game Layout access, live previews and a shared Apply/Reset/Resume footer ([ADR-680](../decisions/presentation.md#adr-680-game-menu-preferences-live-previews-and-stable-category-actions-2026-12-20)).
- [x] Add a saved [FPS limit](../../docs/design/presentation.md#camera-and-ui) to Graphics with a 120 FPS release default (ADR-680).

## Checks in Godot
- [x] Inspect settings previews and the shared category footer at 720p and 1080p (ADR-680).
- [x] Inspect save/replay previews and the two-row replay controls at 720p and 1080p (ADR-679).
- [x] Godot run of (built and tested in core, the Godot part not run yet), seen with 13 new smoke scenarios (ADR-148):
      - Spells and magic: rank display in the HUD and hero screen (ADR-122); ADR-123 control / resurrection spells and the AI's buffs,
        curses, dispels and revives; the info adventure spells' screens (Distant Vision, Detect Magic, …); guild spells fixed by the map
        in the editor (map format v30); the guild's spell book button
      - ADR-120 / ADR-121: the siege's breakable gate, keep shooter and Earthquake in 3D; assembled relics' hero-screen buttons
      - Battle: deployment step (ADR-076) with drag and drop (ADR-155), war machine footprints in 3D, surrender button (ADR-081), Necromancy screen (ADR-078)
      - Game flow: victory screen with score and "Save replay", main menu (ADR-103, ADR-104), the conditions panel's difficulty row,
        the trading screen (ADR-067)
      - Towns: the unique buildings on the town screen and their visit messages (ADR-138); the Undead Transformer's section (ADR-143)
      - Map objects: the University's and War Academy's lessons in the object panel (ADR-139)
      - The Grail: puzzle map window (P), digging (G), holes, obelisk and Grail building notices, the editor's Grail tool, the template
        editor's obelisk count (ADR-140)
      - Map objects: power-up choices (Learning Stone etc.), utility panels and the notice panel, the second and third catalogues'
        screens (ADR-079, ADR-080, ADR-082), Pandora's Box (ADR-105)
      - Editor: hero limit setting on the conditions panel, town faction in the inspector (ADR-083)
      - New-game screen: user templates from the editor's `templates` folder
- [x] Seen in Godot (ADR-235): Resurrection; Grave Whisper, Ledger of Ages, Eavesdrop; the AI's buffs, curses and revives; a guild spell
      set by hand in the editor; a dug hole on the map; Meteor Shower III's rubble on the 3D field

## Bugs
- [x] Keep foliage and ground clutter behind the opening fog wave on Geometry Grove (ADR-176).
- [x] At game start the fog opens around the starting hero, not around the starting town (owner, 2026-11-06): towns now see from their
      centre cell, radius 10 (ADR-141)
