# Active context

**30 December 2026** · [Task map](context-map.md) · [Roadmap](roadmap.md) · [Open questions](open-questions.md)

## Current work

- [Campaign hero classes](../docs/content/hero-roster.md#conflux) (ADR-864). Keep future campaign entries aligned with the mounted figures in ADR-845.

- [Task cleanup](../docs/technical/agent-workflows.md#temporary-files-and-deliverables) (ADR-865). Check retained output sizes during visual and performance reviews.

- [Scenery camera updates](../docs/technical/geometry.md#map-pilot-levels) (ADR-862). Profile shadow visibility separately from LOD selection during dense map pans.

- [Opaque scenery surfaces](../docs/technical/geometry.md#opaque-scenery-surfaces) (ADR-861). Check low-sun shadows on mirrored branches when changing face tests.

- [Adventure dwellings](../docs/technical/asset-pipeline.md#roadside-services-and-town-exteriors) (ADR-863). All 103 base lines have individual models. Check gate coverage, ownership flags, remembered recruits and both detail switches when adding a line.

- [Adventure shadow coverage](../docs/technical/geometry.md#adventure-shadow-coverage) (ADR-860). Recheck the far edge at low sun if terrain depth, camera lift, tilt or field of view changes.

- [Object shadow detail](../docs/technical/geometry.md#object-shadow-detail) (ADR-859). Recheck both bands at five sun angles after mesh edits. Compare the dense route on lower-end hardware.

- [Adventure town exteriors](../docs/technical/asset-pipeline.md#roadside-services-and-town-exteriors) (ADR-858). Rebake after changing a shared building's bounds or a prop's imported levels. Check the gate on slopes, road joins at both zoom limits, roof flags and fort upgrades through refog.

- [Town landscapes](../docs/technical/content-authoring.md#town-layouts) (ADR-828, ADR-830, ADR-832). After moving a plot, check entrances at both camera limits and the alternate dwelling choices. Recheck the Bestiary waterline and the Dungeon skyline after terrain edits.

- [Close dead trees](../docs/technical/geometry.md#spatial-groups) (ADR-857). Check both directions across 12 m, including fallen trunks and off-screen casters.
- [Site and artifact groups](../docs/technical/geometry.md#spatial-groups) (ADR-856). Check artifact collection, site visibility through fog changes and deposits becoming mines.
- [Road and river sections](../docs/technical/geometry.md#spatial-groups) (ADR-854). Check bends, bridges and banks across section boundaries after terrain edits.
- [Close ground cover](../docs/technical/geometry.md#spatial-groups) (ADR-853). Check both directions across 12 m and compare visible patch counts after exploration and edits.
- [Pile and chest groups](../docs/technical/geometry.md#spatial-groups) (ADR-851). Check pickup visibility, collection and wide-view shadow cost after changing interactive batches.
- [Ruins and craters](../docs/technical/geometry.md#spatial-groups) (ADR-850). Check dense ruin fields and the cost of wide views when changing scenery batches.
- [Mounted heroes](../docs/technical/geometry.md#mounted-heroes) (ADR-852, ADR-855). Check foot contact, stride and flag colour through turns and both zoom transitions. Check [spell release](../docs/design/presentation/battle.md#battle-screen) on each side and return to idle after skipping.
- [Gentle ground](../docs/technical/geometry.md#ground-terrain) (ADR-849). Check shared edges and path contact after painting and undoing edits on flat terrain.
- [Close tree regions](../docs/technical/geometry.md#spatial-groups) (ADR-848). Check both zoom directions and off-screen casters on High and Low after changing tree submission.
- [Wetland groups](../docs/technical/geometry.md#spatial-groups) and [rock relief](../docs/design/presentation/art-direction.md) (ADR-846, ADR-847). Recheck dense swamp draws, one-tile ridges, shoreline contact and picking after terrain edits.

- [Town banners](../docs/design/presentation/towns.md#town-screen) (ADR-844). Check both flags at each fort level and after capture. Verify the town emblem stays legible at the opening camera and the streets stay clear when a hero joins the garrison.
- [Outer cliffs](../docs/technical/geometry.md#outer-cliffs) (ADR-843). Check corner seams, the ornamental frame switch and camera submission counts after perimeter changes.

- [Guards and fallback riders](../docs/technical/geometry.md#map-pilot-levels) (ADR-842). Check both zoom directions after changing a rig or figure. Recheck the actor indices against the travel meshes.
- [Adventure object LODs](../docs/technical/geometry.md#regenerate-the-catalog-buffers) (ADR-837, ADR-838, ADR-839, ADR-840, ADR-841). Recheck both switches after changing a source mesh. Inspect exposed branches, shorelines, ground cover, gate emblems and inscriptions at travel zoom.

- [School shrines and warcry sites](../docs/design/adventure-map.md#magic) (ADR-825). After footprint edits, check the 24 models at both zooms. Verify random school selection in the editor and the resolved emblem in play.
- [Guard towers](../docs/papers/gothic-guards/README.md#guard-towers-at-travel-zoom) (ADR-823). Check the shields and book at 15 m with indicators on. Permanent gates keep their rings.
- [Creatures](../docs/technical/asset-pipeline.md#skinned-adventure-guards) (ADR-819, ADR-824, ADR-831, ADR-833, ADR-834, ADR-835). Compare [fitted motion](../tools/haven/README.md#motion) on both tiers. After changing a rig, remeasure foot contacts, check fast travel against a fixed floor grid and verify weapon grips and release frames. Check the wing flare, trailing limbs and coil clearance from the side and rear. Compare the melee follow-through and the 43 ranged releases at the same frames in both model tiers.
- [Town layouts and architecture](../docs/papers/town-models/README.md) (ADR-817, ADR-826, ADR-827, ADR-828, ADR-829, ADR-830, ADR-832). Check mist and local wisps, cloud lighting, ridge silhouettes, both dwelling choices, tier-five sightlines and castle and hall approaches. Inspect rooflines, entrances, window tracery, flame highlights and crystal reflections at both turn limits. Verify the [building and frame budgets](../docs/technical/geometry.md#town-screen-models) separately.
- [Shipped maps](../docs/content/shipped-maps.md#optional-routes-and-finds) (ADR-818). After site changes, compose all 16 recipes and run `ShippedMapFilesTests`. Check Mootmark and the Shattered Coast return paths.

## Open work

- [Geometry planning](../docs/technical/geometry.md#cell-budget-trial) (ADR-774). [Run the audit](../docs/technical/geometry.md#check-generation) before comparing vegetation and large landmarks. Keep intake checks unchanged and defer guards and artifacts. Check [current exceptions](../tools/geometry-exceptions.json) after mesh changes.
- Use [reusable assemblies](../docs/technical/geometry.md#reusable-assemblies) and preserve the [eight protected pairs](../docs/technical/asset-pipeline.md#nature-texture-tiers). Check blocked and walk-in approaches at travel zoom. The [site comparisons](../docs/papers/site-entrances/README.md) and [interactable review](../docs/papers/interactables-2026-12-28/README.md) are closed. Further work, including creature dwellings, needs separate plans.
- Investigate [map handover spikes](../docs/papers/native-map-detail-2026-12-22.md#large-map) and [battle entry stalls](../docs/papers/battle-scene-plan.md#isolated-entry-and-zoom-repeats). Measure [normal sight](../docs/technical/performance.md#game-timing) separately from dense stress tests. Check [painting and animated standby](../docs/technical/performance.md#editor-timing) independently.
- Measure tier-five and ability upgrade worth, playtest town prices and arena balance, and investigate prologue stalls on seeds 2, 4, 9, 12, 20 and 23. Border Watch's story remains provisional.
- Human checks remain for the sixteen maps, Ember March, prologue lessons, the editor's 15-minute first-use test, [physical controller input](../docs/papers/battle-scene-plan.md#battle-input-and-compatibility) and [translations](../docs/technical/content-authoring.md#languages).

## Agent workflow

Use [focused checks](../docs/technical/testing.md#choosing-checks), the [shared workflow](../docs/technical/agent-workflows.md#working-with-agents)
and [targeted lookup](README.md#targeted-lookup). Check the [research directory](../docs/papers/README.md)
before using older measurements. The [28 December handoff](completed/handoff-2026-12-28.md)
preserves model reviews, camera fixtures and reproduction notes.
