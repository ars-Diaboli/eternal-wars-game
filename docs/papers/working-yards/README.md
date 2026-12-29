# Working yards in villages and on random maps

[Compare the actual game views](index.html) · [Results for each template and seed](pairs.csv) · [Original recommendations](../scenery-generation-review/README.md)

The best example is [Deep Roots before](deep-roots-4-near-before.jpg) and [after](deep-roots-4-near-after.jpg).
The mill has a bakehouse on one side and straw by the granary on the other. The road below
remains visible. At [Longacre](west-near-after.jpg), moving a single stack away from the bend
gives the town a clearer entrance.

## Random maps

Each pair uses the same template, default size and player count, normal guards and seed.
The sample covers seeds 1–4 for each of the 12 templates. Repeat exports of all 48 version 46
maps were byte-identical. In 47 pairs, the set of non-scenery positions and definitions also
matched version 45. Six Banners seed 3 accepted attempt 0 instead of attempt 1 after the stamp
change, producing a different layout. Existing saves retain their generated maps.

| Count across 48 maps | v45 | v46 |
|---|---:|---:|
| Communal ovens | 50 | 35 |
| Ovens outside a suitable settlement | 38 | 0 |
| Straw ricks | 84 | 65 |
| Ricks outside a working yard | 51 | 0 |
| Close pairs of the same prop | 5 | 0 |

The [working yard rule](../../design/random-maps.md#free-paths-and-obstacle-fill) checks the
nearest suitable occupied cell on the same level. This is a stricter test of purpose than
counting any nearby rural prop, as in the previous review. It includes towns, mills and
markets where appropriate. It measures tile distance, so it cannot tell whether a river or
cliff separates two buildings. A small bakehouse can also plausibly stand by a road without
another building, as in [Duel before](duel-3-near-before.jpg). The new rule opts for a
[rocky bank](duel-3-near-after.jpg) there.

## Shipped layouts and recipe builds

| Shipped location | Applied change |
|---|---|
| World’s Edge, Longacre | Moved the rick from (77,124) to (80,125) beside the granary. |
| World’s Edge, river mouth | Replaced the isolated oven at (103,100) with shoreline bushes. |
| Glacier Crown, Hoarfrost | Replaced the rick at (8,66) with a heather circle on tundra. |
| Riverlands | Replaced the stack at (51,75) on the riverbank with a bush. |

All other shipped placements remain intact, including the two earlier Crownlands access fixes.
The tighter automatic rule would also flag 16 stacks and one oven on shipped maps. Those are in
authored clusters, including larger farm plots and winter settlements. They were reviewed against
the surrounding object lists and kept. No extra trees were added along the Riverlands roads.

The [map composer](../../technical/map-composing.md) places the main roof first and groups
equipment along its lane. The Riverside village stamp brings straw and the drying rack beside
the windmill. The previous recipe builds reported 39 missing or incompatible scenery placements.
Reserving named plots before scatter resolved 30 of them. Nine recipe anchors moved in
Barrowlands, The Old Wood and The Singing Stones. All 16 recipes now compose without placement
problems. The two recipe examples in the gallery are scratch builds, separate from the shipped
files. Recipe builds still have 24 advisory fairness flags and would need a balance review
before replacing shipped maps wholesale.

## Verification

- All 6,329 .NET tests passed, including connectivity, balance, generator snapshots and footprint
  exchanges. The repository guard passed.
- All 16 shipped files passed the map checks. Their 13 stricter fairness advisories are unchanged.
- All 72 generated-map simulations passed across 12 templates for up to 14 days. Each template
  also met its density target over 20 maps.
- World’s Edge, Glacier Crown and Riverlands ran for four weeks on seeds 1–20 each. The AI
  refused zero commands. All 60 games remained in progress at the cutoff, so these runs establish
  early playability only.
- The gallery shows 12 matched Godot camera positions, each at travel and close zoom. Opening
  messages were suppressed in scratch copies, with the interface hidden and the map revealed.
  Capture logs contained existing texture UID fallback warnings and no errors.
