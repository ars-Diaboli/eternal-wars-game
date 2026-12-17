# Master material library and environment rework

**Completed · 17 December 2026 · Static environment art**
The [closeout review](material-closeout.md) covers the production batch, export and performance checks. The shared catalog supplies 19 models with 20 named finishes. Further conversions follow the same review criteria when there is a specific benefit.

The visual goal is a landscape that looks coherent at play distance while players can still tell species, terrain, blockers and rewards apart. The production goal is to make adding a convincing new silhouette cheap. Success includes rejecting a reuse opportunity when it erases identity.

## Starting inventory

A working-tree count under `src/Godot/EternalWars.Godot.Assets/models/nature/`, excluding import sidecars, other folders and Godot caches. Sizes are logical file lengths divided by 1,048,576, rounded to one decimal.

| Files | Full count | Full MiB | Light count | Light MiB |
|---|---:|---:|---:|---:|
| GLBs directly under the set | 435 | 302.2 | 435 | 302.2 |
| PNGs directly under its `textures/` | 1,465 | 856.0 | 1,445 | 108.3 |

Reading the JSON chunk of each full GLB and counting each `images[].uri` once per file gives **1,429 distinct paths, 1,357 used by one GLB and 72 by multiple GLBs**. This measures direct references. Code-selected finishes, cross-folder users and files with different names but identical pixels need a separate audit. No file is safe to remove on this count alone. Identical full/light geometry can already share Git LFS storage. Measure imported and exported duplication separately.

