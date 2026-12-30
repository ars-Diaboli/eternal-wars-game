# Decisions: Presentation · assets

**Covers**: Presentation decisions for assets.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [208](#adr-208-map-objects-are-drawn-in-batches-captions-show-nearby-or-under-the-pointer-adr-031-adr-207-2026-11-18) | Map objects are drawn in batches; captions show nearby or under the pointer (ADR-031, ADR-207, 2026-11-18) | implemented |
| [211](#adr-211-faction-crests-stand-beside-a-faction-wherever-the-ui-names-one-owners-heraldry-sheets-2026-11-18) | Faction crests stand beside a faction wherever the UI names one (owner's heraldry sheets, 2026-11-18) | — |
| [245](#adr-245-asset-prompts-for-spells-creatures-heroes-and-towns-ui-pieces-roads-and-rivers-the-puzzle-map-and-the-environment-cursors-in-grey-iron-one-layout-for-every-prompt-file-owner-adr-116-adr-204-adr-244-2026-11-20) | Asset prompts for spells, creatures, heroes and towns, UI pieces, roads and rivers, the puzzle map and the environment; cursors in grey iron; one layout for every prompt file (owner, ADR-116, ADR-204, ADR-244, 2026-11-20) | accepted |
| [248](#adr-248-icons-and-portraits-painted-realistically-not-as-cartoons-new-style-blocks-and-an-anti-cartoon-negative-owner-adr-116-adr-245-2026-11-20) | Icons and portraits painted realistically, not as cartoons: new style blocks and an anti-cartoon negative (owner, ADR-116, ADR-245, 2026-11-20) | accepted |
| [249](#adr-249-prompts-ready-to-paste-one-block-a-sheet-at-most-a-lead-and-an-item-elsewhere-negatives-joined-in-advance-owner-adr-245-adr-248-2026-11-20) | Prompts ready to paste: one block a sheet, at most a lead and an item elsewhere, negatives joined in advance (owner, ADR-245, ADR-248, 2026-11-20) | accepted |
| [284](#adr-284-faction-key-paintings-set-each-towns-look-owner-adr-008-adr-246-adr-248-2026-11-22) | Faction key paintings set each town's look (owner, ADR-008, ADR-246, ADR-248, 2026-11-22) | accepted |
| [429](#adr-429-scenery-drawn-as-its-models-one-per-row-and-ground-family-the-nearest-family-standing-in-owner-adr-416-adr-425-adr-426-2026-11-29) | Scenery drawn as its models, one per row and ground family, the nearest family standing in (owner, ADR-416, ADR-425, ADR-426, 2026-11-29) | implemented; trees superseded by ADR-554 |
| [437](#adr-437-map-objects-drawn-as-their-own-models-objectidglb-one-for-every-ground-the-owners-16-pickups-in-owner-adr-429-2026-11-30) | Map objects drawn as their own models, object_<id>.glb, one for every ground; the owner's 16 pickups in (owner, ADR-429, 2026-11-30) | implemented, superseded in part by ADR-851 and ADR-856 |
| [441](#adr-441-environment-prompts-one-file-a-category-walkable-ground-clutter-prompts-per-terrain-owner-adr-425-adr-426-2026-11-30) | Environment prompts one file a category; walkable ground clutter prompts per terrain (owner, ADR-425, ADR-426, 2026-11-30) | accepted |
| [484](#adr-484-resource-piles-turned-3045-off-the-grid-pickups-glow-a-little-a-warm-rim-and-a-round-light-under-them-owner-adr-437-2026-12-05) | Resource piles turned 30–45° off the grid; pickups glow a little: a warm rim and a round light under them (owner, ADR-437, 2026-12-05) | implemented |
| [492](#adr-492-placeholder-looks-for-the-map-objects-without-art-walled-towns-by-faction-mines-buildings-and-scenery-of-simple-shapes-owner-adr-254-2026-12-05) | Placeholder looks for the map objects without art: walled towns by faction, mines, buildings and scenery of simple shapes (owner, ADR-254, 2026-12-05) | implemented |
| [529](#adr-529-the-maps-objects-are-drawn-from-one-unit-mesh-a-shape-and-their-lasting-effects-are-batch-shaders-adr-492-adr-521-2026-12-12) | The map's objects are drawn from one unit mesh a shape, and their lasting effects are batch shaders (ADR-492, ADR-521, 2026-12-12) | implemented |
| [543](#adr-543-one-material-a-kind-of-bevel-a-themed-control-looked-at-once-a-frame-one-watch-on-the-trees-new-nodes-adr-310-adr-521-2026-12-12) | One material a kind of bevel, a themed control looked at once a frame, one watch on the tree's new nodes (ADR-310, ADR-521, 2026-12-12) | implemented |
| [552](#adr-552-the-models-two-texture-sets-1024-and-256-px-drawn-by-the-graphics-level-the-editors-model-textures-preference-owner-cont-8-adr-429-adr-437-adr-530-adr-531-adr-533-2026-12-12) | The models' two texture sets, 1024 and 256 px, drawn by the graphics level; the editor's Model textures preference (owner, CONT-8, ADR-429, ADR-437, ADR-530, ADR-531, ADR-533, 2026-12-12) | implemented; the ground clutter's set superseded by ADR-562 |
| [553](#adr-553-the-owners-notes-of-2026-12-12-a-shots-penalty-beside-the-cursor-a-green-check-mark-for-a-town-that-built-today-hero-portraits-as-tall-as-the-town-pictures-war-machines-in-colour-adr-204-adr-309-adr-421-adr-461-owner-2026-12-12) | The owner's notes of 2026-12-12: a shot's penalty beside the cursor, a green check mark for a town that built today, hero portraits as tall as the town pictures, war machines in colour (ADR-204, ADR-309, ADR-421, ADR-461, owner, 2026-12-12) | implemented |
| [554](#adr-554-the-nature-models-trees-shrubs-obstacles-remains-a-hamlet-and-ground-plants-from-the-owners-packs-each-for-several-grounds-drawn-turned-and-sized-from-the-tiles-owner-adr-157-adr-425-adr-429-adr-489-adr-552-2026-12-13) | The nature models: trees, shrubs, obstacles, remains, a hamlet and ground plants from the owner's packs, each for several grounds, drawn turned and sized from the tiles (owner, ADR-157, ADR-425, ADR-429, ADR-489, ADR-552, 2026-12-13) | implemented; stony clutter partly superseded by ADR-561 |
| [563](#adr-563-the-models-simplified-where-their-size-on-the-map-does-not-call-for-their-triangles-within-half-a-percent-of-their-shape-the-owners-frame-budgets-for-the-nature-packs-owner-adr-521-adr-552-adr-554-adr-562-2026-12-13) | The models simplified where their size on the map does not call for their triangles, within half a percent of their shape; the owner's frame budgets for the nature packs (owner, ADR-521, ADR-552, ADR-554, ADR-562, 2026-12-13) | implemented, editor video memory superseded by ADR-722 |
| [565](#adr-565-the-model-tools-in-the-repository-the-packs-notes-kept-catalog-rows-from-a-spec-originals-kept-and-compared-by-eye-what-lies-outside-the-repository-written-down-owner-adr-554-adr-563-adr-564-2026-12-14) | The model tools in the repository: the packs' notes kept, catalog rows from a spec, originals kept and compared by eye; what lies outside the repository written down (owner, ADR-554, ADR-563, ADR-564, 2026-12-14) | implemented |
| [571](#adr-571-landscape-variants-resource-sites-and-grass-2026-12-14) | Landscape variants, resource sites and grass (2026-12-14) | implemented |
| [578](#adr-578-adventure-guard-models-2026-12-15) | Adventure guard models (2026-12-15) | superseded by ADR-819 |
| [579](#adr-579-shared-scenery-geometry-2026-12-15) | Shared scenery geometry (2026-12-15) | implemented |
| [584](#adr-584-shared-deadwood-finish-2026-12-17) | Shared deadwood finish (2026-12-17) | implemented |
| [585](#adr-585-ordered-material-bindings-2026-12-17) | Ordered material bindings (2026-12-17) | implemented |
| [586](#adr-586-environment-finish-recipes-2026-12-17) | Environment finish recipes (2026-12-17) | implemented |
| [587](#adr-587-modeled-pickups-2026-12-17) | Modeled pickups (2026-12-17) | implemented |
| [588](#adr-588-scenery-variation-and-shadow-range-2026-12-17) | Scenery variation and shadow range (2026-12-17) | implemented |
| [592](#adr-592-named-artifact-models-and-shared-rarity-colours-2026-12-17) | Named artifact models and shared rarity colours (2026-12-17) | implemented |
| [593](#adr-593-production-deadwood-and-sun-coverage-2026-12-17) | Production deadwood and sun coverage (2026-12-17) | wide range superseded by ADR-860 |
| [594](#adr-594-mirrored-scenery-2026-12-17) | Mirrored scenery (2026-12-17) | implemented |
| [601](#adr-601-reuse-prepared-ground-plants-2026-12-17) | Reuse prepared ground plants (2026-12-17) | implemented |
| [603](#adr-603-compact-mine-architecture-2026-12-17) | Compact mine architecture (2026-12-17) | implemented |
| [604](#adr-604-snow-on-nature-models-2026-12-17) | Snow on nature models (2026-12-17) | implemented |
| [605](#adr-605-object-surroundings-on-the-drawn-map-2026-12-17) | Object surroundings on the drawn map (2026-12-17) | implemented |
| [606](#adr-606-snow-on-fixed-map-objects-2026-12-17) | Snow on fixed map objects (2026-12-17) | implemented |
| [607](#adr-607-dry-land-sawmill-2026-12-17) | Dry-land sawmill (2026-12-17) | implemented |
| [608](#adr-608-resource-visibility-and-site-angles-2026-12-18) | Resource visibility and site angles (2026-12-18) | implemented |
| [611](#adr-611-mine-motion-and-smoke-visibility-2026-12-18) | Mine motion and smoke visibility (2026-12-18) | implemented |
| [615](#adr-615-resource-pile-animation-and-pickup-light-2026-12-18) | Resource pile animation and pickup light (2026-12-18) | implemented |
| [618](#adr-618-working-hamlets-2026-12-18) | Working hamlets (2026-12-18) | implemented |
| [627](#adr-627-adventure-buildings-and-faction-towns-2026-12-18) | Adventure buildings and faction towns (2026-12-18) | implemented |
| [628](#adr-628-bounded-scenery-loading-2026-12-18) | Bounded scenery loading (2026-12-18) | implemented |
| [635](#adr-635-regional-buildings-and-landscapes-2026-12-18) | Regional buildings and landscapes (2026-12-18) | implemented, inns and markets superseded by ADR-804 |
| [639](#adr-639-site-lighting-and-motion-2026-12-18) | Site lighting and motion (2026-12-18) | implemented |
| [661](#adr-661-regional-finishes-and-generated-settlements-2026-12-19) | Regional finishes and generated settlements (2026-12-19) | implemented |
| [664](#adr-664-boulder-geometry-and-shadow-casting-2026-12-19) | Boulder geometry and shadow casting (2026-12-19) | implemented |
| [738](#adr-738-shared-guard-geometry-and-fishing-settlements-2026-12-21) | Shared guard geometry and fishing settlements (2026-12-21) | implemented |
| [740](#adr-740-shared-nature-geometry-and-model-parts-2026-12-21) | Shared nature geometry and model parts (2026-12-21) | implemented |
| [742](#adr-742-shared-foliage-and-lava-textures-2026-12-21) | Shared foliage and lava textures (2026-12-21) | implemented |
| [743](#adr-743-shared-workshop-finishes-2026-12-21) | Shared workshop finishes (2026-12-21) | implemented |
| [744](#adr-744-one-portrait-source-for-guard-paint-2026-12-21) | One portrait source for guard paint (2026-12-21) | implemented |
| [751](#adr-751-industrial-buildings-follow-known-town-gates-2026-12-22) | Industrial buildings follow known town gates (2026-12-22) | implemented |
| [799](#adr-799-solid-map-artifacts-with-inventory-paint-2026-12-27) | Solid map artifacts with inventory paint (2026-12-27) | implemented |
| [804](#adr-804-common-roadside-services-and-ten-town-exteriors-2026-12-28) | Common roadside services and ten town exteriors (2026-12-28) | implemented |
| [807](#adr-807-start-town-screen-models-with-space-for-two-more-unique-buildings-2026-12-28) | Start town screen models with space for two more unique buildings (2026-12-28) | implemented, source triangle budget superseded by ADR-828 |
| [808](#adr-808-model-every-town-building-level-and-join-the-streets-to-the-painted-skyline-2026-12-28) | Model every town building level and join the streets to the painted skyline (2026-12-28) | implemented, superseded in part by ADR-809 |
| [809](#adr-809-open-the-edges-of-every-town-screen-to-the-landscape-2026-12-28) | Open the edges of every town screen to the landscape (2026-12-28) | implemented |
| [810](#adr-810-ground-adventure-sites-and-wear-their-approaches-2026-12-28) | Ground adventure sites and wear their approaches (2026-12-28) | implemented |
| [811](#adr-811-scale-hamlet-scenery-against-the-tree-canopy-2026-12-28) | Scale hamlet scenery against the tree canopy (2026-12-28) | implemented |
| [812](#adr-812-fit-living-trees-and-rural-scenery-against-towns-2026-12-28) | Fit living trees and rural scenery against towns (2026-12-28) | implemented |
| [817](#adr-817-shape-each-town-around-its-terrain-and-turn-buildings-towards-their-streets-2026-12-28) | Shape each town around its terrain and turn buildings towards their streets (2026-12-28) | partly superseded by ADR-826 |
| [863](#adr-863-recruit-specific-adventure-dwellings-and-adjacent-visits-2026-12-30) | Recruit-specific adventure dwellings and adjacent visits (2026-12-30) | implemented |

### ADR-208: Map objects are drawn in batches; captions show nearby or under the pointer (ADR-031, ADR-207, 2026-11-18)
**Status**: implemented. Rendering only: no rule, save or map format changes.

- **Why**: every object was a node with a mesh instance per box (its blocked cells, its entrance, its flag) and a caption of its own: a
  generated 256 × 256 map of about 2,000 objects made about 7,000 nodes, and every caption on the level was drawn wherever the camera was.
- **Batches** (`MapObjectsView`): the boxes, plates and flags of a level's objects are instances of one `MultiMesh` per box size, coloured per
  instance (the colours read as before: the instance colour is taken as sRGB). A removed object's instances are hidden and reused; when all
  are taken, the instances are doubled. Only the quest objects' shapes (EVT-5) stay nodes of their own.
- **Captions** show within `MapObjectsView.CaptionRange` (20 world units) of the camera, fading out over the last 2; the camera starts 16
  from what it looks at, so the captions around it show and zooming out hides them. The object under the pointer shows its caption from
  any distance: the game's and the editor's input set `MapViewContext.Pointed`.
- **Effect** (the editor on generated maps): nodes 7,017 → 1,250 at 256 × 256 (1,969 objects), 3,883 → 1,176 at 144 × 144. Draw calls in
  view stay about the same (about 135); the gain is in nodes, memory and the far captions not drawn.

### ADR-211: Faction crests stand beside a faction wherever the UI names one (owner's heraldry sheets, 2026-11-18)

- **Art**: the owner's heraldry sheets ([icon-prompts.md](../../docs/content/prompts/icon-prompts.md), sets 23–28), cut into `textures/ui/heraldry/`:
  `crest_<town>.png` and `crest_group_<group>.png` (the figure on a painted shield) and `charge_<id>.png` (the figure alone, engraved
  silver rather than the flat white the prompts asked for: its alpha still serves as a mask). Loaded by `Heraldry`, scaled and cached like
  the other icons; without the file the UI shows the name alone.
- **Where**: the town type's crest before the town's name in the town list and the kingdom overview, beside the town screen's title and the
  hero screen's (a roster hero's faction), on each tavern card, in the new-game screen's faction column (each choice and the fixed
  faction), the leaderboard's faction column and the map editor's faction choices (the town inspector, the week events' factions).
- **Not yet**: the group crests (no screen names a group) and the charges in the player's colour on banners and map flags, which need
  textured banner meshes first.

### ADR-245: Asset prompts for spells, creatures, heroes and towns, UI pieces, roads and rivers, the puzzle map and the environment; cursors in grey iron; one layout for every prompt file (owner, ADR-116, ADR-204, ADR-244, 2026-11-20)
**Status**: accepted; the "one layout" point superseded by ADR-249. Art direction and asset prompts only; no code, rule or format change. Parts marked *(proposal)* in the prompt
files (creature and hero backdrops, the puzzle picture over closed pieces, textured road and river strips, bridges, scatter debris,
nine-slice UI frames) need view work once the art exists.

- **One layout** (owner): every prompt file in `docs/content/prompts/` reads the same way: a short intro, "Compose a prompt" (a formula
  of named blocks), "Blocks", "Output", the subjects, "After generating". Engine detail, sources and lore that do not go into a prompt
  are left to the design docs and ADRs; the terrain file loses its "How the game uses them" and world sections.
- **Cursors in grey iron** (owner: the first takes came out brown, the horses above all): every cursor is cold grey iron and steel,
  the horse a forged iron figure, bronze, gold and brown named in the negative prompt. Sets 1–3 are to be regenerated.
- **New prompt files**: [spell-icon-prompts.md](../../docs/content/prompts/spell-icon-prompts.md) (36 common spells, six a school: the
  heroes' specialties, the creature casters' spells, the staple adventure spells),
  [creature-icon-prompts.md](../../docs/content/prompts/creature-icon-prompts.md) (all 180 creatures, a base above its upgrade on one
  sheet, one file a faction under `creature-icons/`, and a backdrop a faction),
  [hero-town-icon-prompts.md](../../docs/content/prompts/hero-town-icon-prompts.md) (the 128 roster heroes, the ten town types walled
  and as villages), [ui-element-prompts.md](../../docs/content/prompts/ui-element-prompts.md) (frames, buttons and their states, slots,
  skill-level frames, bars, screen and town-screen backgrounds),
  [road-river-prompts.md](../../docs/content/prompts/road-river-prompts.md) (three roads, four rivers, three bridges),
  [puzzle-map-prompts.md](../../docs/content/prompts/puzzle-map-prompts.md) (a picture a playable faction, its chief figure in the centre
  that opens last), [environment-prompts.md](../../docs/content/prompts/environment-prompts.md) (`scenery.csv`'s pieces per ground
  family, battle obstacles, scatter debris, shared materials).
- **Portraits** face right and keep the face and weapon in the middle band of the cell, so the wide army slots can crop them.

### ADR-248: Icons and portraits painted realistically, not as cartoons: new style blocks and an anti-cartoon negative (owner, ADR-116, ADR-245, 2026-11-20)
**Status**: accepted. Art direction and asset prompts only; no code, rule or format change.

- **Owner**: the generated icons come out too cartoonish; the prompts, including those of icons already generated, are to make them
  less so.
- **Style blocks** (`ICON-STYLE-A`, `ICON-STYLE-B`, `ICON-STYLE-CREST`, `SPELL-STYLE`, `CREATURE-STYLE`, `BACKDROP-STYLE`, `HERO-STYLE`,
  `TOWNICON-STYLE`, `CURSOR-STYLE`): a realistic painterly style like a detailed oil painting or concept-art study; true proportions and
  anatomy; real materials with fine wear; naturalistic light with a full range of values and muted colour. Edges come from light and
  shadow, not drawn lines; "bold", "simple" and "chunky" are gone. Readability at 32 px rests on silhouette and value contrast. The
  cursors keep their thick dark outline, which they need over the map, but their metal is drawn realistically.
- **`ICON-NEG-TOON`** (in [icon-prompts.md](../../docs/content/prompts/icon-prompts.md)): cartoon, comic, cel shading, flat fills,
  vector and clip art, mobile-game icons, thick outlines, exaggerated proportions, glossy plastic, oversaturated colour. Added to the
  negative of every painted sheet (tiers A and B, crests, spells, creatures, heroes, towns). The cursors get the same words in
  `CURSOR-NEG`, without the outline terms. `ICON-NEG` now names "plastic CGI render" instead of "3D render", so realism is not pushed
  away.
- **Unchanged**: tier C (one-colour button symbols the theme tints) and the heraldic charges (flat white stencils), which are flat by
  design.
- **Regenerate**: the icons and crests already in `textures/ui/` (tiers A and B, the crests) and cursor sets 1–3.

### ADR-249: Prompts ready to paste: one block a sheet, at most a lead and an item elsewhere, negatives joined in advance (owner, ADR-245, ADR-248, 2026-11-20)
**Status**: accepted. Asset prompts only; no code, rule or format change. Supersedes ADR-245's "one layout" point; superseded in part by ADR-426 (the road, river and environment files).

- **Owner**: a prompt should not need three or more text blocks put together by hand.
- **Sheets** (icons, cursors, spells, creatures, heroes, town icons, UI state sheets): every sheet has **one complete prompt block**:
  style, look, grid sentence and the numbered cells already joined, every "cell rule" written out. The tables keep the cell → file
  mapping and the check-only columns (hotspot, "reads as"); the subjects live only in the prompt.
- **Single pieces with variants** (terrain map or battlefield, town stages, scenery per ground family, siege pieces): at most **two
  pieces**, a pre-joined lead and the item's own block.
- **Negatives**: one ready negative block per kind of prompt, joined in advance; every file is self-contained (no blocks taken from
  another file), except the faction creature files, which link to one negative in the creature file.
- **Cost**: the shared style wording is repeated in each prompt of a file; a change to it is made in every copy (each file's "Shared
  wording" note says which words to search for).

### ADR-284: Faction key paintings set each town's look (owner, ADR-008, ADR-246, ADR-248, 2026-11-22)
**Status**: accepted. Art direction only; no code, rule or format change.

- **Owner**: the generated town paintings (one to three a town, Conflux and Dragon Utopia included) set the factions' and the game's
  design direction.
- **Where**: the paintings are in `docs/content/art/towns/`; [faction-art.md](../../docs/content/faction-art.md) states what they
  share and each town's setting, light, landmark, buildings, colours and what to avoid. Where a town has more than one painting, the
  first is the reference and the others are variations.
- **Precedence**: every faction asset follows them (the town scene and its models, the adventure-map town models, the town-screen
  backgrounds, backdrops, puzzle pictures). A prompt or model that disagrees is fixed, not the painting.
- **Changes in the prompt files** (town models, town icons, town-screen backgrounds, the Haven and Necropolis puzzle pictures, the
  Necropolis backdrop): Haven is a lakeside town under a castle with round, conical-roofed towers and the gold sun on its
  banners (no sun-cage brazier); Necropolis' light is cyan on a grey plain and its spire a straight obelisk; Dungeon is an enclosed
  cavern with a gothic citadel (no sinkhole, no pool); Conflux has the Altar of Thought, a castle and a mage guild instead of the gear;
  Dragon Utopia is dark granite with a dragon-head crag (no sun relief); Swamp Bestiary stands in a dark pine forest with cyan accents.
- **Shared look** (ADR-008, ADR-248): painterly realism from one camera, a low calm foreground, seven to nine readable buildings, one
  focal point, warm light against cool shadow, magic glow only in small accents.
- **Regenerate**: the existing `puzzle_haven`, `puzzle_necropolis` and `creature_backdrop_necropolis` pictures, made from the old
  prompts (hill-town, crooked spire, green sky).
- **Open**: TOWN-18 (one mood per faction) can take each painting's light as the faction's lighting set; the second takes' light
  (Haven overcast, Stronghold dusk) could serve for weather or a week's tint.

### ADR-429: Scenery drawn as its models, one per row and ground family, the nearest family standing in (owner, ADR-416, ADR-425, ADR-426, 2026-11-29)
**Status**: implemented (2026-11-29); its trees, forests and dead trees superseded by ADR-554 (the rocks stay). The owner's 24 rock models in `models/scenery/` (small: every family but fire; medium and large:
green, cold, dry, fire, deep, rock; huge: green, dry, fire, deep, rock) and 8 dead trees (pair and stand: cold, dry, wet, dead); the
other rows keep their boxes. With the dead trees (4,500–19,000 triangles a piece, over the prompts' budget) and the ground at 3 × 3
(ADR-430) the dense map's editor runs near its budgets: idle 115–117 fps, painting 58–64 fps, opening 2.6–3.3 s.

- **Owner**: apply the generated scenery models.
- **Families** (`SceneryFamilies`, Core): the environment prompts' eight (green, cold, dry, wet, dead, fire, deep, rock), each ground in
  one (water with the wet, the impassable rock with the rock). A piece takes the family most of its blocked cells' ground is in, read
  again when the editor paints under it. Drawing only.
- **Models** (`SceneryModels`): `models/scenery/scenery_<kind>_<size>_<family>.glb` (`scenery.rock.small` on snow →
  `scenery_rock_small_cold.glb`). A family not drawn for the row shows the nearest drawn one (each family's three nearest looks, then the
  rest in the prompts' order: a small rock on lava is the dry one until a fire one exists); a row with none keeps its stand-in boxes, as
  does the editor's object browser (its pictures stay the stand-ins').
- **Placing**: centred on the footprint's box, on the lowest ground of its blocked cells, never larger than the footprint as drawn, turned
  and mirrored as the piece lies (a mirror is skipped for a shape that is its own mirror image). A shape a quarter turn (or a half) keeps
  is turned further by its tile, so the same rock does not stand alike everywhere.
- **Drawing**: each mesh of a model is instanced per 32-tile square, as the boxes are (ADR-425), with Godot's own levels of detail. The
  dense 192 × 192 map (19,674 scenery pieces) still meets every editor budget: idle 128–145 fps (160 with boxes), painting 77–84 fps,
  opening 2.4–2.8 s.
- **Files**: a model keeps its geometry and materials; its pictures are split out beside it (`models/scenery/textures/`, at most 1024 px
  as the prompts ask, one file for a picture two models share), imported compressed with mipmaps, the normal maps as normal maps.

<a id="adr-437-map-objects-drawn-as-their-own-models-objectidglb-one-for-every-ground-the-owners-16-pickups-in-owner-adr-429-2026-11-30"></a>
### ADR-437: Map objects drawn as their own models, object_<id>.glb, one for every ground; the owner's 16 pickups in (owner, ADR-429, 2026-11-30)
**Status**: implemented (2026-11-30), superseded in part by ADR-851 and ADR-856 (fitted object group sizes).

- **Owner**: the 16 pickup models from [map-object-prompts.md](../../docs/content/prompts/map-object-prompts.md) used on the map: the six
  resource piles, the treasure chest, the Mage's chest, Pandora's box, the three artifact tiers, the campfire, the supply crates, the
  traveler's wagon and the corpse.
- **Lookup** (`SceneryModels.FindObject`): an object other than scenery is drawn as `models/objects/object_<id>.glb` when the file is
  there, the definition's id with its dots as underscores (`pile.gold` → `object_pile_gold.glb`), the same model on every ground (no
  ground families); without one it keeps its boxes. Drawn like the scenery's models (ADR-429): instanced per mesh and 32-tile square,
  centred on its footprint, made no larger than it, turned as the object lies and, for a one-tile object, a quarter turn more by its tile.
  A footprint without a blocked cell (a pile is all entrance) stands on its own tiles' lowest ground.
- **Robust**: a file that is there but fails to load (not imported in this app yet) keeps the boxes, as a missing one does.
- **Pictures**: taken out of the files into `models/objects/textures/` as `object_<material>.png` (256 px), one file for a picture several
  models share (wood, iron, forged iron, antique gold, rope and others): 47 pictures for the 16 models.
- **Cost**: 850–30,400 triangles a model (Pandora's box 30,400, the corpse 29,800, the major artifact 20,100, the relic 17,200, the wagon
  16,100, gold 13,400: most over the prompts' 3000), about 120 materials in all; 1,778 of these objects on the dense 192 map. Its editor
  with and without the models, run in turn: painting alike (60–61 against 59–63 fps), idle lower (106–114 against 131–152 fps), opening
  longer (3.4–4.4 against 2.9–3.1 s, over the 3 s budget). Fewer triangles and shared materials (one atlas a group) would win it back.
- **Known**: the mercury flasks' glass uses `KHR_materials_transmission`, which Godot's importer leaves out: the flasks draw opaque white.
  The editor's object browser still shows the boxes' thumbnails.


### ADR-441: Environment prompts one file a category; walkable ground clutter prompts per terrain (owner, ADR-425, ADR-426, 2026-11-30)
**Status**: accepted (2026-11-30); changes ADR-426 for the ground clutter. Built: the prompt files. The terrain pieces are prompts only:
the view still places ADR-425's five kinds as placeholder shapes. Its vegetation pieces superseded by ADR-554 (the nature packs' plants).

- **Owner**: prompts for walkable terrain clutter; the scenery prompts split by category, the one file having grown too large (2450
  lines, 220 blocks).
- **Split**: `environment-prompts.md` keeps what every block shares (files, use, negatives, families, output, after generating); the
  blocks moved word for word into `environment/` (rocks, plants, water and ground, ruins and bones, large scenery, battle obstacles,
  ground clutter, scatter props, materials), as the creature portraits are split by faction.
- **Ground clutter apart from scenery**: its own style sentences (part of the ground, never an obstacle or an item to pick up), four size
  sentences (within 0.3 × 0.3 units, so `GroundClutter`'s spread and largest size keep a piece on its tile; 0.08 / 0.2 / 0.3 / 0.5 tall)
  and `CLUTTER-NEG` (no gold, gems, crystals or glow: resources and treasure are objects). 50–300 triangles, no shadows, no front.
- **Pieces**: the five shared kinds keep their subjects and the tint (now `clutter_<id>.glb`, were `scatter_<id>.glb`); each of the 16
  walkable terrains with clutter gets three or four pieces of its own in its natural colour, made for its texture's look
  (`clutter_<terrain>_<piece>.glb`, 54 in all), stones only where the texture has them.
- **Proposed, not built**: a terrain's pieces join its kinds in `GroundClutter.Look`, taking most of the shared pieces' share there (the
  pebbles above all on the stone-free grounds); models in `models/clutter/`.

### ADR-484: Resource piles turned 30–45° off the grid; pickups glow a little: a warm rim and a round light under them (owner, ADR-437, 2026-12-05)
**Status**: implemented (2026-12-05). Pickup light colours and shapes superseded by ADR-583. Drawing only: no rule, save, LAN or map format change.

- **Owner**: rotate the resource piles 30–45 degrees to improve their perspective; add a slight glow to collectable items on the map for its
  readability.
- **Piles** (`SceneryModel.Place`): a resource pile's model is turned 30–45° off the tile grid, by its tile, on top of the quarter turn it
  already takes, so the tilted camera sees it from a corner, in depth, instead of face on; it is scaled by the turned model's box so it
  stays inside its tile.
- **Glow** (`MapObjectsView.IsCollectable`, `shaders/pickup_glow.gdshader`): what a hero picks up — resource piles, treasure chests,
  artifacts, loot and Pandora's Boxes — glows a little in a warm gold, pulsing slowly, each in its own phase: a rim where the model turns
  away from the eye (the model batches' material overlay; their meshes are theirs alone) and a soft round light 1.2 tiles wide on the
  ground under it. Added onto the picture, drawn under the fog; the editor shows it too.
- Smoke `editor-pickups`, `game-pickups` (`tools/smoke/pickups.ewmap.json`): every pile, a chest, the three artifacts, a Pandora's Box and a
  campfire.

### ADR-492: Placeholder looks for the map objects without art: walled towns by faction, mines, buildings and scenery of simple shapes (owner, ADR-254, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only; the art replaces each look as it arrives (a scenery model or an object's model wins).

- **Owner**: improve the placeholder 3D models of the map objects shown as cubes: mines, rocks and other scenery, towns and the rest.
- **Looks** (`PlaceholderLooks`, Godot.Shared): each kind without art is built of simple shapes on its footprint, in place of a box on
  every blocked tile. A town: a square of walls with corner towers and a gatehouse over the entrance, a keep and its tower, houses, in its
  faction's stone and roof colours, the keep's roof a pyramid, a dome or a spire by faction. A mine: a rocky hill with a timbered adit
  (boarded up when abandoned), a cart and its resource heaped in front, crystals on a crystal cavern; the sawmill, the alchemist's lab and
  the sulfur dune their own. A deposit: the hill with its resource's crystals. The buildings each a shape that tells them apart (a hall with
  stalls, a windmill, a water wheel, fountains, a well, temples, towers, tents, a ring of stones, a sphinx, a cage, a garrison's towers);
  creature banks by their rule (a cave, a graveyard, spires, a glen, ruins, a keep). Scenery by its kind (`SceneryTable.KindOf`): peaks
  highest in the middle (snow on the tallest), a volcano's lava, water with a sandy shore, forests and trees, walls and fissures turned
  along their run (diagonals too), ruins, bones, dunes, ice, pillars, mire; any other kind rocks. The quest objects keep their shapes.
- **Pieces** (`ModelPart`): the shapes add a four-sided pyramid and a gable roof (a prism), a sphere may be flattened, and a piece may be
  turned (Euler degrees). Each piece names the footprint tile nearest it and stands on that tile's ground. Variation (heights, offsets) is
  drawn from a hash of the definition's id, so a look is the same every run and its thumbnail hash (ADR-254) stays put.
- **Drawing** (`MapObjectsView`): every piece is an instance of a `MultiMesh` batch by shape, size and square of tiles (ADR-425), coloured
  per instance; no piece is a node of its own any more. Meshes are low in polygons (10 sides a cone or cylinder, 5 rings a sphere).
- **Kind switch**: `PlaceholderLooks` is a table by kind and joins `ArchitectureTests.KindTables` (ADR-469).
- **Tests**: `ArchitectureTests` (the registered kind tables). Looked at as renders of every built-in definition.

### ADR-529: The map's objects are drawn from one unit mesh a shape, and their lasting effects are batch shaders (ADR-492, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md)
(R1, R3, R4).

- **Why**: on the 256² benchmark map the objects cost 1,150 draw calls in the game (147 batches at the start of a run, 1,499 at its
  end, 8,245–9,604 nodes) and 3,889 draw calls in the editor (16,725 batches, 29,953 nodes). Every size of every piece was a mesh
  and a batch of its own, every sparkle and chimney a `GpuParticles3D` node with a pre-run, each editor level loaded the scenery
  models again, and the effects made a new material on every call.
- **Decision**: every placeholder piece and figure part is drawn from one unit mesh a shape (`PieceMeshes`), its size in the
  instance's transform. Only a proportion that changes a shape's geometry (a sphere's height, the top of a cone, cylinder or
  pyramid, a figure's capsule, torus and cylinder ratios) makes another unit, so the figures' shapes (ADR-492) are exact. The pieces
  share one shader (`map_pieces`) that matches the vertex-colour standard material and turns normals by the inverse transpose, so
  a scaled piece is lit as a sized mesh was. Sparkles and chimney smoke are stateless billboards moved in the vertex shader
  (`LastingEffects`: `map_sparkles`, `map_smoke`), one batch a look and region, with no particles and no shadow; they loop on the
  shader's clock, so nothing bursts when an object comes into view. `MapObjectsView` keeps no node but the captions, caches each
  definition's looks by orientation, and both levels share one `SceneryModels`. `Vfx` keeps its materials by effect and colour.
  The timing reports show the shadow pass's share and the idle frame's GPU and CPU render time.
- **Not taken**: dropping the shadows of small pieces (0.19 ms of GPU at most); one scaled capsule or torus for every figure (it
  changes ADR-492's shapes); multimesh particles with a process material (they keep state for each instance and need the pre-run);
  one batch a figure for the whole map in the editor (left to the editor's own pass).
- **Measured** (counts, the same on every run): the game's draw calls 1,150 → 477 idle (1,329 → 493 at the end of a run), batches
  147 → 15 (1,499 → 227), nodes 8,245 → 8,104 (9,604 → 8,323); the editor's draw calls 3,889 → 2,444, batches 16,725 → 4,462,
  nodes 29,953 → 11,018, video memory 857 → 592 MB, opening 10–16 s → about 5.7 s (the objects of a level about 4 s → 1.3 s).
  Primitives are what they were. The ten looks scenarios differ from before only in where a smoke puff or a sparkle is. Budgets
  lowered: the game 530 draw calls and 712 MB, the editor 2,710 and 652 MB.
- **What it did not buy**: the game's idle frame. Its GPU time stayed about 15 ms with the atmosphere off, because the objects
  were never what filled it: hiding them all changes nothing, the terrain's shader takes about 9.5 ms and its shadow pass 1.5 ms
  (3.18 M of the shadow pass's 3.46 M primitives are terrain), the sun's shadows 2.3 ms. The game's start is the terrain's texture
  arrays (5.6 s + 0.9 s for the two levels) and the HUD (about 2 s); the objects take 8 ms.
- **Docs**: [architecture.md](../../docs/technical/architecture.md), [development.md](../../docs/technical/development.md) (Game
  timing), [presentation.md](../../docs/design/presentation.md).

### ADR-543: One material a kind of bevel, a themed control looked at once a frame, one watch on the tree's new nodes (ADR-310, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 4 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: the plan held that a `ShaderMaterial` a bevelled control ends canvas batching at each of them. Measured, one material
  for every frame saves 3–15 % of a screen's canvas draw calls (text and pictures break most batches). The cost was work and
  garbage: about 500 materials alive on a game screen; a frame's constructor 714 B and its every `Refresh` about 672 B and
  10–18 µs (eight parameters set through new `StringName`s); and, not in the plan and the largest, `ThemedBevels` queued a
  deferred update on every `ThemeChanged`, each running whole refreshes: opening the hero screen ran 1,633 updates and 2,781
  refreshes (about 100 ms, 5 MB), one exchange action up to 3,426 updates (up to 529 ms, 13 MB). Four handlers on
  `SceneTree.NodeAdded` each paid 0.5–1.5 µs a node: under 1 ms in a hot-seat switch (10–69 nodes), about 13 ms at a game's
  start (3,600 nodes).
- **Decision**: every bevel frame of a kind (panel, slot, button) shares one `ShaderMaterial` holding the kind's uniforms. What
  differs a frame is an instance uniform on its canvas item (size, fills, the state's highlight, raise, rim tint, rim width and
  glow, the wear seed), sent only when it changes, through kept `StringName`s; colours go as `Vector4` (a `Color` given to an
  instance uniform is made linear). Instance uniforms keep canvas batching. A frame tuned by hand (the style sample) takes a
  copy of its kind's material. `ThemedBevels` looks at a control at most once a frame, at the frame's end, passes over a control
  whose box has not changed and replaces a frame only when its kind changes. `TreeWatch` (Godot.Shared) is the one subscriber to
  `NodeAdded`; views register with `Add<T>` and leave with `Remove<T>` on leaving the tree, and a handler that throws is reported
  without stopping the others (`UiSourceScanTests.OnlyTreeWatch_HandlesTheTreesNodeAdded`). `BevelFrame.Refresh` is split, so its complexity suppression
  goes (13 left).
- **Not taken**: one material for every kind (more instance slots for about 3 draw calls); the values through vertex colour or
  `CUSTOM` (instance uniforms batch); looking at the box on the host's draw instead of on `ThemeChanged` (draws come more often);
  the bevel shader in `ShaderWarmup` (it warms 3D shaders).
- **Checked**: frames of 40 scenarios (the menu, the HUD at its sizes and scales, mirrored and at 60 % opacity, the hero screen,
  towns, the exchange, battles, both style samples, ten editor scenarios) at noise level against the run before (a mean
  difference of at most 1.5, at most 0.14 % of pixels over 40; the outliers differ as much between two runs of the code before).
  Bevel materials alive 464–519 to 3; canvas draw calls 117 to 112 (HUD), 108 to 92 (town), 402 to 393 (hero screen); a frame's
  constructor and refresh 714 B and 672 B to 0; opening the hero screen about 100 ms to 3–8 ms and the frame's allocations
  7–10 MB to 3.9 MB; an exchange action up to 529 ms to under 10 ms, 15 MB to 2.2 MB; 4,000 nodes added 33 to 18 ms.
- **The limit it brings**: Godot keeps a block of its global shader buffer for every canvas item with instance uniforms, 4,096
  at the buffer's default size (`rendering/limits/global_shader_variables/buffer_size`). Counted: about 550 frames alive in the
  game whatever screen is open (its screens are built at the start), under 50 in the editor. With 5,000 more made on purpose
  Godot logged "Too many instances using shader instance variables" for each frame past 4,096, which fails a smoke scenario,
  and drew those with the shader's defaults. The buffer's size is raised if the count comes near.

### ADR-552: The models' two texture sets, 1024 and 256 px, drawn by the graphics level; the editor's Model textures preference (owner, CONT-8, ADR-429, ADR-437, ADR-530, ADR-531, ADR-533, 2026-12-12)
**Status**: implemented (2026-12-12); the ground clutter's set superseded by ADR-562 (always the light set). Rendering only: no rule, save, map format or LAN change. Adds a part to ADR-530's graphics levels.

- **Owner** (CONT-8): "introduce LOD/graphics quality setting, repackage glb models to 2 texture resolutions 1024 and 256 and use them
  according to LOD/graphics setting".
- **What the files were**: the scenery's and the objects' pictures are not inside the models but beside them (ADR-429, ADR-437): the
  scenery's 80 pictures at 1024 × 1024, 1024 × 768 (medium rocks) and 1024 × 512 (small rocks), PNG, imported VRAM-compressed with
  mipmaps (a 1024 normal map is 1.4 MB in video memory, a colour or ORM map 0.7 MB); the objects' 47 at 256 × 256; the clutter has none.
  All 45 scenery models together hold 117–125 MB of textures in video memory.
- **The tool** (`tools/model-textures.py`, Python with Pillow, re-runnable, `--check` writes nothing and exits 1 when out of date): the
  full set is each model where it is, a picture over 1024 px scaled down in place (none today); the light set is
  `models/<folder>/256/<name>.glb`, made for a model with a picture over 256 px: the same bytes when its pictures lie beside it (git and
  LFS keep one object for both), its pictures written at most 256 px into `256/textures/` (aspect kept: 256 × 192, 256 × 128), PNG kept;
  a model with its pictures inside is written again with them scaled. Normal maps are scaled as vectors and made unit length again,
  colour with alpha premultiplied, and a `MASK` material's picture keeps its share of texels over the cut-off (the pines' and the
  forest's leaves do not thin out). A new light file gets its full file's `.import` settings (VRAM, mipmaps, normal map); a light file no
  model asks for is removed. Today: 44 scenery models get a light copy (the grove has no pictures), the objects none (already 256 px).
- **Which set is drawn** (`ModelTextureSets` in Core; `GraphicsLevel.ModelTextures`): **High** the full set (the whole look, unchanged);
  **Medium** and **Low** the light set. `SceneryModels` reads a model's light copy where there is one and the full file otherwise, or
  when the copy does not load (not imported yet). The set is read when a map is loaded: another level shows on the models from the next
  game begun or loaded (the menu's tooltip says so); the rest of the level applies at once, as before.
- **The editor** (no graphics level; it draws every object of the map): a "Model textures" row in Preferences, Full (1024 px) by
  default or Light (256 px), from the next map opened (`EditorPreferences.ModelTextures`, `model_textures` in `editor-settings.cfg`).
  No own row in the game's Settings tab: ADR-530 chose three named levels over a switch for each effect.
- **Levels of detail**: the importer's mesh LODs were already on for every model (ADR-429). A coarser LOD threshold was measured and not
  taken: in the editor on the benchmark map 4,087,921 primitives at Godot's 1 px, 3,731,790 at 2 px (−9 %), 3,435,523 at 4 px (−16 %),
  3,067,641 at 8 px (−25 %), because a model's instances are drawn per 32-tile square and a square takes one level by its nearest
  point; above 2 px a whole square changes detail at once (pop-in), and no GPU time gain showed through the runs' noise.
- **Measured** (the 256² benchmark map; the machine was loaded by other sessions throughout, so times varied two- to threefold between
  runs and only counts are firm): in isolation (Godot, all 45 scenery models loaded) textures in video memory 117–125 MB → 7.6–15 MB, and
  for five large models (three huge rocks, the forest, a large rock) the textures' reading 161–226 ms → 120–138 ms (per-file overhead
  stays), the meshes' 80–90 ms either way. The editor's video memory 618–622 MB → 567–568 MB (−52 MB), draw calls and primitives the
  same (2,454 / 4,087,921), its GPU frame unchanged (the models' cost is their 2.9 M triangles, not their textures). The game at Medium
  659–682 MB → 655–657 MB at idle and 688–720 → 673–690 MB at the end (the players of a first day see few models); the hot-seat
  switch's `MapObjectsView` the first time large models show 285–406 → 191–326 ms. Budgets kept (High is unchanged).
- **Looks**: the light textures are not visible at the default and middle zooms; at the closest zoom they are softer (a fire rock's
  cracks blur), nothing breaks; leaves keep their outline. Smoke scenarios `editor-scenery-models`, `editor-scenery-models-light`,
  `game-scenery-models`, `game-scenery-models-medium` on `tools/smoke/scenery-models.ewmap.json`.
- **Not taken**: the light set at High (softer at the closest zoom); 512 px as the proposal had it (the owner chose 1024 and 256); a
  coarser LOD threshold (above); JPEG for opaque colour (the copies keep the full files' `textures/*.png` names so they stay byte for byte
  the same); switching the set at once (all objects drawn again; the next map load is enough for a setting changed rarely); copies of
  models whose pictures are 256 px already.
- **Open**: the switch's first read of large models is still mostly per-file and mesh time (about 9 ms a texture file however small,
  15–20 ms a model's meshes); the editor's 60 fps needs fewer triangles (smaller squares for LODs, or lighter meshes), not textures.
- **Docs**: [presentation.md](../../docs/design/presentation.md), [architecture.md](../../docs/technical/architecture.md),
  [development.md](../../docs/technical/development.md) (Model texture sets, Editor timing),
  [environment-prompts.md](../../docs/content/prompts/environment-prompts.md), [map-object-prompts.md](../../docs/content/prompts/map-object-prompts.md).

### ADR-553: The owner's notes of 2026-12-12: a shot's penalty beside the cursor, a green check mark for a town that built today, hero portraits as tall as the town pictures, war machines in colour (ADR-204, ADR-309, ADR-421, ADR-461, owner, 2026-12-12)
**Status**: implemented (2026-12-12). The owner's four raw notes in ideas.md.

- **Why**: four UI notes. A shooter's player could not see how much of a shot a range, a wall or a rock takes before firing. The town
  list dimmed its hammer once a town had built, which read as "can't build" rather than "done today". The hero list's portraits
  (48 px) stood shorter than the town list's pictures (60 px) at the other edge. And with the default aluminium Icons look a war
  machine showed silver in battle and on the hero's machine row next to the coloured creatures, so an owned machine and an empty
  slot looked alike.
- **Decision, the shot's penalty**: while the battle cursor is a bow or a broken arrow over a stack it can shoot, a badge at the
  cursor's bottom right shows the share of its damage the shot keeps, as a fraction: the ranged penalty (distance and cover, less
  Marksmanship; ADR-070, ADR-072) as (8 − penalty)/8, times 1/2 into or out of Darkness (ADR-149). These are the two multipliers the
  damage calculator applies to a shot alone. The stacks' own numbers (attack against defense, skills, spells, luck) stay with the status
  bar's estimate (ADR-314). The fraction is in lowest terms (7/8, 3/4, 1/2, 7/16) with the denominator capped at 16. Today's rules make
  nothing finer; a finer fraction would be rounded to the nearest sixteenth and never shown as nothing. A whole shot (1/1) shows no
  badge. Core: `ShotFactor` (`For`, `FromPenalty`, `Of`), `BattleCursors.Choice`, `CursorChoice.Shot`. The badge is the days
  badge's plate and font (ADR-204), now `CursorBadge` with a slash glyph, drawn by `GameCursors`.
- **Decision, the town list's mark**: `BuildingTree.MarkOf` gives `TownBuildMark`. The keep with a laurel wreath once nothing is left to
  build, also on the day the last building went up. Otherwise a green check mark on a day the town has built (`TownRules.HasBuiltToday`).
  Otherwise the hammer. The check mark is the existing aluminium confirm icon tinted with `UiTheme.BuiltTodayMark`; no new art is needed.
  The list already refreshes on `TownBuilt`, `DwellingBuilt` and `TurnStarted`.
- **Decision, the hero list**: an entry's portrait is as tall as a town's picture in the town list. Both are 60 px with a 2 px inset, and
  both entries are 64 px tall: `UiSizes.ListPictureHeight`, `ListPictureInset`, `ListEntryHeight`. The portrait is drawn as a picture
  inside the entry, as the town's is, no longer as the button's padded icon. The difficulty pieces, which borrowed the old portrait size,
  keep their 48 px.
- **Decision, the war machines**: a machine is shown in colour wherever it appears, whatever the Icons setting. That covers the hero and
  exchange screens' machine slots, the tavern's card, the blacksmith and the war machine factory, the battle's timeline and stack panel, and
  a battle's loss row (a machine id now finds its icon, `WarMachines.TryKindOf`). The silver (aluminium) picture only
  draws an empty war machine slot, dimmed (`HeroIcons.EmptyMachineSlot`). This widens ADR-461's coloured machines from the hero
  screen to everywhere.
- **For the checks**: `--show-cursor` draws the cursor as a picture over everything (`CursorMirror`, composed by the game app only with
  the flag). Movie Maker's frames hold no system cursor, so this is the only way a smoke shot can show the badge.
- **Not taken**: showing the full damage multiplier (attack/defense, skills, spells) on the cursor. The status bar already gives the
  damage range, and a fraction of everything would change from stack to stack. Also not taken: changing the damage calculator's integer
  steps to apply the fraction in one multiply, which would move pinned digests. Also not taken: a new "built today" icon prompt (the
  tinted confirm mark reads well). And not taken: keeping a silver machine in the battle timeline under the aluminium look.
- **Docs**: [presentation.md](../../docs/design/presentation.md) (hero list, town list, cursors, icon looks, paper doll),
  [combat.md](../../docs/design/combat.md) (ranged penalty), [icon-prompts.md](../../docs/content/prompts/icon-prompts.md) (war machines).

### ADR-554: The nature models: trees, shrubs, obstacles, remains, a hamlet and ground plants from the owner's packs, each for several grounds, drawn turned and sized from the tiles (owner, ADR-157, ADR-425, ADR-429, ADR-489, ADR-552, 2026-12-13)
**Status**: implemented (2026-12-13). ADR-724 supersedes the game video memory limit. ADR-561 partly supersedes the stony clutter (the catalog's stones join a ground's own). Rendering and data: the obstacles, skeletons and hamlet are new scenery rows (`scenery.csv`), so the
generator gives other maps (ADR-555); no rule, save format, map format or LAN change. Replaces the scenery's tree, forest and dead-tree
models (ADR-429) and the vegetation pieces of the ground clutter (ADR-425, ADR-441).

- **Owner**: "zip archives in this directory hold 3d glb models mostly for trees, bushes and walkable clutter … use them in the project;
  in map editor and during map generation categorise all models by terrain landscape … do not reserve single model for single terrain …
  each tree … variate each model by +/-10% size, also rotate randomly … some non tree type objects may only be suitable/built to be
  observed from one direction - rotate them +/-45 degrees … drop existing trees and ground clutter that has noticeably lower visual
  quality … update Ember March and few other maps … if something is off with 3d model quality - notify me". Then: "make large trees and
  other big objects … 15-20% bigger on average", and three more packs (creature remains, giant skeletons, a medieval hamlet).
- **Intake** (`tools/nature-models.py`, re-runnable, `--check`): 31 packs the owner generated with ChatGPT, 286 models into `models/nature/` and `models/clutter/` under
  this project's names, the packs' collision hulls left out (the map blocks by tiles), embedded pictures taken out beside the models
  (deduplicated; `ModelTextureFilesTests` checks only pictures beside a model) and given `.import`s; the light set by
  `tools/model-textures.py` (ADR-552).
- **The catalog** (`src/Core/data/scenery-models.csv`, `SceneryArt` in Core.Domain, embedded): each model's role (tree 59, dead tree 17,
  shrub 12, obstacle 126, clutter 72), the scenery row it is the model of (an obstacle's), what it may stand for elsewhere (`tree`,
  `pine`, `dead-tree`, `bush`, `undergrowth`, `accent`, `dead-accent`, `mushrooms`, `bones`, `tuft`, `flower`, `reed`, `litter`), the grounds
  it suits (two or more, refused otherwise; a row's model takes its row's), its facing (`front`: made to be seen from +Z, 22 models), a
  weight and, for a large piece, its size in tiles a metre. Drawing only: nothing a rule, the AI or a save reads.
- **New rows**: 102 one-cell obstacles of their own (kinds `outcrop`, `cactus`, `marsh`, `thicket`, `relic`) and the fallen tree
  (`deadwood`, 2 cells); 9 giant skeletons (`skeleton`) and 6 hamlet buildings (`hamlet`), their footprints the cells their collision
  outline covers two fifths of at the drawn size (2–13 cells). The 9 small remains dress the bones rows.
- **The look** (`SceneryDressing` in Core.Domain): a tree, forest, dead-tree, bush, mushroom, bones or flower row is drawn from the
  catalog, a model a blocked cell made for that cell's ground; a pine row prefers conifers, else any tree. A 7 × 7 stand picks one species
  for 55 % of its trees and another for 25 %, the rest by weight, so woods read as woods of their ground. Groups of four cells or more get
  a smaller tree where four cells meet (55 %) and shrubs (a third of the open sides) or a log or stone (a tenth) along their edge; a lone
  tree a shrub (a fifth) or a stone (a tenth) at its foot; a dead tree a snag or tangle (a fifth). Every model is sized 1 ± 0.1 and turned
  at random; a `front` model within ±45° of its piece's orientation; a model larger than a tile within ±7° of its footprint's way (end for
  end when it may face any way, any quarter when square). All of it is hashed from the tile, so nothing is saved, the editor and every
  game draw the same piece alike, and maps made before look the same.
- **Sizes** (`SceneryModels.BaseScale`): trees a tenth of a tile a metre, at most 1.9 tiles tall and 1.5 across; shrubs a third, at most
  0.95 across; obstacles half, at most their footprint; then trees, dead trees and obstacles 1.18 times that (the owner's 15–20 %), so
  crowns and edges reach a little over their tiles; skeletons 0.36 and the hamlet 0.32 tiles a metre before it; ground plants 1.6 times
  their size.
- **Ground clutter**: tufts, flowers and reeds are the catalog's plants for the tile's ground, a 16 × 16 square drawing at most three
  tuft models, two flowers and two reeds (so the ground grows in patches, and the batches stay few); litter (leaves, twigs, cones, logs,
  fungi) does not sway. Pebbles and bones keep the stony low-poly pieces (no pack has mineral clutter).
- **Materials**: obstacles, remains and buildings tint grey detail pictures and shared atlases by vertex colour, which Godot's glTF import
  leaves off; the views turn it on for every nature model's surface with colours (the packs' readmes ask to keep it). The swaying shader
  (ADR-489) now carries a model's normal map, roughness map and channel, and lets light through cut-out leaves (`backlight` 0.25).
- **Dropped**: the 21 tree, forest and dead-tree models of `models/scenery/` and their 18 pictures (low-detail cards beside the new
  trees), and 35 vegetation clutter models (vertex-coloured tufts, flowers, reeds and the like, 5–11 KB each). The rocks stay (they match).
- **Quality notes** (the owner asked to be told): the woodland obstacles are more stylised than the stone and desert ones; a few tropical
  trees are very tall or wide (kapok, meranti and rainbow eucalyptus 23–24 m, banyan and poinciana about 20 m across: they reach the
  1.9-tile cap and are drawn smaller than their neighbours look); some palms' leaf pictures have no alpha (their blades are geometry, so
  they draw right); a few collision hulls stand taller than the art (river shingle, chalk scree; unused); two packs both had a
  `clutter_wood_sorrel` (one renamed); nothing broken.
- **Built-in maps**: Ember March, Two Towns, Frostfang Pass and Four Banners got woods, stones and remains (Ember March a dragon's skull
  and a coiled wyrm on its lava), each on its own ground, closing no way (`BuiltInSceneryTests`).
- **Prompts dropped**: the prompts of the removed models (`plants.md`, the forests of `large-scenery.md`, the vegetation pieces of
  `ground-clutter.md`); the stony clutter's stay.
- **Cost**: the repository grows by about 500 MB of models and pictures in the large-file store (the light copies are the same bytes).
- **Measured** (the benchmark map, generator 28, `tools/probes.ps1`): the game 549 draw calls idle and 561 panning (the budget 573
  holds), 1,169,708 and 1,225,737 primitives (700,582 of them shadows), 706–726 MB of video memory; the idle frame's GPU time 7.9–8.5 ms
  (8.3 before). The scenery's shadows, the ground clutter and the swaying shader each cost at most 0.3 ms of it. The editor 3,198 draw
  calls, 6,426,339 primitives, 931–950 MB (2,454, 4,087,801 and 606 before): each dressed piece is several models of 4–6 k triangles,
  their full textures (the editor's default set, ADR-552). Budgets set a tenth over (`GameTimings`: 1,348,000 primitives, 800 MB;
  `EditorTimings`: 3,550 draw calls, 7,100,000 primitives, 1,045 MB). Frame rates on the test laptop came at 110, 64 or 32 fps from run
  to run with the same GPU time (presentation locked to 60 or 30 Hz; ADR-536's slow runs), so they say nothing of this change. Medium and
  Low draw the light textures (ADR-552), the clutter plants too.
- **Not taken**: one model reserved for one ground (the owner); saving each model's choice, turn and size (the tiles decide them, so old
  maps and the editor agree without a format change); the packs' collision hulls (the map blocks by tiles); generic tufts as a fallback
  (every ground with tufts, flowers or reeds has catalog plants).
- **Tests**: `SceneryArtTests` (two grounds or more and the file there; each dressed row drawn on each of its grounds; the same piece
  alike; ±10 %; ±45° for a front model; a large one along its footprint; stands; pines; the catalog's refusals), `BuiltInSceneryTests`.
  Smoke scenarios `editor-nature`, `editor-nature-remains`, `game-nature` on `tools/smoke/nature.ewmap.json`.
- **Docs**: [adventure-map.md](../../docs/design/adventure-map.md) (nature models), [presentation.md](../../docs/design/presentation.md)
  (ground clutter, a living world), [development.md](../../docs/technical/development.md) (nature models),
  [architecture.md](../../docs/technical/architecture.md) (the map views).

### ADR-563: The models simplified where their size on the map does not call for their triangles, within half a percent of their shape; the owner's frame budgets for the nature packs (owner, ADR-521, ADR-552, ADR-554, ADR-562, 2026-12-13)
**Status**: implemented (2026-12-13). ADR-722 supersedes the editor video memory limit. Rendering and tools only: no rule, save, map format or LAN change. Settles ADR-562's missed
budgets.

- **Owner**: "lets go both ways: increase budgets - Game, primitives (still / panning) to 2M; Game, draw calls while panning to 1k;
  Editor, primitives to 11M; Editor, video memory to 1.9Gb; Simplify the new packs - for both new big meshes, bring them down to be below
  10k if possible without sacrificing quality; also go through other/existing meshes - compare amount of geometry to their size on map,
  if they stand out too much then try optimising them as well, especially clutter models", then "do not treat 10k triangle limit as
  strict, if model quality goes down too much, amount of geometry can exceed 10k budget".
- **Budgets** (`GameTimings`, `EditorTimings`): the game's draw calls 573 → **1,000** and primitives 1,348,000 → **2,000,000** (its video
  memory stays 800 MB); the editor's primitives 7,100,000 → **11,000,000** and video memory 1,045 → **1,900 MB** (its draw calls stay
  3,550). They no longer sit a tenth over the benchmark map: the owner's room for more nature packs.
- **What stood out**: the 574 models' triangles against their size on the map (`scenery.csv`'s footprint, the catalog's role): obstacles
  a median 9.7 k but 140 over 10 k (set 4's one-cell pieces a median 15.3 k, the spruce bowl 32.9 k on two cells); catalog clutter a
  median 1.3 k but 42 over 2.5 k (up to 7.6 k for a piece half a tile wide); map objects up to 30 k on one tile (Pandora's box, the
  loot corpse). Trees (median 6.5 k), shrubs and the scenery rocks are in line with their size.
- **The tool** (`tools/simplify-models.py`, gltfpack 1.3 from npm): a goal by role and footprint (an obstacle 8 k on one cell, 10 k on
  two, 12 k up to four, 16 k up to nine, 20 k beyond; a dead tree 8 k, a tree 10 k, a shrub 6 k, catalog clutter 2 k, a map object 8 k),
  simplified with normals, colours and texture coordinates weighed in, never past an error of **0.5 %** of the model's size: a goal, not
  a cap. A mesh of hard edges and seams everywhere is tried again across its seams (`-sp`), except clutter. The pictures stay beside the
  model (`-tr`), the attributes plain (`-noq`). The result carries `asset.extras.simplifiedFrom`, the hash of its source: running again
  changes nothing, and `nature-models.py` takes it for its pack's own (all five pack folders check with no change).
- **How the limits were set**: each candidate rendered beside its original in a scratch Godot project, close up and orthographic. At 1 %
  the shapes held but small separate parts went (a prickly pear's spines, a turf roof's tufts, seed heads); across seams at 1 % grass
  blades folded into shards and grass tufts vanished; leaf cards (alpha cut-out, the treeline and backwater packs' crowns) came out
  coarser even within seams. Hence 0.5 % throughout, clutter never across seams, a model with a cut-out material left alone (19, 0.41 M
  triangles), and `KEPT` for two stony clutter pieces whose one-triangle grass blades shorten at any useful limit (rubble heath, pebble
  crescent). At 0.5 % the spot checks match their originals, and the smoke maps at play distance cannot be told apart.
- **Result**: 115 models simplified, 1,645,945 → 1,240,485 triangles (49 across seams): set 4's 58 obstacles 986 k → 741 k, 33
  earlier obstacles and buildings 529 k → 394 k, 22 clutter pieces 85 k → 64 k, the loot corpse and the traveller's wagon 46 k → 41 k;
  49 others stop within a tenth of their source at the limit and stay as they were (Pandora's box among them). Many keep more than 10 k,
  as the owner allowed. Their light copies made again (`model-textures.py`).
- **Measured** on generator 32's map (Eight kingdoms at 256, seed 1): the game 561 draw calls idle and 574 at the pan's peak (1,000),
  1.34 M primitives idle and 1.46 M at the peak (2 M; 1.42 M and 1.54 M before), 757 MB (800); the editor 3,341 draw calls (3,550), 8.25 M
  primitives (11 M; 8.68 M before) and 1,264 MB (1,900; 1,288 before), with the graveyard's weight at 3 (ADR-562). Godot's own levels of detail already thin the far models, so
  the saving shows most close up and in the editor. The times on this laptop vary by run (the same build idled at 83 and 56 fps; a start
  of 6.0 to 7.1 s against 7 s).
- **Docs**: [development.md](../../docs/technical/development.md) (the toolchain's gltfpack, the intake's order, the tool, the budgets'
  origin), [environment-gaps.md](../../docs/content/environment-gaps.md) (the triangle counts new models should come in at).

### ADR-565: The model tools in the repository: the packs' notes kept, catalog rows from a spec, originals kept and compared by eye; what lies outside the repository written down (owner, ADR-554, ADR-563, ADR-564, 2026-12-14)
**Status**: implemented (2026-12-14). Tools and docs only: no rule, map, save or generator change.

- **Owner**: "move stuff that can be lost by whipeout or is unavaliable on other machine but useful for progressing the solution
  further; also document them if needed - so that agent on other machine could pick it up quickly". Until now the catalog rows of each
  model set were written by a scratch generator that held every set's table and read the unzipped packs' outlines, the simplified
  models were checked in a scratch Godot project, and some working knowledge lived only in one machine's agent memory.
- **The packs' notes** (`tools/model-packs/<pack>/`, 66 packs, about 1 MB): each pack's footprint or bounds JSON, index CSV and readme,
  as supplied; `tools/nature-models.py` keeps them on every intake. The packs themselves (about 300 MB a set) stay with the owner.
- **Catalog rows from a spec** (`tools/scenery-rows.py`): one CSV line a model (kind, name, grounds, facing, scale, seat, dresses, or a
  footprint given), appended to `scenery-models.csv` and `scenery.csv` with each obstacle's footprint worked out from its pack's outline
  (the scratch generator's rule, now centred on the model's origin as the game draws it: it gives back all 247 footprints the catalog has
  from an outline); `--footprints <pack> --scale` to choose a scale. The catalog files stay the one source: the tool only appends, and
  refuses a model or row already there, a missing GLB and fewer than two grounds. The scratch generator's tables are not kept.
- **Originals kept and compared** (`tools/simplify-models.py --keep <dir>`, `tools/compare-models.py`, `tools/model-compare/`): each
  model the simplifier changes is copied first; the comparison renders each original beside its model close up, tinted by its vertex
  colours as `SceneryModels.TintByVertices` does, and makes contact sheets with the triangle counts, in `.compare/` (git ignores it).
- **Written down** ([development.md](../../docs/technical/development.md)): the toolchain's Python and Pillow; the import's churn of
  tracked `.import` files; "Outside the repository" (the packs, the tools to install, the local output folders); "Working with agents"
  (fan-out agents on Opus, merging agents' worktrees, the smoke suite's length, a LAN check in Godot, the flat grass texture), moved from
  one machine's agent memory; a pointer in `CLAUDE.md`'s commands.

### ADR-571: Landscape variants, resource sites and grass (2026-12-14)

**Status**: implemented

The landscape catalog maps named editor objects to the existing blocking footprints. The generator samples
only the base rows so art additions do not alter its weights, work counts or replay results. Existing rows
select art by the majority terrain and position, independent of the gameplay random stream. Explicitly
placed variants keep their chosen art. Geometry uses the original footprint centre and map orientation.

The six resources have working mines, abandoned mines and deposits. The obelisk uses the same source
pack. Shared 256 px PBR textures and vertex colours keep these models available at either texture setting.
Terrain-specific stone scatter stays rigid. The grass shader maps the original albedo to moss and olive
using height while retaining the owner's detail maps. The final grass colour is halfway between that
grade and the original in approximate perceptual space.

### ADR-578: Adventure guard models (2026-12-15)

**Status**: superseded by ADR-819.

Use the [guard pipeline](../../tools/guards/README.md) to turn each portrait into a textured relief mesh
for the adventure camera. Keeping the painted pose and materials preserves the identity of each upgrade.
The map uses the creature remembered by the viewer (ADR-541), with the old figure as a missing-asset fallback.
Idle motion runs on batched meshes with a phase per tile. The inferred back shares the front painting,
so these models are specific to the limited adventure camera and do not replace battle figures.

### ADR-579: Shared scenery geometry (2026-12-15)

**Status**: implemented

The terrain comparison found repeated shapes across biomes. Keep named editor choices, saved identifiers and occupied
cells stable while sharing the mesh. Use the [asset pipeline](../../docs/technical/development.md) to generate surface
finishes. Allow only transformations compatible with the footprint. A wall repeats a single section at the blocked
cells, including diagonals. Count catalog choices separately from physical model files when assessing coverage.

### ADR-584: Shared deadwood finish (2026-12-17)

**Status**: implemented

Use the imported material name as a finish key for geometry-only nature meshes. The three pilot trees have
compatible wrapped grain, vertex shading and identical PBR parameters. One geometry file can therefore serve
both tiers of ADR-552. Bind the tier's shared resource on a mesh copy to prevent one view recolouring another.
Keep the charred oak's distinct finish and keep the original intake path for other models. The
[pilot](../../docs/papers/master-material-library-plan.md#2-prove-the-binding-path-with-deadwood) preserved
the fixtures' draw counts and cut exported bytes. Broader adoption still requires per-family review.

### ADR-585: Ordered material bindings (2026-12-17)

**Status**: implemented

The name of an imported surface alone cannot express a variant that uses another finish on the same
geometry. Extend ADR-584 by resolving an ordered slot list through the selected art ID. Two Core tables
drive intake, prefetch, binding and checks. Each converted static model has one mesh part and one GLB
across both texture sizes. Copy the part before binding and reuse the result only for the same source,
ordered finish IDs, size and wind. Keep the paired layout elsewhere.

Publish the tables, converted files and tier resources together after validation. A broken declared slot
or missing tier fails instead of substituting an imported material or a full texture. The
[workflow](../../docs/technical/development.md#deadwood-finish) includes recovery and export checks.

### ADR-586: Environment finish recipes (2026-12-17)

**Status**: implemented

The [five paired trials](../../docs/papers/material-waves.md) share the ADR-585 binding path.
The recipe defines how to interpret the surface, including vertex tint, sidedness, leaf cutout,
optional detail maps and normal strength. Overrides keep the source recipe. Preserve distinct maps
where the grain, atlas or species differs. Reuse the wind shader and bind the selected tier before
creating its swaying copy. No new runtime passes or random choices.

Apply the reviewed colour adjustments to the original vertex data during conversion. Only the two
approved broadleaf crowns use the six-vertex card taper. Reject incompatible source layouts. Keep
the footprint, branch anchors and authored outer bounds. Only retire identical light pairs as part
of the backed-up first conversion. Retain dedicated paths for landmarks and special effects.

### ADR-587: Modeled pickups (2026-12-17)

**Status**: implemented. Artifact presentation extended by ADR-592.

The shared glow and violet diamond competed with the objects themselves. Sixteen meshes
carry their identity through silhouettes and materials. Chests show their contents, Pandora stays
sealed, and only artifacts float with a tier rim and glints. The three artifact shapes represent
tiers until the map can identify individual items from player knowledge. Keep modeled fronts visible.
Enlarge the wagon 50%, gold 30%, and crates and Pandora 20% after fitting to the tile. The visit
cell stays fixed. Omit captions on Pandora and the fallen adventurer while retaining inspection names.

### ADR-588: Scenery variation and shadow range (2026-12-17)

**Status**: implemented

The [camera trials](../../docs/papers/material-range.md) identified submissions from broad region
bounds and repeated shadow passes as the largest avoidable costs. Keep the 32-tile batch keys.
Fit a scenery batch to its live parts on upload, including the maximum wind displacement.
Use the same placement hash as ADR-554 with an independent sample for woody plant brightness.
The existing colour floats carry it to vertex-tinted surfaces. All parts retain their authored alpha.

On the strategy camera, fit the four sun cascades to zoom within the ADR-530 quality cap.
Leave the two-cascade preset, editor light, imported mesh LODs and caster silhouettes alone.
The grove trials did not justify extra meshes, impostors, a new instance channel or smaller batches.

### ADR-592: Named artifact models and shared rarity colours (2026-12-17)

**Status**: implemented

The player can inspect a visible pickup's identity. Carry that identity in its last observed
`ObjectLook` (ADR-541) so fog and network views can select the same mesh without looking up a live
object. An unresolved pickup or missing model retains its tier mesh. The first three neck pieces
use relief meshes with their coloured inventory art. Their hovering motion runs on the GPU.

The inventory and map share the same rarity palette (ADR-407), including high contrast and the
green set-piece override. Colour the edge and glints, leaving the ground clear.

### ADR-593: Production deadwood and sun coverage (2026-12-17)

**Status**: partly superseded by ADR-860 for wide play views

Use the ADR-585 wood recipe for six further dead trees. Keep separate albedos when their colour
helps identify the tree and share the complete winter elm finish with windthrow. Check actual
UV area on the indexed mesh as well as accessor bounds. A valid range alone can hide a line of
collinear coordinates. Keep wind on a declared conifer override without modifying its shared finish.

The [production comparison](../../docs/papers/material-closeout.md) found a dense view above
the primitive budget at the ADR-588 trial range. Set the four-cascade distance to twice the
camera focus distance, bounded by 24 m and the quality cap. Retain the two-cascade and editor
lights and the existing game budgets.

### ADR-594: Mirrored scenery (2026-12-17)

**Status**: implemented

A reflection reverses triangle winding. Godot chooses the front face for a whole MultiMesh, so a
reflected instance can show its interior or shade the visible side as a back face. Use the determinant
of the final part transform to select a cached copy with reversed triangle indices for each surface,
LOD and shadow mesh. The batch key already distinguishes meshes. This keeps placement, materials,
vertex data and the shared source mesh intact even when two reflections cancel.

### ADR-601 Reuse prepared ground plants (2026-12-17)

**Implemented.** Revealing scenery could reopen a plant already loaded for ground clutter and hit
an uninitialized Godot handle when reading its material. Let the process-wide ground catalog publish
its prepared plant meshes. Skip duplicate prefetches and reuse a model only when the resolved file
and wind strength match. Distinct full-size files still load separately. Retain the prepared model
without extending the lifetime of the packed scene or its temporary nodes.

### ADR-603: Compact mine architecture (2026-12-17)
**Status**: implemented (owner, ADR-599)

The owner's six workshop references use timber and masonry structures built around the extraction process.
Group equipment, stock and the structure into a single compact 3×2 yard. Retain the separate, walkable south
entrance. The mill race, adit, shaft headframe, stepped crystal face, retort house and sulfur kiln give the six
sites their silhouettes. Broken roofs and boarded openings identify abandoned sites. Exposed seams and timber
stockpiles mark deposits. All three states use weathered stone and timber with baked sky exposure.

Allow the full rear roofline. Place the flag above the highest point of the fitted mine and extend its mast to
the ground, including on compact older maps. Each site keeps the existing shared 256 px quarry maps and stays
within 10,000 triangles. A buried footing lets the low stock stay visible over the map's cosmetic relief.
The GLBs are original geometry built by `tools/mine-models.py`.

Share material recipes between the pickup and site generators. On a mixed mesh the runtime binds the pickup
shaders by surface name, regardless of surface order. Only resource fragments carry these names. Test all three
states of each resource against the materials in the corresponding loose pile.

### ADR-604: Snow on nature models (2026-12-17)
**Status**: implemented

The same species can grow on both sides of a snow line. Derive cover from the ground while dressing
each piece so existing maps and editor previews share the result. Cache a winter copy after resolving
shared geometry and finishes. Preserve wind, leaf cutouts and the dry material for other tiles.

Use the local conifer pool on snow and remove the orange autumn larch from that pool. Give treeline
stands the same weight on snow as on tundra. This changes seeded placement, so generator v38 has new
map pins. No snow state is saved.

### ADR-605: Object surroundings on the drawn map (2026-12-17)
**Status**: implemented

Ground wear must follow object memory and editor layers. Resolve the marks from the drawn footprint
index after changes settle, preserving a resource entrance underneath a guard. Filter one RGBA sample
per tile in the terrain shader so the material conforms to the same slopes and cuts as the terrain.

Use the placed model transform for hamlet details and the existing regional instance batches for
their meshes. Neighbouring terrain, roads, rivers and known objects can change the available space.
Keep this work in the map view so it needs no map migration, gameplay randomness or additional blockers.

### ADR-606: Snow on fixed map objects (2026-12-17)
**Status**: implemented

Use the visible object's oriented footprint to decide cover. Exclude outside entrances from the vote so
a road at the gate cannot change the whole roof. Keep disappearing loot, boxes, artifacts, resource
piles and guards clear. Permanent loot sites such as tombs follow the ground.

Reuse the cached snow finish for imported structures. Leave distinctive mineral surfaces exposed.
Batch the procedural pieces of towns and other sites separately by finish, preserving the slope of
scaled roofs, the colours of steep sides and the visibility of banners. This is a presentation choice
for the game and editor, with no change to generation, saved objects or simulation.

### ADR-607: Dry-land sawmill (2026-12-17)
**Status**: implemented (owner, refines ADR-603)

The sawmill can stand far from water. Use the owner's eighth design with a covered frame saw at the
left, a drying rack in the middle and a short log ramp at the right. Keep all three within the yard.
The abandoned mill has a jammed sash, stripped racks and a broken ramp.

The working model groups the moving sash and loose shavings on one surface. Its shader offsets the
stroke by site and scatters the shavings on every fourth downstroke. This keeps the ordinary map
batches, needs no update loop per mill and leaves the abandoned building and timber deposit still.

### ADR-608: Resource visibility and site angles (2026-12-18)
**Status**: implemented (owner, refines ADR-603)

Use the site's tile to choose a 15 degree turn in either direction. A change of state keeps the same
perspective. Fit the yard in plan before turning it so roofs keep their height and the outside approach
stays clear. This is purely visual and consumes no simulation randomness.

Aim for about half again as much visible product from the adventure camera. Expose ore along the upper
ledges, load the carts and crates, enlarge the flasks and keep the timber stacks outside the shed.
Broken structures keep some recognisable stock. The timber deposit already fills most of its silhouette,
so increase the number of logs there. Gold seams and loose coins share a polished finish with a dark
horizon and bright sky reflections.

### ADR-611: Mine motion and smoke visibility (2026-12-18)
**Status**: implemented (owner, extends ADR-603 and ADR-607)

Use the working equipment to identify an active mine. The iron cart, gold hoist and crystal derrick
each carry their own load. Mercury works smoke and sulfur kilns burn. In ruins only loose ropes,
falling debris and exposed minerals move. Veins show mineral reflections or sulfur vapor.

Keep a single instanced mesh per site. The second UV set marks moving parts, loads and local effects.
Shaders share motion by site position and time without advancing gameplay or adding update loops.
Draw airborne effects before the fog pass. Use the level's fog texture at the source, the drifting puff
and the ground behind it so neither a remembered chimney nor an overlapping plume shows through fog.
Town smoke follows the same rule.

### ADR-615: Resource pile animation and pickup light (2026-12-18)
**Status**: implemented (owner, extends ADR-587 and ADR-611)

Loose gold, ore, crystals and mercury share the moving reflections of the material at its mine.
A sulfur heap releases a small trace of vapor. Wind lifts a few grains of sawdust from a lumber pile.
Each pile stays in place and the tile offsets the timing. Loose lumber and its sawdust use 80% scale.
Keep the standard pile light radius. Timber deposits and sawmills keep their original size.
In an open treasure chest, separate the coins and jewels from the hardware and spilled coins.
Use the gold pile's moving reflection on the coins inside and brief highlights on the coloured facets.

Give ordinary pickups a subdued light behind the silhouette in the resource colour or warm amber.
Reserve the stronger glow, rarity colours and floating sparkles for artifacts. Use the same rule
as the game for which loot disappears. A permanent site must still look like a landmark after a visit.
The level batches the effects with the remembered objects, masks them with fog and removes them
when the hero reaches the pickup.

### ADR-618: Working hamlets (2026-12-18)
**Status**: implemented (owner, extends ADR-605 and ADR-611).

Convey daily activity with mechanisms, smoke and cloth. No additional inhabitants or animals.
Turn the existing mill geometry about its own axles and shorten the sail radius to clear the
ground for the whole revolution. Use the same explored bank check for the wheel and channel
so the wheel stays still at a dry or hidden bank. Place chimney plumes at the transformed model
caps and use the level's smoke mask. Keep cloth pinned to the rack and let the loose edge catch
the wind. Yard batches and shader time carry the motion without simulation state or per-site updates.

### ADR-627: Adventure buildings and faction towns (2026-12-18)
**Status**: implemented. Extends ADR-284, ADR-437 and ADR-603.

The eight town exteriors use the owner's [faction paintings](../../docs/content/faction-art.md).
At travel zoom, vary the perimeter as well as the skyline. Keep the entrance, free corners and
ownership flag readable when the town sits on rolling ground.

Build the sites offline with the mine workshop's scale and four shared textures. One mesh per
definition keeps the game and editor on the same art path. Use named material slots for the moving
parts and luminous glass so winter cover can settle on the structure independently. Preserve the
map orientation even for a symmetric passage. Check entrances after fitting the mesh, since an
off-centre spire or lock can shift the whole building. Vary the visible angle by tile, up to 15 degrees
either way. Offset the recessed gate back towards the centre of its lane and reduce the turn for towns.
Apply the fitted transform to the flagpole and chimney anchors too. Movement and saved maps stay unchanged.

### ADR-628: Bounded scenery loading (2026-12-18)
**Status**: implemented. Extends ADR-531 and ADR-572.

On the dense two-level map, opening the editor repeatedly stalled when hundreds of model and
material requests were in flight. Serial loading opened the map but took over nine seconds.
Submit scenes and finishes in groups of up to twelve, collect each group before requesting the
next and hand the loaded resources to the existing model cache on first use. Check both the
initial load and viewer switches when changing this limit.

### ADR-635: Regional buildings and landscapes (2026-12-18)
**Status**: implemented, partly superseded by ADR-804. Extends ADR-541, ADR-605 and ADR-627.

The owner wants the factions recognisable beyond their town walls. Carry the paintings' masonry,
roof lines and landmarks into original meshes. Keep the signs of each service and the approach
consistent across factions. Resolve recruit dwellings from their remembered creature's town.
For inns and markets, measure from entrance to known town gate on the same level. Twelve tiles
keeps a town and its immediate surroundings together while leaving distant sites to local builders.
Break equal distances by gate row, column and object id. Ignore random town placeholders and flags.
Re-evaluate affected sites on gate changes and viewer switches. Keep the generic mesh as fallback.

Use broad exposure patterns for regional variations in the existing terrain shader. Blend each
terrain's material before combining neighbours and carry local soil into the yard and path masks.
This keeps the map format, simulation, visibility rules and tile footprints unchanged.

### ADR-639: Site lighting and motion (2026-12-18)

The owner wants local illumination and more signs of activity without introducing any inhabitants.
Keep the [effects](../../docs/design/presentation.md#adventure-map-readability) attached to the viewer's
drawn model, including its regional variant or fallback. Reuse its transform and release all its slots
when the site leaves the view. Sample the level's fog at the source and on the receiving surface.

Use one shared mesh per level for light pools and moving flecks, instanced by region (ADR-529).
Reconstruct the receiving surface from opaque depth. The result follows relief and the angle of walls
without a light node or shadow map at every site. This approximates nearby light and casts no new shadows.
Keep movement in shaders, sharing the mill's axle phase and the meadow's gusts. Lava uses a coarser
sample of its own emissive texture to light the margins of its cracks. No simulation or map data changes.

### ADR-661: Regional finishes and generated settlements (2026-12-19)
**Status**: implemented. Extends ADR-606 and ADR-637.

Apply one cached finish per model and climate. The blocked footprint decides by strict majority,
so a road at the entrance cannot change a roof. Preserve ownership colours, pickups and dynamic
materials. Fine growth and deposits are surface shading and add no geometry.

Use the built-in editor stamps as relative scenery layouts around existing strategic sites and
occasional road tiles. Embed the same authored files in Generation to keep Data's dependency
one-way. Keep stamps out of the economy and never import their terrain or paths. Charge groups
to the existing fill target before regular scatter and let the existing symmetry pass copy them.
Generator v40 changes seeded obstacle layouts, so refresh the generated map digests and both AI
work baselines (ADR-174, ADR-521). Existing maps retain their stored objects.

### ADR-664: Boulder geometry and shadow casting (2026-12-19)
**Status**: implemented. Extends ADR-651 and ADR-658.

Replace only the large boulder source and its two reduced levels. Protect the UV boundaries,
ground contact and outermost vertices. Give the rock finish its own baked normal so the huge
crag can keep the original shading. Accept a small overage on the travel target to preserve
the outline. Keep the historical survey and first checkpoint fixed.

Keep the visible batch casting its own shadow. A separate caster sharing the same instance
buffer cuts shadow triangles, but affects little of the full pass and changes contact shading.
Keep the [paired experiment](../../docs/papers/geometry-rock-2026-12-19.md) in the measurement
tools for evaluating future candidates.

### ADR-738: Shared guard geometry and fishing settlements (2026-12-21)
**Status**: implemented. Extends ADR-552 and ADR-631.

Godot packages two imported scenes when identical guard meshes live under two paths. Keep one
geometry source and bind [world paint](../../docs/technical/development.md#guard-paint) per view.
Keep the UI import separate for its different filtering. Use the existing [landscape stamps](../../docs/design/tools.md#editor-stamps)
for arrangements whose parts already have independent footprints. A pair of fishing settlements
tests this approach without new meshes or changes to shipped scenarios. See the [measurements](../../docs/papers/asset-reuse-plan.md#first-results).

### ADR-740: Shared nature geometry and model parts (2026-12-21)
**Status**: implemented. Extends ADR-552 and ADR-738.

Nature models use several surfaces and image channels. Keep one authored GLB and record the
channels at import so the viewer can load just the selected [texture set](../../docs/technical/development.md#nature-texture-tiers).
Preserve the reviewed originals and the finish catalog. Assemble recurring site and fishing parts
before export. This keeps the existing shading, fog and placement boundaries. In the
[shore comparison](../../docs/papers/asset-reuse-production.md#rendering-the-baskets), separate
baskets required more visible and shadow draws with no consistent timing advantage.

### ADR-742: Shared foliage and lava textures (2026-12-21)
**Status**: implemented. Extends ADR-740.

Compare source pixels, import settings and the reduced image independently for each
[texture tier](../../docs/technical/development.md#nature-texture-tiers). Two leaf materials
can share full colour but need different light cutouts. Two normal maps can match only after
reduction. Record those choices explicitly during import. A shared albedo also cannot determine
emission. Select the crack mask per variant and include it in the runtime finish cache key.

### ADR-743: Shared workshop finishes (2026-12-21)
**Status**: implemented. Extends ADR-740.

The site and mine workshops use the same quarry images but different normal strengths. Keep
each projection and its shading in the mesh. Generate [structural materials and import bindings](../../docs/technical/development.md#shared-object-finishes)
from the workshop recipes so compatible surfaces share a Godot resource without splitting
objects or changing their runtime shader selection. Keep the two relief strengths separate,
along with animated parts, products and effects. Verify the bindings on imported meshes.

### ADR-744: One portrait source for guard paint (2026-12-21)
**Status**: implemented. Extends ADR-738.

Generate [both world paint tiers](../../docs/technical/development.md#guard-paint) from the
catalog creature’s UI portrait. A paint edit can then refresh both tiers independently of depth
and geometry work. Keep generated world images in the repository so builds and imports work
without the art tools. The three Godot imports have distinct compression and mip requirements.
Preserve their paths and UIDs when refreshing paint.

### ADR-751: Industrial buildings follow known town gates (2026-12-22)

**Status**: implemented. Extends ADR-635 and ADR-743.

Carry the [regional building style](../../docs/design/presentation/art-direction.md) into ore
galleries and sawmills. A working site and its abandoned counterpart share the district roofline
to keep reopening and capture legible. Reuse the gate lookup for the current viewer so that art
cannot disclose a town under fog. Keep neutral models as fallbacks. Assemble the same canopy
over a smaller workbench for authored scenery, without an approach or ownership marker.

### ADR-799: Solid map artifacts with inventory paint (2026-12-27)

**Status**: implemented. Extends ADR-592 and ADR-752.

Build scrolls, rings, orbs and weapons from shaped parts where the camera can see
through a loop, around a cutting edge or underneath a fitting. Sampling the icon
silhouette densely on both sides spent most of the triangles inside the outline
and gave a poor view when turned. Keep the existing named mesh and single paint
binding so inspection, rarity, animation and remembered identity work as before.

Use the [artifact workshop](../../docs/technical/asset-pipeline.md#named-artifacts)
to regenerate the assemblies. Keep two screened reductions and compare the
[camera views](../../docs/papers/artifact-depth/README.md) with the inventory art.

### ADR-804: Common roadside services and ten town exteriors (2026-12-28)

**Status**: implemented. Partly supersedes ADR-635 for inns and markets.

The owner wants travellers to recognise a service anywhere and towns to carry more of the
identity in the faction paintings. Use one tavern and one marketplace across the adventure
map, editor and siege streets. Keep regional ore mines and sawmills (ADR-751), recruit
dwellings and the existing rules for visibility, entrances and ownership.

Give each town its own skyline, courtyard and focal landmark. Fit the ten exteriors to
the same recessed gate and free corners. Check Conflux and Dragon Utopia as art assets
without registering playable towns. See the [workshop](../../docs/technical/asset-pipeline.md#roadside-services-and-town-exteriors).

### ADR-807: Start town screen models with space for two more unique buildings (2026-12-28)

**Status**: implemented. The source triangle budget per town is superseded by ADR-828.

Give each playable town a distinct hall, fort and landmark based on its key painting.
Keep the hall and fort separate so the skyline works before fortification and the player
can build and select each independently. Reserve two sites in every [layout](../../docs/technical/content-authoring.md#town-layouts)
without adding choices to the game. Use a [two million triangle ceiling](../../docs/technical/geometry.md#town-screen-models)
for each town's source building models, including room for both future buildings. This leaves
the per-model limits, frame budget and adventure exteriors intact. Judge the art in the
[town camera](../../docs/papers/town-models/README.md) as well as in isolation.

### ADR-808: Model every town building level and join the streets to the painted skyline (2026-12-28)

**Status**: implemented, superseded in part by ADR-809

Give every building and creature line its own [model for each level](../../docs/technical/content-authoring.md#town-layouts)
so a purchase changes what the player sees, including on the two alternative dwelling lines.
Use the faction paintings for silhouettes, materials and light. Reuse smaller houses and
settlements from the scenery catalogue around the plots, dress the ramparts and connect
the keep to the street. Let the painted distance show through behind the working buildings.
Test both dwelling choices in play and [compare levels](../../docs/papers/town-models/README.md)
at a consistent scale. Keep ADR-807's limits and sites.

### ADR-809: Open the edges of every town screen to the landscape (2026-12-28)

**Status**: implemented

Supersedes the outer wall treatment in ADR-301 and ADR-808. The second fortification
line covered much of the landscape and competed with the keep for attention. Keep
the [town screen](../../docs/design/presentation/towns.md#town-screen) open to the
surrounding scenery at all stages. Show fort upgrades on their own plot and build
siege geometry only on the battlefield. Preserve all combat rules.

### ADR-810: Ground adventure sites and wear their approaches (2026-12-28)

**Status**: implemented

Extend the [local terrain treatment](../../docs/design/presentation/adventure-map.md#adventure-map-readability)
to adventure interactables except creature dwellings. Dry terrain can sit at sea level, so use
the drawn footprints and known entrances to distinguish site wear from the older yards.
Reuse the relief and deposit samples, road curves and batched ground cover. Keep marks for
loose items small and tied to the viewer's memory. This preserves recognisable treasures
and lets gates, guards and the surrounding terrain determine where an approach can appear.
Footprints, travel rules and authored maps stay unchanged.

### ADR-811: Scale hamlet scenery against the tree canopy (2026-12-28)

**Status**: implemented

Domestic roofs crowded out mature trees and hid nearby props. Use the
[reviewed scale and clearance](../../docs/technical/asset-pipeline.md#hamlet-scale) for the 26
selected scenery pieces. Recalculate blocked cells from source outlines so a smaller roof does
not leave an invisible yard. Keep the six enlarged workshops inside their existing yards by
limiting their turn and size variation. The fourteen changed masks affect seeded placement,
so identify generated maps with version 44. Existing map files retain their anchors and orientations.

### ADR-812: Fit living trees and rural scenery against towns (2026-12-28)

**Status**: implemented

Use town walls as a second reference for [rural scale](../../docs/technical/asset-pipeline.md#hamlet-scale).
Apply the eleven selected fits and increase living tree dimensions uniformly by 10% after fitting.
Keep the bases inside their cells and let crowns project over the edges. Six smaller masks change
placement eligibility, so use generator version 45. Preserve early access on The Crownlands by
shifting two anchors inside their former yards. See the [map review](../../docs/papers/scenery-generation-review/README.md).

### ADR-817: Shape each town around its terrain and turn buildings towards their streets (2026-12-28)

**Status**: partly superseded by ADR-826 for the opening camera

A repeated plot grid and straight-on shop fronts made different towns hard to tell apart.
Give every faction its own [camera, skyline and street plan](../../docs/technical/content-authoring.md#town-layouts).
Fit the keep and its approach to the terrain as a unit. Group other buildings around paths,
turn their entrances towards the street and use the sides of the frame. Give buildings with
the same function different proportions, rooflines and construction in each faction.
Compare the [game views](../../docs/papers/town-models/README.md) with the key paintings.
Keep the open edges, two spare sites, building rules and frame limits of ADR-807 through ADR-809.

### ADR-863: Recruit-specific adventure dwellings and adjacent visits (2026-12-30)

**Status**: implemented

A faction lodge cannot distinguish the troops on offer. Show the base creature remembered by
the viewer, independent of nearby towns and ownership. Reuse the silhouette of the first town
building where one exists. Give independents and non-playable factions their own recognisable
lairs. Keep the faction and neutral fallback lodges for custom content (ADR-635).

Use the [adjacent gate](../../docs/design/adventure-map.md#creature-dwellings) of ADR-803 so a
hero remains visible outside and a working yard, stair or platform can fill the front cell.
The first two tiers need only four cells. Resolve size from the recruit, keeping the top left
and gate fixed, and check space before expanding a site in the editor. Generator 48 uses
the resolved shape. Older command records retain the layout on which their paths were chosen
(ADR-213). See the [site workshop](../../docs/technical/asset-pipeline.md#roadside-services-and-town-exteriors).
