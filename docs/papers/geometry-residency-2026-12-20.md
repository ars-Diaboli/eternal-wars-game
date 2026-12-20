# Scenery sampling and texture memory · 20 December 2026

**Keep the resident mip chains.** The current sampling limits preserved the nearby copies
and cost no extra draws or texture allocation. Replacing chains saved memory while every
copy was distant, but raised peak allocation and repeatedly stalled the submitting thread.
Keep the pilot at its current size pending the [performance checks](../technical/geometry-plan.md).

## Foliage and movement

The three affected conifers use the static scenery shader. Reinstating their imported
materials, then matching the imported linear mip filter on all three static samplers,
each reproduced the [162 original poses](geometry-rock-2026-12-19/pilots.csv) and
[32 switches](geometry-rock-2026-12-19/switches.csv) with the original geometry on the
RX 7900 XT. The difference was already present at full detail. Keep the frozen references
and the separate wind shader's filtering.

The measurements below use the shared workspace's revised opaque indices and static
filter. The fixed views submitted 805,317 triangles against the original 1,152,194,
passing the 30% checkpoint. The [sampling probe](../../tools/geometry-residency.gd)
held geometry constant between uncapped and capped copies of all eight adaptive meshes.
At 6, 16 and 40 m, three yaws and both 1080p and 1440p, all 144 pairs per adapter had
identical silhouettes. All 51 full-detail pairs matched pixel for pixel. Shading changed
in 12 views, three of Spruce Bowl and nine of the boulder. No needles disappeared.

A separate RX 7900 XT sweep moved each model from 165.25 to 35.25 projected pixels and
back in 1 px steps at 1440p, with and without winter finish. All 4,192 frames submitted
the expected geometry for their texture limit. Each of the 16 sweeps switched at 149.25,
44.25, 50.25 and 160.25 px. In the frames around each cut, the conifer gaps, dead
branches, arch opening and snow line remained recognizable. Fine twigs were difficult
to resolve at overview zoom. The hero, chest and guard remained distinct in the game
grove and fog captures. These isolated pairs do not measure moving shadow edges.

## Mixed batches

Godot 4.8 .NET, Windows, Forward+ Vulkan. Each row of a 1536 × 864 view shows the
same fitted tundra mesh at all three levels. Nine batches share nine surface materials
and 24 texture resources. Hold the geometry fixed and alternate native filtering with
1024 / 512 / 256 px limits. The full-detail column remained pixel-identical while the
other columns changed. Every measured frame submitted 27 draws and 202,073 triangles.

Three pairs per experiment, 48 warm-up frames per sample and 120 recorded frames.
The [summary](geometry-residency-2026-12-20.csv) pools 360 frames per mode. GPU times
cover the test viewport. Frame time includes the process and presentation. Other work
was active on the machine. A contended integrated repeat reached 90 ms native frame p95
and is excluded from timing comparisons. It reproduced the memory deltas. Treat timings
as diagnostic, with no speedup claim.

| Adapter | Native GPU p50 / p95, ms | Capped GPU p50 / p95, ms | Peak texture bytes in either mode |
| --- | ---: | ---: | ---: |
| RX 7900 XT | 0.152 / 0.180 | 0.156 / 0.169 | 260,979,536 |
| Integrated Radeon | 4.121 / 4.731 | 4.216 / 4.547 | 323,960,096 |

## Synchronous replacement experiment

Stage compressed mip chains once outside timing (14 DXT1, two DXT5, eight RGTC RG).
Keep the original imports alive in both arms. Load a second set from the file cache and
bind it to the same materials. The resident control uploads once per run and changes
only the limit. The replacement path reads and uploads changed mip tails at 256 → 512 →
1024 → 256 → 1024 → 512 px, holding each for 20 frames. This models all copies changing
demand together. A single nearby user still requires full detail for a shared texture.

Godot texture allocation above the native baseline, in bytes. Settled values use the
last frame of each hold. Peaks include overlapping lifetimes visible at frame boundaries.
The integrated adapter uses shared memory. These counters do not measure physical VRAM
page residency.

| Adapter | Resident | Settled at 256 | Settled at 512 | Settled at 1024 | Replacement peak |
| --- | ---: | ---: | ---: | ---: | ---: |
| RX 7900 XT | 11,444,224 | 1,033,472 | 4,145,152 | 11,444,224 | 13,828,096 |
| Integrated Radeon | 13,369,344 | 1,429,504 | 4,411,392 | 13,369,344 | 15,814,656 |

| Adapter | Resident frame p95 / p99, ms | Replacement frame p95 / p99, ms | Worst switch after first load, resident / replacement, ms |
| --- | ---: | ---: | ---: |
| RX 7900 XT | 2.345 / 7.896 | 3.739 / 7.636 | 0.074 / 7.079 |
| Integrated Radeon | 16.148 / 18.140 | 16.179 / 17.390 | 0.042 / 6.821 |

A second RX run reproduced all four memory deltas. Frame p99 was 0.943 ms for resident
and 4.539 ms for replacement. The variation between runs makes the allocation and
upload counts more useful for this decision than small timing differences.

Across three runs per adapter, resident reads totalled 31,983,504 bytes in 72 uploads.
Replacement read 83,307,072 bytes in 396 uploads. Both returns to 1024 px restored the
full image on the first rendered frame in a separate readback check. The synchronous
wait occurs before that frame. No gameplay streamer was installed. Cold storage,
asynchronous eviction, pans, minimap jumps, fog reveals and level changes would need
a separate in-game trial before adopting streaming.
