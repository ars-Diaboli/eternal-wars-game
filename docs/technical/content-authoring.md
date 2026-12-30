# Content authoring

[Guide index](development.md)

## Content tables
Every table in `src/Core/data` (ADR-071) is a CSV with columns matched by header name (Excel's semicolon CSV works;
extra columns such as `notes` are ignored). Ids are referenced by maps, saves and code: rename with care. Apps,
tests and the default catalog use the copy embedded at build time; to try an edit without rebuilding, pass the
matching `--creatures=`-style flag (apps) or `--creatures path.csv` (sim). `DataTableSchemaTests` checks every table's
columns, ids and references; other tests check balance rules (e.g. nine upgradeable lines per town, tiers getting
stronger, no copy-pasted stat lines).

### Text tables
Every line the game's and the editor's screens write themselves (ADR-496, ADR-756) is in `src/Core/data/text/<language>.csv`, one table
per language, embedded at build time: columns `key` and `other`, plus `zero`, `one`, `two`, `few`, `many` where the language's plural
needs them; `#` rows are comments. A key is lower-case words joined by dots (`menu.new-game`), and a line's arguments are written `{name}`
(`{{` for a brace); every language keeps English's arguments. A sentence stays whole in one line, and a line with a form for `one` says
`{count}` in `other`. What the player reads, here and in the notes of artifacts, sets and spells, holds no note for developers, such as a
decision's number or a class name.

