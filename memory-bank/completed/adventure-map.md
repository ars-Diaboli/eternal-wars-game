# Adventure map delivery history

- [x] Save and restore plans for every player and hero (ADR-772).
- [x] Keep a destination per hero and resume the remaining route across turns (ADR-771).
- [x] Click the map or press Escape to stop walking or land ahead during Fly (ADR-770).
- [x] Impassable rock blocks local sight and Dimension Door (ADR-765).

## Phase 1: Adventure map ✅
Pathfinding with day markers, click-to-move, data-driven map objects, resources and mines, pending decisions, fog of war with refog
(ADR-031), minimap, `MapEditorSession` with undo and `MapValidator`, two levels, meeting heroes and teams (ADR-027, ADR-032), terrains,
gates (ADR-026), roads (ADR-024), terrain catalogue; Godot: 3D world view, new-game screen, exchange, decision prompts, hero / town lists,
minimap, editor UI, 2D harness.

- [x] Shape meadows, dunes and snowdrifts, layer cliff faces and add rock shelves, scree and shallow fords (ADR-609).
- [x] Show wakes and shallows, with occasional low timber and stone bridges on existing roads (ADR-614).
- [x] Animate mill sails, waterwheels, millraces, chimney smoke and cloth in hamlet yards (ADR-618).
- [x] Soften cast shadows and separate distant terrain with skylight and aerial perspective (ADR-621).
- [x] Blend cliff rims along the shoreline and break steep faces into weathered ledges (ADR-622).
- [x] Grow grass and trailing vines across open ground, fit litter to each habitat and keep single-cell clutter under 1,000 triangles (ADR-623).
- [x] Join forest canopies across scenery pieces and taper mountain shelves into foothills (ADR-624).
- [x] [Ground cover plan](../../docs/design/ground-cover-plan.md) phase 1. Group plants in colonies and vary grass silhouettes by habitat (ADR-625).
- [x] Ground cover phase 2. Fit vegetation to slopes, roads, woods, rocks and banks (ADR-625).
- [x] Ground cover phase 3. Trace low roots, branches and debris across open cells (ADR-625).
- [x] Ground cover phase 4. Shade soil beneath vegetation and vary dampness and wear (ADR-625).
- [x] Ground cover phase 5. Give dry, coastal, frozen, volcanic, cursed and underground terrain local detail (ADR-625).
- [x] Smooth the waterline on flat beaches and fade the sea into the outer bank (ADR-626).
- [x] Show damp ground through darker hollows and moss along peat channels (ADR-629).
- [x] Replace adventure-site placeholders with visitable buildings and eight town exteriors based on the faction paintings (ADR-627).
- [x] Offer fourteen reusable [landscape stamps](../../docs/design/tools.md#editor-stamps) including a working landing and an abandoned fishery (ADR-631, ADR-738).
- [x] Connect known entrances with worn paths and add junction wear, drifting snow and sand, roadside markers and retaining stones (ADR-632).
- [x] Show downhill currents, rapids, waterfalls, coastal outlets and sheltered water plants (ADR-634).
- [x] Vary regional landscapes and give dwellings, markets and taverns faction architecture (ADR-635).
- [x] Use geography to shape terrain, river courses, roads, settlements, resource sites and scenery on random maps (ADR-637).
- [x] Light nearby surfaces from buildings and crystal seams, animate hot stone, wheel spray, petals and shrine motes (ADR-639).
- [x] Pan environmental sounds with the adventure camera and blend nearby sites with the explored landscape (ADR-641).
- [x] Show courtyard growth, animated mine handovers and temporary traces of witnessed travel and battles (ADR-645).
- [x] Direct whole river branches towards a shared outlet, including confluences, rock wakes and falls (ADR-646).
- [x] Ease adventure camera movement, keep the rider visible through trees and add cinematic and screenshot modes (ADR-654).
- [x] Localize showers, drifting snow, sun shafts, dust, heat and cold-water mist (step 17, ADR-659).
- [x] Reflect visible banks and add submerged plants, debris, contact ripples and broken ice (step 18, ADR-659).
- [x] Environmental storytelling and terrain scars (step 19, ADR-667).
- [x] Apply regional weathering to buildings and yard materials (step 20, ADR-661).
- [x] Fit groups from landscape stamps to generated settlements, mines, landmarks and roads (step 21, ADR-661).
- [x] Match fords, bridges, verge drains and wayside shrines to roads and known settlements (step 22, ADR-669).
- [x] Vary erosion, rock formations and drifting snow by region (step 23, ADR-662).
- [x] Add restrained site machinery, coastal beacons, natural motion and mine regrowth (step 24, ADR-667).
- [x] Keep obscured targets and routes legible and soften rendering transitions (step 25, ADR-662).
- [x] Check biome and showcase images, architecture and dense scene budgets (step 26, ADR-662).
- [x] [Ground cover phase 6](../../docs/design/ground-cover-plan.md#6-environmental-motion). Grass recovery, different stem rhythms, drifting leaves, floating water plants and insects (ADR-717).
- [x] Choose cliffs and mist or an ornamental frame at the explored map boundary (ADR-610).
- [x] Give the map boundary three-dimensional rock faces and drifting mist below the lip (ADR-612).
- [x] Shape a single deep cliff with attached rock outcrops (ADR-613).
- [x] Blend snow and other ground into exposed stone at the map rim (ADR-630).
- [x] Render volumetric mist along the explored cliff edge (ADR-616).
- [x] Roll cloud banks around fractured rock shelves at the map edge (ADR-617).
- [x] Vary cloud heights and feather the outer edge into the sky (ADR-619).
- [x] Drift wisps across the cliff faces at different heights (ADR-620).
- [x] Blend fixed sites and scenery into terrain, keep collectables on natural ground and dress hamlet yards in game and editor (ADR-605).
- [x] Winter cover follows fixed buildings, mines, deposits and landmarks while leaving pickups and guards clear (ADR-606).
- [x] Snow and ice dress nature models in snow, with conifers and denser treeline stands on snowy maps (ADR-604).
- [x] Working mines, abandoned mines and deposits have compact 3×2 workshops, ruins and exposed seams with passable outside entrances and optional neutral guards (ADR-599, ADR-603).
- [x] The sawmill has a moving frame saw, occasional sawdust, drying racks, a log ramp and a stationary ruined counterpart (ADR-607).
- [x] Animate the other five working mines, abandoned sites and deposits. Hide smoke behind fog of war (ADR-611).
- [x] Working and abandoned mines and deposits expose more stock at both 15 degree viewing angles, with polished gold on coins and seams (ADR-608).
- [x] A map garrison's sight changes hands with its flag, and the loser still sees the flag fall (ADR-520, MAP-38).
