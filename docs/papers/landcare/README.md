# Seasonal farms and terrain contact

[Ten models from above and from the side](farms.webp) · [Orchards and harvest fields in play](orchards.webp) · [Terrain comparisons](terrain.webp) · [Slopes on High and Low](travel.webp)

## Reading a farm from the map

Harvest Vale is waiting for the first frost. Applewick has russet apples, wind-bent
pear trees and fallen fruit. The barley near the mill lies in windrows. One patch
of wheat has fallen in a storm. In Barrowlands, suckers grow below a split trunk
and weeds spread through broken rails. Riverlands pairs young barley with taller rye.

| Editor scenery | Footprint | Shipped placements |
|---|---|---:|
| Apple tree in blossom | 2 × 2 | 12 |
| Wind-bent pear tree | 2 × 2 | 23 |
| Russet apple tree | 2 × 2 | 9 |
| Neglected orchard tree | 2 × 2 | 8 |
| Spring barley shoots | 3 × 2 | 9 |
| Green rye field | 3 × 2 | 8 |
| Storm-flattened wheat | 3 × 2 | 6 |
| Cut barley in windrows | 3 × 2 | 4 |
| Gleaned field with sheaves | 3 × 2 | 4 |
| Overgrown croft | 3 × 2 | 5 |

The [map art guide](../../design/presentation/adventure-map.md#adventure-map-readability)
covers placement and seasonal grouping. The stages are fixed when the map is authored.
All ten are ordinary blocked scenery. Map authors can rotate and mirror them.

## Ground contact

Both the ground and the object use the same metre-scale pattern and
[terrain weights](../../../src/Core/EternalWars.Core.Domain/Presentation/SceneryContact.cs).
The terrain pass reads the visible scenery footprint and the local terrain blend.
The model pass reads the height and colour of the relief, then samples the adjacent
page of the same image within 0.35 tiles of contact. The added page takes eight
bytes per half-tile sample, about 0.64 MiB per 144 × 144 level. It holds no object
data. The green channel of the fog reach image gates both pages for scenery.
It checks the immediate neighbours that can supply half-tile samples. The red
channel keeps the three-tile radius used for fog blur. Either a clear tile or
a remembered one can supply contact. Even one partially hidden contributor
keeps that part of the model on the coarse fit.

Follow the roots and low ledges in the [terrain crops](terrain.webp). The wet
line on a stilt follows the water surface. Ground moisture affects colour and
roughness. Sand gathers lower than moss. Snow fills the sheltered base of rocks
while the existing winter treatment handles roofs and crowns.

Field beds use the local slope. At the young barley in The Crownlands (107, 56),
the difference between that plane and the highest sampled part of the ground
reached 0.60 tiles. Within explored terrain each stem follows the surface by up to
0.65 tiles before wind is applied. The same displacement limit expands culling
bounds. Fields keep native shadows. The [travel comparison](travel.webp)
shows why the blur radius is too wide for this check. On The Crownlands it
left most of a barley bed below the hill. Compare both plots beside the
rider with the local check on High and Low.

## Checks

The [map comparison](comparison.csv) uses the [natural scenery sample](../wild-scenery/README.md)
as its baseline. Of 18,454 scenery placements across 16 shipped maps, 88 changed
definition on eight maps. All object IDs, positions, occupied cells, terrain, roads,
events and map overviews stayed the same. No map gained nearby repeats or increased
its total full-detail geometry.

The 48 generated maps from the same 12 templates and four seeds match their
version 42 files byte for byte. The ten new definitions are available to authors
without entering the random scenery draw.

| Shipped maps | Earlier | Revised |
|---|---:|---:|
| Distinct scenery models | 1,045 | 1,055 |
| Matching model groups within three tiles | 356 | 307 |
| Triangles at maximum detail | 118,674,420 | 118,579,012 |

The [brief](brief.csv) gives fitted estimates at 2560 × 1440. The [measured levels](levels.csv)
total 52,890, 50,402 and 41,397 triangles for one copy of each new model. All ten
pass the intake and 2 px² checks. All 60 paired views at 160 and 50 pixels stay
within the silhouette tolerances. The plots share the timber wagon's Fieldwork
atlas and use the existing 1024 / 512 / 256 texture selection. No new texture
files are needed. See the [staging commands](../../technical/geometry.md) for rebuilding.
These are asset and map counts. Frame time depends on the view and graphics settings.
