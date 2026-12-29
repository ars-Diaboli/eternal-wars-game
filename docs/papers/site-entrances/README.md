# Adventure sites at the edge of a visit

**Closed.** This comparison records the footprint work from the
[interactable model review](../interactables-2026-12-28/README.md).

The [inventory](sites.csv) covers 81 revised models and 1,564 placements on 16 shipped
maps. It lists both masks, the number of blocked tiles, mirror support, triangle counts
and geometry checks. Placement counts use each saved object's definition. Generated
games and test maps are outside those counts.

![Crypt, windmill, ore warehouse, tavern, university and keep under matched light](comparison.webp)

Each pair uses the same scale, camera and lighting. Look at how much of the approach
the roof and walls occupy. The crypt vault ends just behind its steps. The mill hoist
sits above the grain sacks. A door and two lamps bring the university entrance out from
under its roof. The keep lowers a timber bridge over the approach.

## What makes the biggest difference

1. **Deep central recesses.** Look first at the keep, crypt and university. A gap as wide
   as the rider breaks the outline between the two wings. A projecting gatehouse,
   barrel vault or porch joins the two sides. The churchyard's low iron gate still
   reveals the path beyond it. The training courts retain open fighting floors.
2. **Work yards and smaller corner sites.** Check the windmill (26 placements) and
   ore warehouse (23). The six warehouses share a three-bay plan with a roofed
   loading platform and distinct stock. Keep the corner beside the platform open.
   The market and inn use two bays, with the scales and great cask visible from the road.
3. **Small, frequent landmarks.** The magic well (69), tree of knowledge (68),
   learning stone (67), mineral spring (64) and garden of revelation (62) account
   for 330 placements. Follow the bucket, book, runes, water and garden arch to
   locate the visit. Keep open water visible between the stones.
4. **Shared variants and one-cell barriers.** Check all four tent, window and border
   colours. A key, eye or shield must remain visible from a turn. A barrier across
   the back of a removable guard leaves the old rider position between the posts.
   The prison's lock faces out across a short stone landing.

## Ground plans

The [site fit](../../technical/asset-pipeline.md#site-entrances) implements the footprint
decision in ADR-803. The same mesh and its two distance levels serve both map generations.
Making the building shallower on a walk-in map leaves room for the rider while keeping the
old coordinates, interaction rules and model identity intact.

![Footprints over the previous and revised models and the older walk-in fit](plans.webp)

Gold marks the current blocked interaction cell. Cyan marks a walk-in visit. Hatching
marks open ground. The first two columns compare the meshes on today's grid. The last
column uses the revised mesh on the original grid. The [fit rules](../../technical/asset-pipeline.md#site-entrances)
also apply after reflection. An older two-row building can look shallower because its
entire front row is reserved for the visitor.

| Legacy mask | Current mask | Models | Examples |
|---|---|---:|---|
| `BB/BV` | `BB/BA` | 23 | Windmill, stables, tents |
| `BBB/BVB` | `BBB/BAB` | 18 | Crypt, keep, university |
| `BB/BV` | `B/A` | 9 | Spring, magi windows, warrior's tomb |
| `BB/BV` | `BBB/BA.` | 6 | Warehouses |
| `BB/BV` | `A` | 5 | Well, fountains, rally flag, learning stone |
| `V` | `A` | 5 | Removable border and quest guards |
| `BV` | `A` | 4 | Combat place, prison, sign, lean-to |
| `BBB/BVB` | `BB/BA` | 3 | Imp cache, marketplace, tavern |
| `BB/BV` | `BBB/BAB` | 3 | Arena, colosseum, library |
| `BB/BV` | `BB/AB` | 2 | Garden of revelation, Marletto tower |
| `B/V` | `A` | 2 | One-way portal entrance, obelisk |
| `BBB/BVB` | `BBB/BBB/BAB` | 1 | Dragon city |

Of the 100 definitions with a walk-in predecessor and a blocked interaction today,
18 mines and deposits already use the full working yard with the older approach outside
it. Pandora's Box already fills its tile. Those meshes remain in place. Permanent gates
need through lanes, and spell shrines retain their walk-in approaches. Creature dwellings
are outside this review.

## Camera and geometry checks

![Visiting the crypt at travel zoom and close up on current and older layouts](rider.webp)

These are game-camera crops at 2560 × 1440. The left and middle visits are adjacent.
The rider on the right stands inside the older footprint. The flag can overlap the
roof in projection. The rider and horse remain visible. Inspect the mirrored warehouse
alongside its stock with the editor grid enabled. Harvest Vale provides a crowded
riverbank example beside the water wheel.

The shared stone and timber finishes carry darker damp courses, rain streaks and
patchy lichen. Product colours, moving sails and paddles, water and glow keep their
own material treatment. Regenerating the 81 source meshes reproduced the installed
files byte for byte.

| Measurement across one of each revised model | Result |
|---|---:|
| Previous full geometry | 510,019 triangles |
| Revised full geometry | 619,085 triangles |
| First reduction | 557,233 triangles |
| Second reduction | 447,263 triangles |
| Current intake, quarter-cell trial or 2 px² review flags | 0 models |
| Silhouettes outside the one-pixel tolerance | 0 of 486 comparisons |

The [geometry review](../../technical/geometry.md) uses 160 and 50 pixel silhouettes at
−45°, 0° and +45°. Each model has two distinct reductions. The totals count each model
once, independent of how often it appears on screen. The camera checks cover the game, mirrored
editor placements and generated connections. All three applications verified the
108 entries of the site geometry family.
