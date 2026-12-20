# Low forest rendering on the integrated Radeon

Godot 4.8 .NET, Vulkan Forward+, Ryzen 7 7700X integrated Radeon, optimized debug
build, Low with Auto, VSync off. Output was 1280 × 720 and the scene stayed at
960 × 540. The [four changes](../technical/geometry.md#low-forest-rendering)
preserve geometry, shadow reach and the preset scale.

## Revealed forest

One matched control and one optimized run. Each distance had 36 settling frames
and 48 measured frames. Times use elapsed wall time and live GPU timestamps.
The 24 Hz step controls animation. Other Godot processes were open. These local
samples show the size of the change and need repetition on idle hardware.

| Camera | Mean FPS before → after | FPS gain | Mean frame ms before → after | GPU median ms before → after | Still needed for 20 FPS |
|---|---:|---:|---:|---:|---:|
| 7 m | 11.25 → 13.65 | 21.3% | 88.90 → 73.27 | 87.98 → 72.17 | 23.27 ms |
| 15 m | 11.00 → 12.89 | 17.2% | 90.92 → 77.56 | 89.69 → 76.43 | 27.56 ms |
| 28 m | 9.92 → 12.24 | 23.5% | 100.83 → 81.67 | 99.91 → 80.73 | 31.67 ms |

| Camera | Visible primitives before → after | Shadow primitives in both runs | Total draws in both runs |
|---|---:|---:|---:|
| 7 m | 1,917,926 → 1,561,694 | 2,892,680 | 328 |
| 15 m | 2,409,636 → 2,238,580 | 1,875,014 | 373 |
| 28 m | 2,351,766 → 2,351,766 | 1,853,128 | 379 |

The whole forest fits at 28 m. The camera test then saves no geometry. Fog alone
reduced the wide view from 100.83 to 88.84 ms. The same test took 90.14 ms at
7 m and 89.27 ms at 15 m, within roughly 2 ms of the control. Earlier isolated
trials measured about 9–10 ms saved by sharing wind and 10 ms at close zoom
from separating and ordering tree batches. Those trials preceded concurrent
terrain edits. The table uses the repeated pair with identical shader and
assembly hashes. An intermediate run with a terrain shader error was discarded.

Reported video memory increased by about 15.6 MiB, mostly for the one-shot HDR
fog viewport. The root viewport draw counters exclude work in the small wind
viewport. Use the elapsed frame times for the combined result.

## Visual checks

With the same seed and camera path, compare the 930 × 510 map area starting at
(120, 35) to exclude the live FPS display and HUD. The mean absolute RGB error
was at most 0.0053 on a 0–255 scale. Pixels with any channel changing by more
than eight numbered 49, 105 and 53 of 474,300 at 7, 15 and 28 m. After panning
there were 14. The cinematic crop matched exactly. Inspecting the views and
close crops showed matching canopy gaps, shadows, hero, clearing, star field
and cliff mist. Minor pixel differences remain from the half-float caches.

The live wind check counted 543 slots with 490 reused between colour and
shadow passes. Peak vector error against the original shader was 0.000031 in
normalized bend units. Both samples used the same shader clock. The wind
changed over time and the cinematic view disabled both caches.

## Normal sight

Run the [game probe](../technical/development.md#game-timing) with the normal
256 × 256 and dense 192 × 192 maps, seed 1. This checks play with the changes
enabled. Only the matched forest runs above isolate the performance impact.

| Map | Zoom | Idle FPS | Pan FPS | Pan p95 ms | Start ms | Worst switch ms |
|---|---:|---:|---:|---:|---:|---:|
| Normal | 7 m | 124.9 | 79.8 | 29.4 | 6378 | 354.6 |
| Normal | 15 m | 114.2 | 66.2 | 29.7 | 4365 | 216.6 |
| Normal | 28 m | 104.4 | 55.6 | 28.9 | 4649 | 205.2 |
| Dense | 7 m | 144.2 | 86.0 | 19.2 | 3926 | 232.5 |
| Dense | 15 m | 132.8 | 71.5 | 22.7 | 3488 | 231.9 |
| Dense | 28 m | 124.0 | 61.3 | 23.6 | 4494 | 261.4 |

All six runs passed. Across 720 idle frames and 1,800 panning frames there
were no frames over 50 ms. All 48 handovers took less than 400 ms.

## Reproduction

Follow the [forest procedure](map-adaptive-2026-12-20.md#reproduction) with
`--output-720p` after `--` and separate output folders. For the control also
pass `--legacy-tree-submission --legacy-tree-wind --legacy-edge-fog`.
For the optimized run replace the three switches with
`--compare-forest=<absolute control folder>`. Inspect the PNGs and compare
`times.csv` for both runs. To isolate one feature, omit only its legacy switch.
Run [tree-wind.gd](../../tools/tree-wind.gd) in place of map-adaptive.gd to
check the cached wind and cinematic fallback. Repeat with Fsr2 and
`--expect-fsr2` to check the motion-vector fallback.
