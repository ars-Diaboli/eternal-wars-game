# Active context

**28 December 2026** · Start with the [task map](context-map.md) and [open work](roadmap.md).
[Detailed reproduction notes](completed/handoff-2026-12-21.md) preserve previous checks and investigations.

## Current work

- [Hamlet and living tree scale](../docs/technical/asset-pipeline.md#hamlet-scale) (ADR-811, ADR-812). Check [town views and generator results](../docs/papers/scenery-generation-review/README.md) when changing yard masks or village composition.
- [Working yards](../docs/papers/working-yards/README.md) (ADR-813). Check the paired seeds and compose all 16 recipes when changing settlement scenery.

- [School shrines and warcry sites](../docs/design/adventure-map.md#magic) (ADR-825). Check all 24 [models](../docs/technical/asset-pipeline.md#shrines-training-and-service-landmarks) after footprint edits. Compare the [Shadow III approach at both zooms](../docs/papers/interactable-realism/implemented.html#object_shrine_3_dungeon). Verify random school selection in the editor and its resolved emblem in play.

- [Combat detail](../tools/haven/roster/README.md#fitted-size-and-limits) (ADR-824). All 189 creatures use separate battle and travel meshes. Compare both sets with `preview.gd` using `--studio`, then check the affected roster pages in battle.

- [One-cell guard towers](../docs/papers/gothic-guards/README.md#guard-towers-at-travel-zoom) (ADR-823). Check the shields and book at 15 m with indicators enabled. Permanent gates keep their visit rings.

- [Shipped routes and finds](../docs/content/shipped-maps.md#optional-routes-and-finds) (ADR-818). When moving sites, run `ShippedMapFilesTests` and compose all 16 recipes. Check the optional fight south of Mootmark and the return paths from the Shattered Coast reefs.

- [Creature models](../tools/haven/README.md) (ADR-749, ADR-815, ADR-819, ADR-820, ADR-821, ADR-822). Recheck [portrait materials](../tools/haven/README.md#portrait-materials) after any creature portrait or mesh change. Check all 189 rigs on battle roster pages 01–14 and in [guard fixtures](../docs/technical/asset-pipeline.md#skinned-adventure-guards). Rebuild the clips and [preview movement](../tools/haven/README.md#motion) after changing joints or motion profiles. Use `march_preview.gd` to compare all 189 against their paintings across 64 pages. Check foot contact, wing clearance and projectile release.

- [Haven creature portraits](../docs/content/prompts/creature-icons/haven.md) (ADR-805, ADR-806). All nine pairs are installed. Keep the guard outlines and both world paint sizes aligned with the [approved set](../docs/content/art/creature-portrait-review-2026-12-28-haven.csv).

- [Town models, landscapes and camera views](../docs/papers/town-models/README.md) (ADR-817, ADR-826, ADR-827, ADR-828). Check the [eight plans](../docs/papers/town-models/layouts.svg), separate castle and hall approaches, tier-five sightlines and [two reserved sites](../docs/technical/content-authoring.md#town-layouts) in the [camera tool](../docs/papers/town-models/camera.html) and in play. Check the [faction lighting](../docs/content/faction-art.md) (ADR-284), shadow contact and ridge silhouettes at both turn limits. Compare both dwelling choices and verify [source and frame counts](../docs/technical/geometry.md#town-screen-models) separately.

- [Map artifacts](../docs/papers/artifact-depth/README.md#equipment-relics-and-rarity-markers) (ADR-799). Check all 117 inventory paintings and the three generic tier markers with the [artifact workshop](../docs/technical/asset-pipeline.md#named-artifacts).

- [Roadside services and ten town exteriors](../docs/technical/asset-pipeline.md#roadside-services-and-town-exteriors) (ADR-804). Check courtyard additions and forge smoke in developed towns. Conflux and Dragon Utopia have exterior art only.

- [Site entrances](../docs/technical/asset-pipeline.md#site-entrances) and [81-model review](../docs/papers/site-entrances/README.md) (ADR-802, ADR-803). Check current and walk-in layouts with `BuildingLayoutTests` and `ModelTextureFilesTests`, inspect mirrored corners in the editor and verify the site geometry in all three apps. Creature dwellings remain deferred.

- [Adjacent pickups](../docs/design/adventure-map.md#map-objects) (ADR-801, ADR-802). Check `game-pickup-arrival`, `game-artifact-arrival` and `editor-overlays`. Use a new game for the revised movement rule. The footprint planner supports both `A` and `V`.

- Check [UI scaling](../docs/design/presentation/camera-and-ui.md) with `game-ui-scale-125` and `editor-ui-scale-125` at 1600 × 900 (ADR-794).

- [Dwelling choices](../docs/design/towns-and-economy.md#creature-tech-tree) (ADR-030). `DwellingCapacityTests` checks the domain and map loader. Use `game-town-gaps-720p` for a partially built town.

- [Tavern and town controls](../docs/design/presentation/towns.md#town-screen) at minimum resolution (ADR-784). Check with `game-tavern-720p` and `game-tavern-book`.

- [Per-hero route previews](../docs/design/adventure-map.md#movement) persist across stops, selection changes, turns and saves (ADR-771, ADR-772).
- [Manual travel stops](../docs/design/adventure-map.md#movement) (ADR-770). Movement commands record interrupted routes.
- [Continuous flight and forward landings](../docs/design/adventure-map.md#movement) (ADR-768, ADR-769). Review guard bypass and movement savings during spell balancing.

- [Rock and sight](../docs/design/adventure-map.md#fog-of-war) (ADR-765). Older replay commands and seeded AI choices can differ near rock.

- **Graphics targets** (ADR-748, ADR-750, ADR-752). Use the [short integrated checks](../docs/technical/performance.md#game-timing).
  Review [models over budget and below half](../docs/papers/geometry-cell-trial.md#models-by-budget-use) under the [quarter-cell rates](../docs/technical/geometry.md#cell-budget-trial)
  before deciding on enforcement (ADR-774). Defer guards and artifacts. Keep intake checks unchanged.
  Check [roadside loot](../docs/papers/loot-rework.md) beside the [resources and treasure](../docs/papers/pickup-rework/README.md) at travel distance. Watch the fallen adventurer’s contrast on lava at 720p. It fits the intake cap but exceeds the provisional cell budget (ADR-763, ADR-798).
  Use the [solid artifact views](../docs/papers/artifact-depth/README.md) when reviewing other named pickups. Check thin edges at 720p, open bands on a turn and matching inventory paint (ADR-799).
  Check the [removable guards and prison](../docs/papers/gothic-guards/README.md) against permanent gates at travel zoom. Preserve the lock shapes, quest seal and rider clearance on turned placements (ADR-800).
  The [reviewed footprints](../docs/design/adventure-map.md#map-objects) apply to all 16 shipped files and new maps (ADR-803).
  Check Ctrl+M for asymmetric sites and Ctrl+R for border and quest gates. Creature dwellings retain their layout.
  All 190 [walkable ground covers](../docs/papers/ground-cover-tiers/README.md) select textures by preset. The review identifies the 110 with relief on High and Medium (ADR-786).
  The [cover geometry review](../docs/papers/ground-cover-geometry/README.md) records 162 reduced meshes, 28 unchanged meshes and no remaining intake or 2 px² flags in this group (ADR-790).
  [Forest and fungal landmarks](../docs/technical/asset-pipeline.md#forest-and-fungal-landmarks) use shared seasonal materials (ADR-777).
  [Ponds, lakes and mires](../docs/technical/asset-pipeline.md#ponds-lakes-and-mires) use overlapping banks and a level water surface (ADR-778).
  [Mountains and ruins](../docs/technical/asset-pipeline.md#mountains-and-ruins) use fractured rock and weathered masonry across 171 variants (ADR-779).
  [Eroded landforms and standing stones](../docs/technical/asset-pipeline.md#eroded-landforms-and-standing-stones) share 48 meshes across 133 scenery choices (ADR-781).
  Use the [visual inventory and 52 landmark comparisons](../docs/papers/scenery-review-2026-12-26/README.md) to review springs, volcanic sites, ice and abandoned workings (ADR-782).
  The [86 woodland, treeline and wetland comparisons](../docs/papers/woodland-wetlands/README.md) include both distance switches and six sites in the game camera (ADR-783).
  The [55 scenery material comparisons](../docs/papers/scenery-materials/README.md) cover water, living trees, rock, mining sites and timber, with a separate check of both texture sets (ADR-785).
  The [dry vegetation, remains and rock review](../docs/papers/scrub-remains-rocks/README.md) covers 125 models, both geometry switches and six camera sites. Eight large outcrops remain below the advisory 33% mark (ADR-787).
  The [blight, burial grounds and tree review](../docs/papers/blight-graves-groves/README.md) covers 147 models and eight camera sites. Six remain below the advisory 33% mark (ADR-788).
  The [relics, shorelines and village scenery review](../docs/papers/relics-shores-hamlets/README.md) covers 93 more meshes (ADR-789).
  The [landscapes and workshops review](../docs/papers/landscape-workshops/README.md) covers 92 models, including all eight decorative faction pairs (ADR-791).
  The [54 regional landscapes](../docs/papers/frontier-landscapes/README.md) appear on three shipped maps. All 1,078 models in the original scenery review now fit the provisional budget (ADR-792).
  The [terrain variety review](../docs/papers/terrain-variety/README.md) covers another 22 models on five maps with two distance reductions each (ADR-793).
  [Scenery composition](../docs/papers/scenery-composition/README.md) compares all 16 shipped maps and 48 generated maps under generator version 41 (ADR-795).
  [Natural scenery details](../docs/papers/wild-scenery/README.md) covers 39 new pieces, eight previously unused obstacles and the same map sample under generator version 42 (ADR-796).
  [Seasonal farms and terrain contact](../docs/papers/landcare/README.md) shows ten farm plots across eight scenarios and the ground treatment around scenery (ADR-797).
  Check [site foundations and worn approaches](../docs/design/presentation/adventure-map.md#adventure-map-readability) at travel zoom with both blocked and walk-on entrances. Creature dwellings retain their existing treatment (ADR-810).
  Use the [material review](../docs/papers/interactables-2026-12-28/README.md) to compare the Magi eyes, fallen adventurer, clover field and forest glen on High and Low. The other seven trials remain out of scope.
  Follow the [interactable exception review](../docs/technical/geometry.md#reviewed-interactable-exceptions) for future candidates. Check the [pickup comparisons and chest detail flag](../docs/papers/interactables-2026-12-26.md) before adding more geometry (ADR-763).
  Review the [integrated resolution and LOD comparison](../docs/papers/integrated-map-detail-2026-12-22.md) before extending the static model pass.
  Investigate [handover spikes](../docs/papers/native-map-detail-2026-12-22.md#large-map).
  Check [painting and animated standby](../docs/technical/performance.md#editor-timing) separately on both editor presets (ADR-776).

- **Shipped maps** (ADR-759). Change a map file through its [recipe](../docs/technical/map-composing.md#a-recipe), then compose, rank its
  lots, look at it from the game camera and let the computer play it. People have not played the sixteen yet.
- **Asset reuse**. The five shipped maps written in code are dressed (ADR-758). After a layout change, follow the
  [map checks](../docs/papers/asset-reuse-production.md#checking-a-shipped-map).
  Use the [assembly tools](../docs/technical/geometry.md#reusable-assemblies) for new variants and
  keep the [eight protected pairs](../docs/technical/asset-pipeline.md#nature-texture-tiers) intact.
  Review [natural forms and weathering](../docs/papers/asset-reuse-production.md#natural-forms-and-weathering)
  and [winter, industry and ruins](../docs/papers/asset-reuse-production.md#winter-industry-and-ruins)
  at travel zoom. Check [carts and fishing settlements](../docs/papers/asset-reuse-production.md#carts-and-fishing-settlements),
  [organic details](../docs/papers/asset-reuse-production.md#organic-surface-brief)
  and [desert, cursed and northern scenery](../docs/papers/asset-reuse-production.md#placement-and-checks)
  in the editor. Review [repeated automatic placements](../docs/papers/adventure-map-content-gaps.md#why-adding-models-alone-can-miss-the-gap)
  separately from authored additions.
- **Town prices** (ADR-764). Follow the [rules for a building's price](../docs/design/towns-and-economy.md#building-prices)
  when adding or changing one. Nobody has played them yet; a short tournament is the first thing to look at.
- **Battle reports** (ADR-760). A battle no person fights opens only [where the player sees it](../docs/design/presentation/battle.md#battle-screen).
  A smoke script that ends a turn needs an Enter only for a computer's battle in sight.
- **Battle controls**. Repeat the [focus and cancellation checks](../docs/papers/battle-scene-plan.md#battle-input-and-compatibility)
  with a physical controller. Cell targeting still uses the mouse.
- **Creature motion** (ADR-749). Use the [feathered flyer checks](../docs/papers/battle-scene-plan.md#feathered-flyers)
  when changing flight, rebirth or rider poses. Compare [weapons on foot](../docs/papers/battle-scene-plan.md#weapons-on-foot)
  at first strike, contact and shot release. Use the [four-legged creature checks](../docs/papers/battle-scene-plan.md#four-legged-creatures)
  for gait and tail reach. Check wings, horns and weapons against the next rank.
- **Battle rendering** (ADR-814, ADR-816). Check [all 19 fields](../docs/papers/battle-landscape-plan.md#field-terrain-comparison)
  with reach visible. Check the banks at both zoom limits and the ripple over shallow water.
  Repeat the [faction checks](../docs/papers/battle-landscape-plan.md#faction-siege-comparison)
  for damage to the Academy dome and a Dungeon breach restored on ice.
  Investigate [entry stalls](../docs/papers/battle-scene-plan.md#isolated-entry-and-zoom-repeats)
  and repeat the [siege checks](../docs/papers/battle-scene-plan.md#siege-camera-checks)
  after changes to the street, gate or keep.
- **UI**. Follow the [screen decisions](../docs/papers/game-ui-review-2026-12-20.md).
  A new window over the map waits for the hero and holds the map ([when a window opens](../docs/design/presentation/camera-and-ui.md#camera-and-ui), ADR-754).
  A person's hero walks [a step at a time](../docs/design/presentation/controls-and-navigation.md#moving-a-hero) and can be sent elsewhere on the way (ADR-761).
  A lookout's view and a town's gift are lines on the status bar, and the [other reviewed windows](../docs/papers/map-window-review-2026-12-25.md) stay (ADR-762).
  The horse for Move and alternative map level selector remain studies.
  Let a new tooltip [add only what the screen does not show](../docs/design/presentation/controls-and-navigation.md#compact-controls) (ADR-757).
- **Texts** (ADR-756, ADR-773). Put every new line of a screen in the [text tables](../docs/technical/content-authoring.md#text-tables)
  and give a rule's reason as a key. After adding or rewording a line, a name or a story, bring the
  [five other languages](../docs/technical/content-authoring.md#languages) along. No reader of those languages has gone through them yet.
- **Performance**. Keep the fully revealed dense stress case separate from
  [normal-sight targets](../docs/papers/geometry-performance-2026-12-20.md#hardware-targets).
  See [review follow-ups](roadmap.md#code-health-fourth-review-plan-six-phases-delivered-follow-ups-below).

## Open work

- Measure tier-five and ability upgrade worth (ADR-507). Investigate the prologue's stall, about one
  seed in four (2, 4, 9, 12, 20 and 23 of the first 24).
  Border Watch's story remains provisional.
- Human checks remain for Ember March, prologue lessons and the editor's 15-minute first-use test.
- LAN computers need the same build (protocol 16) and the same content tables; the host refuses others
  ([LAN views](../docs/technical/architecture.md#lan-views), ADR-780).
- Keep remaining decisions in
  [open questions](open-questions.md) and current rules in [docs](../docs/README.md).

## Agent workflow

Use [focused checks](../docs/technical/testing.md#choosing-checks) and the
[shared skills and reviewer](../docs/technical/agent-workflows.md#working-with-agents) (ADR-745, ADR-753).
Use [targeted lookup](README.md#targeted-lookup) and the [research directory](../docs/papers/README.md)
when following older guidance (ADR-746). Replace resolved items here. Preserve procedures in their owning guide.
