# Native texture sampling and shadows, 22 December 2026

Godot 4.8 .NET, Forward+ Vulkan 1.4.359, RX 7900 XT. Local working tree starting
at `b9fde0fc`, with concurrent asset and battle work. Compare the earlier game
with geometry-dependent mip limits, 256 px Medium and automatic shadow caching
to the combined changes in ADR-750. The measurements below use the same maps
and camera paths. They cannot isolate the effect of a single change.

## Settlement

Use the [adaptive map fixture](map-adaptive-2026-12-20.md#reproduction) with
`settlement.ewmap.json`, Fixed scaling at 1920 × 1080, day 4, seed 42, full reveal
and hidden object labels. Alternate Medium and High three times on each build.
Each zoom has 48 measured frames after settling. The table gives the median of
three GPU medians per condition in milliseconds.

| Preset | 7 m before → after | 15 m before → after | 28 m before → after |
|---|---:|---:|---:|
| Medium | 1.93 → 1.95 | 2.48 → 2.45 | 2.56 → 2.65 |
| High | 2.40 → 2.39 | 2.94 → 2.88 | 3.03 → 3.02 |

Inspected the game camera at close and travel zoom. The hero, route, roof edges,
chimneys and waterwheel remained readable. Many building atlases are small.
The difference at travel zoom was subtle. In the 1370 × 748 crop at (175, 77),
0.003% of Medium pixels and 0.008% of High pixels changed by more than 16/255
in any RGB channel between the second runs. Two baseline runs differed by
0.000% and 0.005% respectively.

The separate [shadow comparison](../technical/geometry.md#static-shadow-cache)
at High 2560 × 1440 with `--cached-shadows` held 40 buildings in 60 MiB of
tiles. Averaging the two medians per mode, native casting cost 0.16 ms more
at 15 m and 0.11 ms more at 28 m. On returning from close zoom the three
batches resumed replay after 244–979 ms.

## Large map

Use the same generator v40 Eight Kingdoms map in both apps, seed 1, 256 × 256
tiles, two levels, 19,390 objects. The [game probe](../technical/performance.md#game-timing)
used Standard, Medium, normal sight, KeepLess, 15 m and 1080p. Values are
medians of three runs. MB denotes 1,024² bytes.

| Measurement | Before | After |
|---|---:|---:|
| Startup (s) | 5.45 | 6.00 |
| Pan (FPS) | 599.6 | 640.7 |
| Peak pan video (MB) | 651 | 694 |
| Video after eight handovers (MB) | 741 | 910 |

Pan rates overlapped at 593–797 FPS before and 563–644 FPS after. One run in
each group missed the 400 ms handover limit. The worst switch rose from 553 to
775 ms. MapObjectsView handling ViewerChanged took 344 and 690 ms respectively.
Investigate this separately before attributing the difference to texture loading.

Two Standard editor runs per tier at 1600 × 900 measured 1,055 → 1,664 MB
after a Medium stroke and 1,665 → 1,664–1,665 MB on High. Medium painting
measured 73.1–78.0 → 70.0–75.3 FPS and High 79.8–81.1 → 60.5–72.1 FPS.

For the [optimized editor check](../technical/performance.md#editor-timing),
exclude runs with missing mine imports. After refreshing imports, both tiers
used 1,672 MB after painting. Medium measured 81.5 FPS and High 95.5 FPS.
In reverse order High measured 32.2 FPS and Medium 47.5 FPS, with validation
stalls of 55.0 and 50.8 ms. Mean GPU paint time stayed near 2.4 ms. The shared
machine was under variable load. Repeat on idle hardware before drawing
conclusions about editor speed or signing off the 90 FPS target.
