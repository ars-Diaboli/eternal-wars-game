# Owner decisions delivery history

## The owner's answers and notes of 2026-12-12
- [x] EVT-7 and CMB-14: a map event's Build skips a dwelling the 7-of-9 rule has closed, may give a second Capitol, and the
      validator warns about a Build it will skip (ADR-547); the battle AI weighs a creature's heal like a damage spell, so computer
      Druids cast Regrowth (0.02 → 0.5 a battle) on a wounded stack worth more than their shot, `sim battle` counting the
      creatures' casts (ADR-548)
- [x] AI-1 (ADR-549): the adventure AI's targets and the guards it weighs from its player's memory (an object never seen is no
      target, a guard out of sight counts as last seen); refog games as long as before
- [x] MAP-39 (ADR-550, ADR-551): fairness rules in the template (each measure enforced, advisory or off; template format v12; the
      template inspector's rows; advisory notes on the new-game screen, the Generate tab, the preview and the Seeds tab; Eight
      kingdoms' treasure advisory) and small gaps repaired before an attempt is thrown away (treasure amounts, mine swaps, guard
      counts; generator v27): over the plan's 190 maps 1.71 attempts a map before, 1.33 after (Six Banners 3.75 to 1.55 a seed)
- [x] CONT-8, the models' weight (ADR-552): `tools/model-textures.py` makes each textured model's light copy (`256/`, pictures at
      most 256 px; the full set at most 1024); the graphics level's Medium and Low draw it, High the full set; the editor's Model
      textures preference; the scenery's textures 117–125 → 8–15 MB of video memory
- [x] The owner's UI notes (ADR-553): a shot's damage share beside the shoot cursor (`ShotFactor`), the town list's green check
      mark for a town that built today, hero portraits as tall as the town pictures, war machines in colour (silver only for an
      empty slot)
- [x] The nature packs (ADR-554, ADR-555): 286 models the owner generated with ChatGPT (trees, dead trees, shrubs, obstacles, plants, remains, giant
      skeletons, hamlet buildings) catalogued by terrain in `scenery-models.csv`, each on several terrains; every piece turned and
      sized ±10 % from its tile (front-facing ones ±45°), large ones 18 % larger; the old trees and plant clutter dropped; the
      generator's like-by-like scenery and caps a fill (skeletons 1, hamlet buildings 3; generator v28); Ember March, Towns,
      Frostfang Pass and Four Banners dressed with them
- [x] CONT-2 (ADR-556): the Behemoth line Medium (3×3); Large (4×4) only for the great dragons and the Bone, Ghost and Lich Dragon
- [x] RMG-23, piles by mines (ADR-557): 0–3 piles of a mine's own resource beside its entrance (20 / 40 / 30 / 10 %), each a day of
      its output, treasure but no band's pile; the template's "Piles by mines" switch (format v13); generator v29
- [x] A town layout kept a faction (TOWN-24, ADR-558): the memory setting (Auto, Keep more, Keep less) and `MemoryPolicy`; layouts of
      the factions at this screen kept by free memory and the 1 GB video budget; a loading panel for a layout not kept
- [x] CONT-4 (ADR-559): departures.md compares every system with HoMM5 and Olden Era instead of departing from HoMM3, with ten open
      twists for the owner
- [x] The village models (ADR-560): Medieval Hamlet II–IV (18 buildings) and Rural Equipment I–II (12 farmyard props), the catalog
      316 models; the farmyard kind (3 a fill) grows by the hamlet (the village group); a mirrored zone's copy and fill one fill for the
      landmark caps and a zone's seals another (a swamp start had 26 buildings); generator v30
- [x] The fells and backwater models (ADR-561): eight packs, 56 obstacles (the backwater, tor and treeline kinds) and 16 clutter
      pieces, the catalog 388 models; backwater models seated at the water's surface; the Tundra Stones as stony clutter of seven
      grounds; generator v31
- [x] The thin grounds' models (ADR-562): twelve packs, 74 obstacles (the scrub, shore, blight and graveyard kinds) and 48 clutter
      pieces, the catalog 510 models; every ground draws the clutter kinds its catalog pieces dress; the clutter always on the light
      texture set; generator v32