- The repository's `tree_pedunculate_oak.glb` is 335,344 bytes with 2,524 bark and 3,456 leaf triangles. It references two external albedos. Giving every tree a normal and ORM could **increase** cost. The supplied 14–20 MB examples and 95% saving describe a different starting point.
- [Nature intake](../technical/development.md#nature-models) extracts and shares identical images, removes pack hulls and supports simplification. [Texture sets](../technical/development.md#model-texture-sets) already provide 1024 px maximum full and 256 px light, mipmaps, normal handling and alpha coverage. Clutter draws light. Preserve these defaults.
- `TerrainArt`, `ScreeArt`, `RockArt` and `WallArt` already separate some meshes from finishes. Habitats share detail maps. `SceneryModels` resolves models and `CellBatch` already instances meshes with transforms and colour. Reuse these paths. A shared texture can save bytes while two distinct meshes still require separate draws.
- Keep the 23 `ReviewedOriginalsUseTheirOwnMeshes` identities, current finishes and bindings protected. Keep stable catalog IDs, map seeds, footprints, weights, facing, seating, entrances, placement masks, waterlines, fog rules and wind. No map migration, gameplay randomness, collision hulls or generator change is planned.

## Library design

Treat a **master** as a small shading recipe, a **finish** as a named set of maps and defaults, and a **binding** as the assignment of that finish to a model surface. Many meshes can use one finish. Several finishes can use one master. One bark colour change should require a parameter or a small mask, never a cloned shader.

| Design options | Possible finishes and consumers | Art and cost controls |
|---|---|---|
| Opaque tileable | `bark-dead`, `bark-oak`, `bark-pine`, aged timber, masonry, grey rock, ochre, slate and basalt | Standard lit material first. Set physical repeat size, roughness, normal strength and restrained tint per finish. Keep grain aligned and stone faces broad. |
| Cutout foliage | Oak clusters, conifer needles, alpine shrubs, dry thorn, reeds | Extend existing canopy wind. Specify cutout, sidedness, root anchoring, shadow and mip coverage per family. Keep bark opaque. |
| Opaque atlas | Rubble, mine timber, ruins, bone, habitat and clutter kits | Preserve established quadrant meanings per layout. Bake edge padding. Reuse one surface where the complete kit fits. |
| Special cases | Ice, fissures, wet margins, cursed landmarks | Retain current dedicated paths until two consumers demonstrate the same need. Keep water, emissive cues and unusual masks isolated. |

Start from the [material briefs](../content/prompts/environment/materials.md). Build only finishes with scheduled consumers. Keep terrain painting, characters, animated guards, interface art and global lighting outside the first rollout. Later reuse in towns and battles requires separate camera checks.

### Files and ownership

The CSV files are authoritative. Paths starting with `models/` are relative to the shared assets root.

```text
src/Core/data/material-finishes.csv      finish IDs, map stems and recipes
src/Core/data/material-bindings.csv      variants, source surfaces, ordered slots and finishes
tools/material_library.py                recipe validation and resource generation
tools/material_relief.py                 geometry and vertex colour treatments
models/nature/textures/                  full maps
models/nature/256/textures/              generated light maps
models/materials/finishes/bark_dead.tres
models/materials/256/finishes/bark_dead.tres
models/nature/deadtree_gnarled_oak.glb
```

- **Art** owns masters, source images, UV layouts, reference renders, provenance and approved exceptions. Keep high-poly meshes, editable files, 2K tile sources, optional 4K atlas sources and bake projects outside shipping folders. Record source pack, rights, hash, tool versions and regeneration steps with the existing pack metadata and credits.
- **Tools** owns schema checks and deterministic generation of standalone Godot finish resources and a runtime lookup from the two input tables. Keep a single source for each value. Reference shared shader resources or generate standard materials from the recipe. Avoid reliance on resource inheritance. Keep filenames, import settings and resource IDs stable between runs.
- **Rendering** owns lookup, caching, preload and fallback in the shared Godot library. Game and MapEditor select the same finishes. Core stays engine-free. Keep existing catalog mappings authoritative for which variant is selected.
- **Review** owns the approved before/after sheet, exception reason and measured costs. A master edit lists every dependent finish and affected model. Recheck representative users of every layout and both tiers before merging.

| Review record | Check across catalog, recipes, source files and art notes |
|---|---|
| Finish | Stable ID, recipe and layout version, map paths or scalar defaults, colour space, physical tile size or atlas regions, normal convention, channel use, cutoff, culling, wind and shadow policy, allowed tint range, source/credit |
| Binding | Catalog variant if needed, GLB path, node/mesh and unique slot name, expected surface and UV layout, finish ID, permitted overrides, vertex channel meaning, protected/legacy flag |
| Generated report | Resolved paths per tier, hashes, consumers and reverse dependencies, dimensions, format, surface/triangle counts, resource bytes, exceptions and missing references |

### Model and texture contract

1. **Author for the view from above.** Supply a static GLB with named placeholder materials such as `bark` and `leaves`, no embedded images for converted surfaces, and no collision geometry. Preserve pivot, axes, units, authored bounds and node transforms. Retain the old import path for unconverted models. Validate that slot names and surface order survive export, simplification and Godot import.
2. **Fit UVs before swapping maps.** Apply a checker and direction arrows. Run bark along trunks and branches, hide seams under forks and unwrap cut ends separately where visible. Use the brief's 2 m square as the initial oak repeat reference. Match scale across props. Preserve tangent space or regenerate and check it after UV edits. A model-specific bake needs a new unwrap, projection or its own finish.
3. **Separate shared detail from object shading.** Albedo is sRGB without painted directional light. Normals and packed data are linear. ORM uses R for occlusion, G for roughness and B for metallic. Use neutral AO, material roughness and zero metal for ordinary wood/stone when maps add little. Keep local cavity and sky visibility on the mesh where appropriate. Avoid multiplying baked darkness twice. Preserve vertex colours and existing mask meanings. Add a new channel only after auditing current shaders.
4. **Build both tiers.** Use current mipmapped VRAM compression settings as the baseline. Verify actual imported format, alpha and normal orientation on target hardware. Reuse vector-normal resizing, premultiplied filtering and cutout coverage preservation. Generate padded, edge-dilated atlas regions and inspect the smallest useful mips at both tiers. Group species seen together. Split if unrelated regions stay resident or leaves disappear at 256. Permit larger shipping maps only after an A/B shows a visible gain and acceptable memory in both apps.
5. **Keep geometry economical.** Follow [existing category budgets](../content/environment-gaps.md) and generator-specific limits. Preserve branch forks, crown gaps, rock planes, roof lines and thin cards. Bake small relief from originals only where visible. Compare original and simplified meshes with `tools/simplify-models.py --keep` and `tools/compare-models.py`. Reject destructive simplification. Keep original input hashes and re-intake reproducible.

## Delivery sequence

### 1. Establish the baseline and choose candidates

See the [static environment asset audit](material-audit.md) for measurements, prior defects and repeatable checks.

- [x] Build a read-only inventory for nature, scenery, clutter and static objects. Include GLB images and material channels, external resources, procedural outputs, code-selected overrides, both tiers, import settings and export dependencies. Verify LFS payloads. Hash files and decoded pixels with colour space and channel semantics. Flag duplicates, unreferenced candidates, excessive surfaces, missing tangents, baked lighting and UV incompatibility.
- [x] Classify each surface as already shared, exact duplicate, compatible tile, atlas candidate, needs re-UV/rebake, geometry repair, protected or bespoke. Rank by repeat use on measured maps, visible defects, recoverable unique bytes and artist effort. Count savings only when the last consumer lets an old resource retire. Prioritize visible failures even when savings are small.
- [x] Save a fixed pilot map, camera poses, graphics settings, benchmark seeds and reference images. Include a mixed grove, an isolated specimen, a road bend, hero, guard, pickup and entrance. Capture a clean export and both apps before changes. Keep captures in `.shots/` and timing output in `.perf/`.

**Exit** — Every pilot dependency has a known source and consumer list. Record current visual defects, timings and model costs before setting a reduction target for the wider catalog.

### 2. Prove the binding path with deadwood

| Model | Triangles in full GLB | Pilot purpose |
|---|---:|---|
| `deadtree_gnarled_oak` | 7,332 | Source finish and reference for rough bark |
| `deadtree_split_ash` | 2,810 | Already references the gnarled oak trio. Prove reuse survives conversion. |
| `deadtree_shattered_chestnut` | 1,663 | First independent texture set to test for compatibility |
| `deadtree_charred_oak` | 2,272 | Unchanged control for a distinct burnt surface |

All four have UV0 and vertex colours. Use wasteland and cursed lands for side-by-side placement. The first three currently reference two unique trios totaling **3,636,618 full bytes and 279,902 light bytes**. Retiring the chestnut trio alone could remove 1,805,632 full and 139,224 light PNG bytes before replacements, only if no other user needs it. Keep the control outside this comparison.

- [x] **A — parity.** Generate finishes referencing the current maps. Bind the same finish to ash and oak and a separate one to chestnut. Leave UVs, lights, geometry and colour unchanged. Compare renders with the current path. Investigate every unexpected difference before art edits.
- [x] **B — reuse.** Check chestnut against the oak grain and density. Re-unwrap as needed, preserving its pale breaks and silhouette. Try one common finish first, then a small cut-end region or retained albedo with shared detail. If the original looks better, record why and try another compatible dead tree.
- [x] **C — production test.** Bring in a new branch or stump in staging with only the declared slot and UVs. Verify that both apps can draw it without a fresh image set, special C# branch or extra surface for tint. Do not add a gameplay catalog entry for the test.

**Exit** — At least one formerly independent model shares resources with a measured net reduction in unique texture bytes across both tiers, no lost identity and no extra draws in the fixed scene. If only parity succeeds, retain the pilot and revise the art contract before bulk work.

#### Pilot result · 17 December 2026

The [deadwood finish](../technical/development.md#deadwood-finish) passed the three checks. The PC export comparison uses the [audit snapshot](material-audit.md), with only the pilot changes applied for the comparison. The charred control and burnt cedar's shared packed map remain untouched.

| Scope | Before, bytes | After, bytes | Reduction, bytes |
|---|---:|---:|---:|
| Unique full PNGs | 3,636,618 | 1,830,986 | 1,805,632 |
| Unique light PNGs | 279,902 | 140,678 | 139,224 |
| Pilot PCK entries including scenes, textures, material resources and remaps | 3,734,096 | 1,874,353 | 1,859,743 |

**A.** First gave the chestnut its own finish matching the imported material. Reused the oak finish on ash. Compared PNGs at frames 10 and 21 in Game High/Medium and editor 1024/256. Editor map pixels matched. The initial editor status text sometimes settled a frame later. Game captures differed in background and scattered animated pixels, with no change to the trees' outlines or placement.

**B.** The oak grain tiled across the existing chestnut unwrap. Its jagged forks, pale breaks, trunk width and contact survived at play zoom and the detail view. Kept its UVs and vertex colours. Binary geometry, accessors and nodes matched all three input GLBs. Existing low contrast on cursed ground remains a separate art issue. Both exported tiers opened the grove. The three trees now account for one image trio per tier.

**C.** The staging stump used a single surface, 350 triangles and no images. In an isolated checkout it temporarily occupied the two split ash placements. Its flared base and broken rim drew in both apps at both sizes. The northern specimen was dark against cursed ground. The test only establishes binding, and the stump stays out of the catalog and export.

The four scenarios passed at each of four stages (before, parity, reuse, stump). A temporary frame-post-draw probe in the isolated projects recorded total frame draw calls. At frames 11 and 21 respectively, Game held at 359 and 372, editor at 358 and 353 across all four stages and both tiers. Primitive counts matched through reuse. The probe was removed before export. These are fixed-scene checks, with no inference about dense-map timing.

### 3. Integrate and harden the pipeline

- [x] Add a conversion stage after pack normalization and simplification, before light generation. Keep the source-to-output hash chain valid for `nature-models.py` and ensure generators reproduce assignments. Stage outputs first. A second run must produce an empty diff.
- [x] Extend `tools/model-textures.py` and `ModelTextureFilesTests` to discover maps referenced only by finishes, including overrides. Prevent cleanup of live resources. For converted geometry try one GLB with two finish paths and verify `ModelTextureSets.Candidates`, preloading and texture rules. Keep the existing paired layout if this complicates compatibility or gives no measured export benefit.
- [x] Resolve the selected variant through existing art mappings, then bind declared slots in `SceneryModels` before batching. Cache immutable finishes by ID and tier. Cache mesh variants by source part, ordered finish IDs, tier and any required wind configuration. Isolate overrides from cached originals. Never mutate a shared finish for one tree. Test loading variants in both orders and switching quality, maps and editor previews.
- [x] Check the exported dependency list for dynamic paths. Load each finish from a clean exported build with source folders unavailable. Confirm light mode does not silently load full textures. Fail validation on missing converted slots, mismatched channels or wrong tiers. Keep legacy fallback only for explicitly unconverted assets. Roll back by restoring the prior generated files and bindings together.
- [x] Add fixtures for unknown IDs, reordered or merged surfaces, invalid UV layouts, stale light copies, missing resources, accidental duplicate loads and protected meshes. Extend existing scenery, catalog and texture tests. Keep generated-map pins unchanged.

**Exit** — Clean intake, regeneration, sequential app imports, automated checks and exported loading pass. Document the accepted workflow in development and prompt guides. Record significant adopted decisions in the next available ADR at implementation time.

**Verification** — [ADR-585 workflow](../technical/development.md#deadwood-finish). The reconstructed
pilot packs reproduced all three GLBs with zero second-run differences. None exceeded the simplification
threshold, so a fixture exercised the simplified hash chain. Both apps passed the two binding orders,
preview reuse and a light/full/light cycle. The standalone Windows pack had two distinct finish targets.
High and Medium logs each showed one load per finish and map, all from the requested tier. This initial check covered
the three ADR-584 trees. The [production check](material-closeout.md) covers all enrolled meshes.

### 4. Prove visual range, then migrate in waves

The [paired trials](material-waves.md) cover ten models, two per work package, with unchanged neighbours.
The [production review](material-closeout.md) covers six more dead trees. The table sets art direction
for prospective users as well as the reviewed models. Enrollment is selective.

| Order | Work package | Art direction and acceptance |
|---|---|---|
| 1 | Living oak, a second compatible broadleaf and a retained conifer control | Break up the crown outline with sky gaps. Group leaves into readable masses, keep lower branches in shadow without black interiors. Preserve species, anchored trunks, leaf coverage and calm wind. Inspect palm alpha separately. |
| 2 | Grey rock, basalt, scree and a tor | Match grain size from gravel to outcrop. Keep large lit planes, dark contact and distinct regional colours. Keep loose scatter visibly passable. Preserve fitted bounds. |
| 3 | Shrubs, grasses, reeds, dry thorns and alpine cover | Cluster low details with quiet gaps. Fix disappearing cards and overly tall hulls. Check small plants on similar ground in light mode. Use the [gap list](../content/environment-gaps.md) for new silhouettes. |
| 4 | Timber, masonry, walls, carts, bridges and ruins | Align planks and courses across modules. Keep broken debris irregular and collectible logs stacked with clear cut ends. Preserve wall joins and readable roof, gate and entry tiles. |
| 5 | Regional landmarks, snow, moss, ash and wetness | Apply restrained coverage only where shape and climate support it. Retain special finishes for recognizable landmarks. Keep glow and motion below action cues. Approve each exception individually. |

For each wave, start with two contrasting consumers and an unchanged neighbour. Expand to batches of 5–10 models after review. Publish a before/after sheet, cost delta, remaining exceptions and a reversible file list per batch. Leave satisfactory assets alone. Retire obsolete files only after reference checks, clean reimport and export verification. Preserve originals and credit records.

### 5. Add variation and distance optimizations only where measured

**Implemented and measured** — [Camera review, probe instructions and before/after results](material-range.md).
All eight game runs met their budgets. Large-map opening times in the editor varied across runs.

- [x] Apply bounded placement variation to vertex-tinted woody plants using the existing tile hash. Preserve authored poses, coverage and simulation randomness.
- [x] Exercise the existing instance colour path, fog, slot reuse, movement and wind-safe culling in both apps. Keep 16 floats per instance.
- [x] Measure imported LODs, cutout overdraw, batch counts and shadow passes separately. Fit live scenery bounds on upload and the four sun cascades on zoom. Keep existing projected-size LOD selection and region size.
- [x] Retain the current meshes and silhouettes. The distant view did not justify impostors, extra atlases or reduced crown casters. Seasonal systems remain optional.

## Acceptance and reporting

Use the [readability review](../design/presentation.md#adventure-map-readability) and [development checks](../technical/development.md#choosing-checks) for every affected batch.

| Check | Evidence required to proceed |
|---|---|
| Gameplay readability | At normal zoom with no hover or grid, identify hero, threat, reward and route within five seconds. Preview the route and confirm end tile and action. Check both ±45° limits, close contact, far road continuity, neighbouring footprints, shadow, atmosphere off, fog and a greyscale thumbnail. No new occlusion or false pickup. |
| Art quality | Compare the same camera and light on similar and contrasting grounds. Name the visible improvement. Reject stretched grain, seams, obvious repetition, black AO, shimmering leaves, atlas bleed, floating bases or species lost at play distance. Review a moving pan for wind and LODs. |
| App parity | Import apps sequentially. Run `editor-shared-scenery`, `editor-scenery-models`, `editor-scenery-models-light`, `game-scenery-models` and `game-scenery-models-medium`. Add the pilot fixture and explicit High/Low coverage. Include both landmark and regional-landmark pairs when affected, plus `game-route-and-move` and `game-town-route`. Inspect frames and logs even on success. |
| Correctness | Run applicable pack checks with originals, `python tools/model-textures.py --check`, `dotnet build EternalWars.sln`, `dotnet test --solution EternalWars.sln` and `sh tools/guard.sh` after source/build edits. Check import diffs, credits, LFS, stable pins and repeat generation. |
| Performance | Run `tools/perf-game.ps1` and `tools/perf-editor.ps1` on normal and dense scenes. Match hardware, settings, resolution, map and seed within each app's before/after pair. Separate the first load from at least three warm runs. Compare medians, slow frames, draws, primitives, shadows, nodes, memory and startup. Enforce game budgets including game start ≤7 s, mean idle/pan ≥60 fps, switches ≤400 ms and `GameTimings.FrameBudget`. Keep editor painting, validation and frame budgets in force. Investigate repeatable regressions even inside budget. |
| Editor map opening | Record every miss of the 3 s target. If opening time is the only miss, compare with the prior build on the same machine. Intermittent misses without a reproducible slowdown allow the batch to proceed. Investigate a repeatable slowdown attributable to the batch before expanding it. A hang, failed load or log error still fails review. |
| Storage | Report unique source bytes, imported cache per app, exported package and installed size separately. Compare texture residency per tier on identical views and explain measurement limits. Count new masks, atlas slack, extra geometry and retained legacy users. Never translate PNG savings directly into VRAM savings. |

The map editor may have higher hardware requirements than the game (ADR-590). Record the test
machine for each app. Establish minimum specifications separately through representative hardware tests.

**Batch report** — Record revision, affected IDs, master version, settings, fixtures, views inspected, defects corrected, before/after metrics, test failures or missing coverage, decision and rollback files. Compare the first two waves' actual hours per conversion class and bytes retired per family before estimating the rest. Stop a wave if its second consumer needs extensive exceptions, if gameplay becomes less clear or if cost grows without an approved visual benefit.

For further art intake, follow the [generation and restoration workflow](../technical/development.md#deadwood-finish). Keep a satisfactory bespoke surface when neither appearance nor measured cost improves.
