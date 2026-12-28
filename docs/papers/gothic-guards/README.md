# Removable guards and prisons

## Guard towers at travel zoom

![Four Border Guards and the Quest Guard shown as paired posts and as towers at 15 m](towers.webp)

At 15 m the square battlements frame the keyhole shield. The book and quill distinguish
the Scribe’s Tower from all four Border Guards. The game camera uses the same position
for each pair at 2560 × 1440. Each tower occupies one interaction cell (ADR-823).

## Paired posts and prison study (ADR-800)

![Six adventure sites before and after the rework, with a camera turn and all three travel presets](comparison.webp)

The game camera shows the original models and the ADR-800 designs at 7 m, a 45° turn and the
three quality presets at 15 m. The crops preserve the output pixels. High and Medium
use 2560 × 1440. Low uses 1280 × 720 with an internal scale of 0.75. The comparison
uses the same grass clearing in daylight, with ambient wildlife enabled.

## What to look for

- **Border guards.** The lantern identifies the colour from the side. The shield repeats
  it around the keyhole. Compare the red triangle, blue square, black decagon and green
  hexagon. From a distance the gilt edge helps separate the black shield from its post.
- **Quest guard.** Look for the pale writ, red seal and pitched lantern hood between
  the two posts. At 720p the parchment is easier to distinguish than the seal.
- **Prison.** The open crown reveals the floor through the roof. Follow the paving east
  from the brass lock to the visit. The lock sits in shadow at the default angle and is
  clearer after the camera turn. The lifting eye and cage outline carry at longer range.

## Geometry and materials

The three geometry levels switch with distance independently of the texture preset.
The first reduction targets 1,600 triangles for a guard and 3,200 for the prison.
The last column measures full-mesh triangles below 2 px² at 1440p travel zoom.

| Site | Previous full | Full | Middle | Far | Full cap | Below 2 px² |
|---|---:|---:|---:|---:|---:|---:|
| Red guard | 984 | 1,528 | 1,432 | 1,336 | 6,000 | 41.01% |
| Blue guard | 1,008 | 1,544 | 1,450 | 1,356 | 6,000 | 41.43% |
| Black guard | 1,152 | 1,640 | 1,492 | 1,348 | 6,000 | 42.28% |
| Green guard | 1,056 | 1,576 | 1,476 | 1,374 | 6,000 | 41.20% |
| Quest guard | 1,136 | 1,672 | 1,482 | 1,244 | 6,000 | 38.26% |
| Prison | 2,262 | 3,092 | 2,800 | 2,500 | 10,000 | 45.44% |

All 36 silhouette comparisons fit the existing tolerances at −45°, 0° and +45°
for 160 px and 50 px views. The game used the [shared surface maps](../../technical/asset-pipeline.md#guards-and-prisons)
at 1024 px on High and Medium and 256 px on Low. The lit glass and amber marker
remain separate. The placement checks cover the hero's passage between the posts
and the eastern prison approach across the permitted rotations.