- [x] Models simplified and the owner's budgets (ADR-563): `tools/simplify-models.py` (gltfpack, 0.5 % error, goals by role and
      footprint) took 115 models from 1.65 M to 1.24 M triangles; leaf cards and two grassy clutter pieces left as made; the game 1,000
      draw calls and 2 M primitives, the editor 11 M primitives
- [x] Apply preset-specific [game video memory limits](../../docs/technical/development.md#game-timing) and raise the [editor budget](../../docs/technical/development.md#editor-timing) on both presets (ADR-724).
- [x] The ridges and red-rock models (ADR-564): ten packs, 72 obstacles and 24 clutter pieces for the wasteland, rocky ground, sand
      and the cursed lands, the catalog 606 models; the butte kind for the desert's red-rock formations; generator v33, its map within
      the budgets
- [x] The model tools in the repository (ADR-565): the packs' notes in `tools/model-packs/`, `tools/scenery-rows.py`,
      `simplify-models.py --keep` and `tools/compare-models.py`; what lies outside the repository and the agents' notes in development.md
- [x] Regional landmarks and stone formations for all passable grounds (ADR-571). See Environment gaps for coverage.
- [x] Adventure guards and neutral creatures use painted meshes with idle motion (ADR-578).
- [x] Large scenery and mine models (ADR-571). Terrain variants, mine and deposit families, obelisk, ground scatter
      and darker grass. Smoke maps exercise the landmark models in the game and editor.
- [x] Ten shared landmark meshes with 5,186–8,710 triangles and 28 individual 1024 px finishes (ADR-579).
- [x] Share nine terrain and clutter meshes and three conifer profiles across 46 variants with individual 1024 px finishes (ADR-579).
- [x] Restore the 23 owner-selected terrain and clutter originals and preserve the other mesh bindings.
- [x] Reuse prepared ground plants during scenery reveal for matching files and wind settings (ADR-601).
- [x] Shared terrain and nature meshes for ruins, stone formations, springs, rifts, mine scenery, cypresses and gravel retain their catalog footprints (ADR-579).
- [x] [Static environment asset audit](../../docs/papers/material-audit.md) and fixed deadwood comparison in Game and MapEditor.
- [x] Shared deadwood finish and geometry-only stump trial in both apps and tiers (ADR-584).
- [x] Staged conversion, ordered bindings and verified full and light export dependencies (ADR-585).
- [x] [Five paired finish trials](../../docs/papers/material-waves.md) for broadleaves, stone, understory, timber and masonry, and moss (ADR-586).
- [x] [Stable plant variation, fitted scenery bounds and zoom-dependent shadow range](../../docs/papers/material-range.md) in the two map views (ADR-588).
- [x] [Production batch and material library closeout](../../docs/papers/material-closeout.md) with six dead trees, tiered export checks and dense-map shadow bounds (ADR-593).
- [x] Check shutdown for object and resource leaks in the game and editor material probe.
- [x] Large editor maps prioritize the visible area and resume per-level construction (ADR-670).
- [x] Rendered CI exercises pan, zoom, level switching and deferred terrain painting, then checks undo and terrain shader texels on both levels.
- [x] [Six local Godot 4.8 editor runs](../../docs/papers/geometry-followup-2026-12-20.md) meet opening, paint and deferred-step budgets on the RX 7900 XT (ADR-670).
- [x] Rendered CI checks opening fog, zoom reveal, and the viewer's live, remembered and rediscovered Imp captions.
- [x] [Inspect slow zooms and winter scenery](../../docs/papers/geometry-residency-2026-12-20.md#foliage-and-movement) across both detail switches.
- [x] [Compare High, Medium and Low](../../docs/papers/geometry-performance-2026-12-20.md#graphics-presets) on the discrete and integrated GPUs before widening the geometry pilot (ADR-649).
- [x] Cull editor-only object batches, start-zone plates and fragments behind opaque docks (ADR-682).
- [x] Set [editor hardware requirements](../../docs/technical/development.md#editor-timing) independently of the game. Support Medium and High only, targeting 120 FPS on the RX 7900 XT. Low-end hardware is outside editor support (ADR-705).
- [x] Add [regional ground plants](../../docs/content/environment-gaps.md) on six sparse grounds and verify palm blades and discarded source hulls (ADR-554, ADR-717).
