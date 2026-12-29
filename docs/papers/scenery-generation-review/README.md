# Town scale and village spacing

[Compare 12 actual map views](index.html) · [11 applied fits](../scenery-town-scale/recommendations.csv) · [16 shipped maps](shipped.csv) · [48 generated pairs](generated.csv)

**Keep the new sizes. Give ovens and straw a stronger connection to the places that use them.**
At Saffron Gate the clay house now fits below the fork without touching the next roof in projection.
At Thornwall the byre leaves a clearer strip beside the barn. The larger crowns make field edges
more continuous at Reedmere, where the road and town entrance remain easy to follow.

The gallery uses the Godot game camera at travel and close zoom, with the same focus, daylight,
reveal and hidden interface. Nine shipped locations use the actual map layouts with opening messages
suppressed. Three generated locations compare identical template and seed settings across versions.
Placement can change between generations. Other assets were being edited in parallel, so use the
scenery and roads as reference points.

## What changed

All eleven selected fits are live. The clay house, straw rick, oven, corbel huts, burned byre
and oak longhall lose blocked cells. The well, covered wagon and dovecote shrink within their
existing masks. The Haven and Inferno workshops grow within two-by-two yards. Across the shipped
maps 155 placements use these fits, including 115 that release a total of 375 blocked cells.
The 10% living-tree increase applies after fitting, including separately authored tree obstacles
and orchards. Dead trees and mixed rock or building assemblies keep their own scale. Root flares,
low branches, orchard fencing and ground cover were adjusted where necessary.

| Mesh | Previous triangles | Current | Budget used |
|---|---:|---:|---:|
| Village oven | 10,035 | 9,994 | 10,000 |
| Covered wagon | 6,266 | 5,890 | 6,000 |
| Counterweight well | 7,130 | 5,994 | 6,000 |
| Straw rick | 5,994 | 3,993 | 4,000 |

The rick uses the tighter one-cell planning budget. The wagon uses fewer canvas facets so alternate
loads keep the same wheels. The geometry audit reported no new overages. Eight changed meshes have
rebuilt detail levels. Godot checked the 641 obstacle models in each of the three apps.

## Where the generator needs attention

Using each of the 12 templates at its default size and player settings, normal monsters and seeds
1–4, 45 of 48 pairs changed at least one scenery anchor or definition. Six Banners seed 3 went from
attempt 0 to 1. It was the only pair with changed non-scenery definition or position sets.
The new footprints change which gaps accept each piece. The generator still gives hamlet and
farmyard groups the same weight and local limits. Its [placement rules](../../../src/Core/EternalWars.Core.Generation/SceneryPlacer.cs)
allow multiple pieces but do not require a supporting building.

| Across 48 exports per version | v44 | v45 |
|---|---:|---:|
| All scenery placements | 75,985 | 76,198 |
| Tree and forest placements | 9,043 | 9,127 |
| Hamlet and farmyard placements | 1,565 | 1,572 |
| Placements from the eleven fits | 129 | 238 |
| Of those, isolated | 84 | 125 |
| Ovens / isolated ovens | 3 / 2 | 50 / 25 |
| Straw ricks / isolated ricks | 25 / 11 | 84 / 35 |

A piece counts as isolated if no other hamlet or farmyard footprint on that level lies within
two clear tiles on both axes. The check uses bounding rectangles, with a single cell fallback
for unlisted variants. It excludes interactable towns and services. The isolated share of the
eleven fits fell from 65% to 53%, yet the absolute number rose. The problem is which props fill
small spaces. Total rural placements rose by just seven.

1. **Prioritize context for ovens.** In [Duel seed 3](oven-duel.jpg) the stream, road and nearby
   town support the bakehouse. In [Mirror Duel seed 1](mirror-duel-1-near.jpg) it backs directly
   onto a desert cliff. Prefer a house, town, mill or market within a short walk. Use scrub or
   stone for leftover cliff pockets. Keep a road alone sufficient for carts and wells.
2. **Build the yard around a working building.** In [Three Crowns seed 2](three-crowns-2.jpg)
   the smaller stack and hay hurdle read well beside the barn. Give ricks priority beside fields, barns or
   fenced yards. Check paired seeds for repeated ovens before changing overall rural density.
3. **Keep the authored Village and agricultural scene lists.** In the [composer](../../../tools/EternalWars.Tools.Maps/Scenes.cs)
   try placing the primary roof first, then the equipment facing the same lane. Keep one clear
   tile around gates. Avoid filling every new opening with props. These are review recommendations.
   No composition or weighting changes were applied.

## Shipped map decisions

- **The Crownlands needed a correction.** Smaller masks let Red and Orange reach more treasure
  within three days. Purple stayed at 68,950, below the new minimum of 69,756.25. Move the
  [oven](check-red.jpg) from (109,18) to (109,19) and the [longhall](check-orange.jpg) from
  (24,99) to (25,99). Both moves are applied within the old yards. They restore Red to 103,700
  and Orange to 86,550, with all six three-day totals back at their previous values.
- **Three new spacing flags merit local judgment.** The [Harvest Vale byre](check-byre.jpg)
  at (21,0) works as a ruin at the edge of the map. The [Crownlands rick](check-the-crownlands.jpg)
  at (13,114) sits in a clearing between farm buildings. Leave both. The [World’s Edge rick](check-worlds-edge.jpg)
  at (77,124) sits beside a busy junction. On the next village pass, try moving it toward the
  field to the east while preserving the gate approach.
- **Keep the remaining anchors.** The Singing Stones still reads as a rocky settlement at
  Drumhollow. Its two shepherd huts at Sealskin Bay benefit from the extra visible snow.
  The larger canopies call for a road visibility check before adding more trees to Riverlands.

## Verification and limits

All 6,326 .NET tests and eight focused asset tests passed. All 16 maps passed shipped checks.
The stricter map report still carries 13 pre-existing fairness advisories. A separate simulation
ran 72 maps through 14 days with zero failures. All 12 template density checks met their targets
over 20 maps each. Twenty Crownlands runs reached day 29 with zero refused commands. Red and Orange
each lost once by then. All games were still underway, so this does not establish final win rates.
The capture logs contain existing texture UID fallback warnings. No game camera errors were reported.