| In code | For |
|---|---|
| `Texts.Key("…")` | A control's text, tooltip or placeholder without arguments: the key and nothing else. Godot's translation shows it and redraws it when the language changes |
| `Texts.Line("…", ("name", value))`, `Texts.Plural("…", count, …)` | A finished line, made where it is shown. Never keep one in a static field or in the game's state |
| `button.WithLabel(() => …)`, `node.Rewritten(n => …)` | A text of more than one key ("Wait [W]") on a control that stays while screens come and go: written again when the language changes |
| `scheduler.OnLanguage()`, `node.WhenLanguageChanges(…)` | A view that is never opened anew (the map's and the battle's HUD, the game menu) and holds finished lines: it refreshes when the language changes. A window does without, its lines change when it is next opened |
| `Texts.Shown(text)` | A text joined with more, drawn or measured by the view itself, or read back from a control: the line of a key, a name or text of the [shipped content](#languages) in the language's words, any other text as it is |
| `Texts.Number(count)`, `Texts.Number(value, "0.#")` | A large number on its own, or one with decimals, as the language writes them |
| `Texts.Labelled(label, text)` | A label with its value ("Gold: 500"), its colon as the language writes it |
| `Texts.Order` | The order of a list the player reads by name; rules and files order by id |
| `KeyedLine.Of("…", …)`, `KeyedLine.Plural("…", count, …)` | What a rule says (a refusal, how a game ended) or a LAN host sends. The screen asks for its `Text` |

Give an enum's value as the argument itself: its name is the row `name.<type>.<value>` (`name.terrain-type.forest-floor`), and the table
names all of an enum's values or none. `NameInSentence` gives the name as it stands inside a sentence ("gold"). A date, a tile and the id
of a player, hero or map object are given as they are too: each has its row. So is a creature's, building's or artifact's name: the line
writes it in the language's words. `EnumNames.InSentence(name)`, or `KeyedLine.NameInSentence(name)` in a rule, gives such a name inside a
sentence ("naga bank").

In English only: the names of saves and of heroes a map's author wrote, the command log, the editor's help pages, the engine's names of keys
and its file dialog, what is wrong with a file or with an event's JSON, the description of a generated map, and what only developers read. `UiSourceScanTests` lists the files that hold such English, each with its reason. A game's name in the list
of LAN games comes in its host's language, for every version of the game reads that answer. The state digest writes the rewards an
event's message shows in English, so new words in those rows need a digest version of their own (`DecisionDigestTests` holds the words).

`LocalisationTests` checks that every key the code names is in `en.csv`, that every table's arguments match and that no text holds a note for
developers; `--language=pseudo` (or the `game-pseudo` smoke scenario) shows which lines are keyed. To try an edit without rebuilding, pass
`--texts=<folder>`.

### Languages
The game comes in English, French, German, Italian, Russian and Spanish (ADR-773). A language is two files:

| File | Holds |
|---|---|
| `src/Core/data/text/<language>.csv` | The [lines of the screens](#text-tables) by key, `language.name` in its own words among them |
| `src/Core/data/text/content/<language>.csv` | The names, descriptions and stories of the shipped content by their English wording (columns `english`, `text`): creatures, buildings, spells, artifacts, heroes, map objects, rumours, riddles, the shipped maps, campaigns, templates and landscape stamps |

The content itself, saves, the command log and what a LAN host sends stay English; the words are looked up where a text is shown. A control
that shows a name alone needs nothing, for the engine looks it up too. `Texts.Shown` is for every other place in the table above. A rule
never reads a shown name, and a list that is searched looks in `Texts.Shown`.

- **After adding or rewording** a line, a name or a story: `dotnet run --file tools/texts.cs` says what each language lacks and which rows
  no longer match anything, and `-- --missing <language>` writes the missing rows, ready to fill in. A reworded name, description or story
  needs its new English in the `english` column of all five files. What a language lacks is shown in English. `TranslationTests` allows 2 % of it.
- **A text the game fills in** (a scroll's name, a generated quest) is a row with `{arguments}`, listed in `FilledTexts`. It recognises the
  finished text and translates the names in it. The row needs words of its own, and a text over 400 characters is never matched against one.
- **One wording, one translation**: two things of the same English name share their row. Give one of them another name when a language needs
  two words.
- **Letters**: the tests check that the game's faces have every letter used. The headings' faces lack Cyrillic, which the body's bold writes instead.
- **A new language** is two new files; it appears in the settings by itself. Add it to `TranslationTests`, and its plural rule to
  `PluralRules` when it is new.

### Editing creature stats
`creatures.csv` (ADR-044), one row per creature.

| Column | Meaning |
|---|---|
| `id` | `town.kebab-name` |
| `name`, `town`, `tier` | display name; town id (empty for neutrals); tier 1–5 |
| `size` | `Small` (2×2 cells), `Medium` (3×3), `Large` (4×4) |
| `upgrade` | id of the upgraded form (same town and tier) |
| `attack`, `defense`, `min_damage`, `max_damage`, `health` | per creature |
| `speed`, `map_speed`, `initiative` | battle cells per turn; HoMM3-scale adventure speed; turn order |
| `shots` | ammunition; empty or 0 = melee |
| `morale`, `luck` | −5…+5, empty = 0; the hero's are added in battle |
| `fight_value` | how dangerous one creature is (ADR-187), read by the battle AI and wherever army strength is weighed; empty = derived from the stats (`DerivedFightValue`) |
| `growth`, `gold`, `resources` | weekly growth, a whole number or one and a half (`2.5`: one more in the even weeks, ADR-509); gold cost; other costs like `mercury 1` |
| `tags` | words separated by `;` (`human; holy`) |
| `capabilities` | up to five, `;`-separated: `Flying`, `PackHunter 20`, `SpellImmunity mind`, `Caster chaos.fireball 1` (a spell table id, or `rebirth`), … (`CapabilityKind`) |

### Creature worth
`sim worth` measures what ADR-507's rules ([towns-and-economy.md](../design/towns-and-economy.md#creature-worth)) are about: for each line
of the playable towns, how many of the base and of the upgrade win half their fights against one creature of each yardstick (Radiant
Spirit, Behemoth, Colossus by default), fought to the end by `StackDuel` (Core.Domain/Battles: bare sides, no retreat, the battle AI on
grass, a seed per fight, each side attacking in half), as the geometric mean over the yardsticks. A smaller count is a stronger creature;
"/grow" divides it by the weekly growth (equal for lines of equal weekly worth), "×base" is the upgrade's worth over its base, and the
summary gives each tier's median line (shooters left out) and its worth over the tier below (the mark is 2.5, tier 4 the anchor). With
`--creatures` it measures an edited table. To retune a creature, scale its health and damage together (worth goes with √(health ×
damage)), measure again, and move its `fight_value` by the same worth ratio; an upgrade never goes below its base's stats. Tier 5 is the
yardstick, so its row says nothing. The four tiers take about a minute.

### Editing artifacts
`artifacts.csv` (ADR-061) and `artifact_sets.csv` (`id, name, effects, notes`; a set needs two or more pieces).

| Column | Meaning |
|---|---|
| `id`, `name` | kebab-case id, display name |
| `slot` | `Head`, `Neck`, `Cloak`, `Body`, `Weapon`, `Shield`, `Ring` (two fit), `Boots`, `Misc` (three fit) |
| `tier` | `Minor`, `Major`, `Relic`: what a map pickup of that tier can roll |
| `set` | id in `artifact_sets.csv`, or empty |
| `effects` | `;`-separated, e.g. `attack 2`, `income gold 100`, `skill machines.ballistics 1`, `spells 1-2`; the words and units are `ArtifactEffect`'s table and `ArtifactEffectKind`'s doc comments (`Artifacts/ArtifactTypes.cs`); negatives work |
| `notes` | effects the game cannot apply yet are marked "Not yet" |
| `pieces` | for an **assembled relic** (ADR-121): `;`-separated ordinary artifacts (two or more, each in one relic only); the relic's `slot` is its first piece's and blocks the others' slots; relics never drop, only pieces |

Pickups `artifact.minor` / `.major` / `.relic` roll at game start; the editor can fix one (`SetArtifactPickup`).

### Editing town buildings
`buildings.csv` (ADR-046, ADR-050), one row per building level.

| Column | Meaning |
|---|---|
| `id`, `level`, `name` | building id (`town-hall`, `fort`, …); level 1, 2, … without gaps; display name |
| `town` | empty: shared by every town. A town type: that town's rows replace all shared levels of the building, or add a town-only building (ADR-074); level `0` removes the shared building from that town (ADR-112) |
| `gold`, `resources` | cost (`lumber 5; ore 5`) |
| `requires` | `blacksmith 1; fort 2`; `dwelling-3 1` is met by any tier-3 dwelling |
| `income` | daily while this is the highest level built: `gold 500` |
| `growth` | flat weekly bonus for every dwelling of a tier: `dwelling-1 5` (ADR-112) |
| `kind` | the town screen Hall's column: `core`, `military`, `magic`, `dwelling` or `unique` (empty: unique); the first level's counts (ADR-296) |

`dwelling-1` … `dwelling-5` price the dwellings of a tier (level 1 builds, 2 upgrades) for every line of that tier; the
lines come from the creature table. The 7-of-9 rule (ADR-030) is in code.

`rumours.csv` (ADR-296) holds the taverns' rumours for maps without their own: `id, text, notes`, one line each. A text may name
`{strongest}`, `{richest}`, `{mosttowns}` with `{towns}`, and `{treasure}` with `{where}`; the game fills them, and does not tell a line
naming something it has not got.

### Town layouts
The town screen's 3D scene (ADR-297) reads one Godot scene per town type: `scenes/towns/<town>.tscn` in `EternalWars.Godot.Assets`
(`res://shared/scenes/towns/`), its root a `Node3D`. It holds the diorama (ground, water, trees, mountains) and a `Marker3D` plot for every
building and dwelling line of the town type, anywhere under the root, named `plot_` and the plot's id with dots as underscores
(`TownOverview.PlotNode`): `plot_town-hall`, `plot_mage-guild`, `plot_dwelling-haven_footman`. A plot may have these children:

| Child | Meaning |
|---|---|
| `Model` (`Node3D`) | the layout's own greybox of the building, shown while it is built |
| `Hover` (`Area3D`) | its `CollisionShape3D`s are what the pointer picks (as boxes around each shape); without it, a box around what the plot shows |
| `Focus` (`Marker3D`) | where the camera looks at the building; without it, 3 m above the plot |

A built plot shows `models/towns/<town>/<plot id>_<level>.glb` (or the nearest lower level's) when there is one, else its `Model`, else a
block sized by the building's kind with a roof and a sign. The root's `Camera` is the scene's hero shot, and its `WorldEnvironment` and
`DirectionalLight3D` its light; a layout without them gets defaults. Moving a plot moves the building: no code changes.
`TownLayoutTests` fails when a layout lacks a plot for a building or line of its town type, or has one for something the town has not;
in the game, `TownScene3D` reports an error when it loads a layout without a plot for one of the town's buildings or lines (smoke
`game-town-layouts`, which opens a fully built town of each type). Every playable town type has a layout (ADR-300); a town type without
one shows the key painting.

Start with the [key painting](../content/faction-art.md) and check the [town model study](../papers/town-models/README.md)
at both turn limits. Ship a separate mesh for each plot and level (ADR-807, ADR-808).
For dwellings, use the base creature's ID with its dot in the filename, for example
`dwelling-haven.archer_2.glb`. Only the marker replaces that dot with an underscore.
Fit the hall with and without the fort. Put local lights directly under the plot's `Model`
so the built mesh inherits them during construction. On plots without a `Model`,
use a hidden `Lights` group under the marker. Preview ghosts stay unlit.

Use the painting for the light, materials and degree of wear. Preserve the layout's
street plan. Model the details that break a silhouette or cast a shadow, such as a
roof lip, a gallery rail or a projecting window. For fine grain use the shared
finishes. The town workshop bakes reflected colour from nearby glass and fire onto
wood and masonry. Keep frames separate from glass. Mark the panes, lamps and
jewels with `Glow`. Use `Flame` for moving fire and `Crystal` for thin veins that
could be mistaken for windowpanes. Keep the base of each tongue in its grate.
The [light mapper](../../tools/town_lights.py) fits a UV tile to each connected
source. The [shader](../../src/Godot/EternalWars.Godot.Assets/shaders/town_light.gdshader)
uses its horizontal tile for the effect and its vertical tile for colour and
timing. Both tags reuse the existing warm or cool material. Inspect leadwork
at full zoom and check for shimmer and clipped highlights as the camera turns.
When details change the footprint, measure all levels before updating the marker.

Light the town against its [faction painting](../content/faction-art.md). In the
layout, place the shadow-casting `Sun` to rake across the main façades. Its direction
also lights the distant ridges. Use `SkyRim` sparingly to separate silhouettes, with
cool ambient light in the recesses. Keep the start of the depth fog behind the first
street. Check shadow contact at the doors, on the steps and beneath the trees at
both limits of the camera turn.

The town renderer uses the `Weathered`, `Timber` and `Alloy` surface names to apply
the local finishes to the built model at every level. Preserve the face UVs and
vertex colours. The same UVs anchor the mortar joints, bevels and weathering as
construction raises the building. Keep glass and fire on separate surfaces so
their emission survives the material override.

Keep the `Town/ReserveA` and `Town/ReserveB` markers clear for future unique buildings.
Each marks the ground centre of a 5 × 5 m footprint with 6 m of height. Without the `plot_`
prefix these guides have no pick box, construction option or effect on the camera pivot.
Check ground, paths, neighbouring silhouettes and picking again when a real building takes a site.

Run `python tools/town-models.py src/Godot/EternalWars.Godot.Assets/models/towns` to regenerate
the models from the building and creature catalogues. Append `--town haven` for one town
or `--town haven --plot mage-guild` for all levels of one plot. For new files, import once to
create the Godot sidecars, then run the generator again to bind the shared structural finishes.
Import in all three apps and run `python tools/test_town_models.py` and the
[geometry audit](geometry.md#town-screen-models) before the rendered checks.

The generator fits each plot in the town camera before assigning its triangle cap.
The `town_*_craft.py` modules add relief to the base geometry within the remaining
allowance for each level. Check the roofline, doorways and open yards at both turn
limits. The game builds the rails and lamps along the hall and castle approaches
separately so they follow the terrain. Include them in the frame measurement.

Keep the sky and its reflections free of scenery (ADR-830). Use only clouds,
atmospheric colour and light. Trees, towers and mountain silhouettes belong in the 3D
landscape so they move with the ground as the camera turns. Keep the key painting
for the 2D fallback. A layout without a cloud texture retains its own environment.

The [cloud baker](../../tools/town-clouds.gd) integrates light through a volume
on the GPU. Its 4096 × 768 PNGs store opacity, direct light and diffuse skylight
in linear RGB. Keep lossless import and disable automatic 3D compression.
To rebuild the layers on Windows, run this from the repository root. The shipped
textures use Direct3D 12. Results can vary slightly across GPU drivers.
Append a town ID to bake only that town. Import the changed textures in each app.

```powershell
& $env:GODOT --path src/Apps/EternalWars.Game --rendering-driver d3d12 --audio-driver Dummy --minimized --script "$PWD/tools/town-clouds.gd" -- "$PWD/src/Godot/EternalWars.Godot.Assets/textures/towns"
```

Set the town palette and the direction of the break in the clouds in `TownSky`.
Keep the sun clear of the top bar and check the rim light on both sides of the
town. `town_sky.gdshader` samples the same cloud layers for the view and reflections.
Keep fallback scenery under the land node in the `TownBackdrop` group so that
the editor landscape gives way to the finished scene in play.

Place banks of mist in `TownAir` (ADR-832) using the same terrain heights as the
paths and buildings. Align shafts with the cloud break and rising spray with
the falls. Attach wisps to the planted scenery after it settles on the terrain.
Keep both batches out of shadows and picking. In Sylvan, attach blossoms and
wisps to the live Elder Grove and Heartwood models so they follow construction.
Keep the western branches of the Elder Grove bare. Place the falls either side
of the fort stair and sample the ground height where the spray meets the slope.
The smithy owns the smoke from its flues. Check the stack positions on the built
model before moving a chimney. Keep volcanic plumes local to the vents.
Check for hard edges where the mist crosses a roof or touches the ground,
including at both camera limits. Compare with Atmosphere off in F10.

Centre each [town plan](../papers/town-models/layouts.svg) on X = 3 m with its front
at Z = 36 m (ADR-826). The front spans 150 m. Both 500 m sides run 175 m out and
468.37 m back. A parabola spans the 500 m rear and extends 50 m beyond the corners,
giving a depth of 518.37 m and an area of 168,888 m².

Check all four rotated corners against the front and sides
(`Z ≤ 36`, `|X − 3| ≤ 75 + 175 × (36 − Z) / √219375`) and the rear arc
(`Z ≥ 36 − √219375 − 50 × (1 − ((X − 3) / 250)²)`).
Spread the outer plots over at least 450 m in depth and 350 m in width.
Bring the nearest rear corner of the fort within 5 m of the arc at that X and
the tier-five dwelling within 15 m. Keep the fort more than five tavern widths
across. Give the hall its own terrace entirely within the rear third of the plan.
Fit its width, height and depth independently to 55–70% of the corresponding
fort dimensions. The [layout tests](../../tools/test_town_models.py) measure
the largest model on each plot, excluding the height of its terrace.

Set the opening `Camera` at (3, 45, 171) m, facing −Z with 6° downward tilt and
30° vertical field of view. Leave space above the recruitment bar and beside the
town list (ADR-817). Use the outer front corners for scenery. At 16:9 the camera
sees 132.4 m of the front edge. Align the horizon to the hills above the roofs.
Turn each plot about Y so its local +Z faces the street. Use uniform scale
on all plots except the hall. Set
`metadata/size` to the unscaled width, height and depth of the largest building on the
plot in metres, excluding projections over water. `TownLanes` uses that footprint and
the approach direction to paint the roads once when the layout loads.

Place small groups of ground cover along the verges and at the foot of the stairs.
The layout root's optional `metadata/verges` is a PackedVector3Array. Each entry gives
the X coordinate, spread in metres and Z coordinate of one shrub or outcrop. Leave
the two reserved sites clear. The layout's town type determines the species or stone.

Build the far skyline from four layers of terrain (ADR-828, ADR-830).
`TownRidges` shapes the valley and its haze. `TownCascades` places the Haven
waterfall and Inferno lava spill on the left bank. When changing a bank, match
the channel in `town_ground.gdshader` and the dry interval in `TownLanes.BanksAt`.
Check the outlets from both turn limits. `TownUnderstory` scatters low cover and
stone using the road and plot masks. Keep tall scenery outside door and roof sightlines.
Check the ground between each entrance and the camera as well as the plot itself.
Grade the near crest below the sill and blend it back into the hillside at either
side. Check the two alternate dwelling lines against the same terrain.

In Dungeon the vault and stalactites belong to the outer terrain. Keep a gap
above the mana spring and check that the crystal clears the hall entrance on
the left turn and the castle gate on the right. In Swamp Bestiary, match the
floodplain in `TownRelief` to the ground shader. Seat the timber walks above
the water and keep the reflections broken around pilings and islands.
Use short runs of railings around Necropolis graves and Stronghold yards.
Leave the main routes and the open perimeter clear.

Inferno shares the adventure map's lava textures. Sample the crust and its glowing
fissures at the same coordinates. Fade the glow around foundations and along the
roads, and keep the strongest reflected red on the underside of the ash clouds.

`TownRelief` grades the continuous ground into the authored plot elevations,
leaving room for both stair runs. The lanes follow the resulting surface.
Use `TownLanes.Height(x, z)` to seat new scenery on the rendered triangles.
Leave water and bridge geometry at their surveyed levels. Inspect the joins between
the high terraces and the ground from both sides of town.

Keep Bestiary’s Shell Wall at (0, 0, 8.6) in fort space. `TownHallSteps` connects
the separate hall to its street. Supply the lower end of the castle approach in
`metadata/stair_foot` on the fort as a Vector2 in town X, Z. Leave a path wide enough
for the stairs and a clear landing. `TownApproach` fits the hillside below the keep and
supports other raised plots with outcrops. Inspect the hills, doorways and rooflines
in the opening view and at both turn limits.

Keep the town perimeter open at all settlement and fort levels (ADR-809). Frame the side
and back of the settlement with scenery from its painting. Leave breaks between groups
for sightlines to the distance. Set the largest trees back from the camera so the
opening view and both turns show the riverbanks and routes between the plots.
In Dungeon, place cyan and violet mushrooms in separate colonies on rocky shelves
with dark ground between them. `TownFungi` seats each stem on the terrain and
provides the cap positions for local wisps. Keep the lanes clear.

Use the fort plot for the keep's defences. Siege walls,
their towers, gates and moat belong to the battlefield.

`TownDressing` uses `TownScenery` for settlement growth (ADR-301).
Leave the [town banners](../design/presentation/towns.md#town-screen) to the fort plot.
Keep flag markers out of the street groups and town hall. Markers with their own children show the layout's art.

| Node | Meaning |
|---|---|
| `Streets/Village`, `Streets/Town`, `Streets/City` | shown from that settlement on (the town hall's level 1, 2, 3) |
| `House*` in a street group | a cottage from the scenery catalogue fitted to the marker's `size` (`Vector3`) |
| a plot's `Land` | shown while the plot is not built or its line is closed |
| a plot's `Homes` | the citizens' homes on a closed line once the town has the Capitol. Defaults to the faction's village model |

`TownLayoutTests` checks for open edges and houses for each settlement.

### Editing heroes
`heroes.csv` (ADR-048).

| Column | Meaning |
|---|---|
| `id`, `name`, `town` | `town.name`; display name; town id |
| `class` | `Warrior` or `Mage` |
| `figure` | `Male` or `Female` costume cut for this portrait (ADR-701). Set it for every shipped hero. Older tables and heroes without a roster portrait use the male cut for their class. |
| `preferred` | base id of a tier 1–4 line of the same town (a campaign hero's may be tier 5); each tier 1–4 line has one standard mage and one standard warrior |
| `specialty` | `skill <id>`, `spell <id>` or `resource <resource> <amount a day>` |
| `skills` | `offense.melee Basic; tactics.tactics Advanced` (ids in `BuiltInSkills`) |
| `spell` | the spell a mage with a spell book starts with when its specialty is not a spell (ADR-511): a level-1 spell of its school; empty otherwise |
| `attack`, `defense`, `spell_power`, `knowledge` | starting primary stats (empty = 0) |
| `campaign` | `yes` for a campaign hero (ADR-298): never drawn at random, in play only where a map places it; empty otherwise |
