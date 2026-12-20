# Adventure map antialiasing

## Reproduction

Run [map-lighting.gd](../../tools/map-lighting.gd) in the imported game on High,
Forward+, 2560 × 1440 at native scale. Use the same fully revealed landscape,
day 4, seed 42, player 1, hidden object labels and no other benchmark jobs.
The fixed simulation step keeps wind and the camera path comparable. Timings
come from live rendering with VSync and the frame cap disabled.

```powershell
$dir = (New-Item -ItemType Directory -Force .shots/aa-forest).FullName
'{"interface":{"graphics":"High","showObjectLabels":false}}' | Set-Content "$dir/settings.json"
& $Godot --path "$PWD/src/Apps/EternalWars.Game" --script "$PWD/tools/map-lighting.gd" `
  --audio-driver Dummy --fixed-fps 24 --disable-vsync -- --full-zoom-check --check-leaves `
  "--map=$PWD/.shots/landscapes/forest.ewmap.json" --light-day=4 "--geometry-dir=$dir" `
  --player=1 --reveal --others=ai "--settings=$dir/settings.json" "--saves=$dir/saves" `
  --seed=42 --autoinput=7:key:Enter
```

Generate the [landscape fixtures](../../tools/check-landscapes.ps1) first. Use a
separate output directory for the control and append `--no-map-taa --legacy-specular
--legacy-leaf-mips --legacy-gtao`. Omit `--check-leaves` outside the forest.
The settings restore the previous rendering paths in the same build. Both runs
contain the additional shader branches. The probe visits 15, 7 and 28 m, warms
up for 80 frames per pose and measures 150 before any screenshot readback at
that pose. The last three motion captures are from the same pan at 28 m.
Run `--show-light-history` separately on the snowy pass to test GTAO reprojection
at rest, while moving and through successive lens changes.

## GPU cost

Godot 4.8 .NET, Vulkan Forward+, Radeon RX 7900 XT. Arrows run from the
control to all four changes together. Deltas use unrounded GPU medians.
Approximate fps is 1,000 divided by median elapsed frame time in milliseconds.

| Landscape | Distance | GPU p50 ms | Δ ms | GPU p95 ms | Frame p50 ms | Approx. fps |
|---|---:|---:|---:|---:|---:|---:|
| Forest | 7 m | 5.80 → 6.81 | +1.01 | 6.07 → 7.14 | 6.26 → 7.33 | 160 → 136 |
| Forest | 15 m | 7.28 → 8.39 | +1.11 | 7.56 → 8.71 | 7.77 → 8.87 | 129 → 113 |
| Forest | 28 m | 9.26 → 10.19 | +0.93 | 9.71 → 10.65 | 9.78 → 10.67 | 102 → 94 |
| Pass | 7 m | 4.27 → 4.87 | +0.60 | 4.50 → 5.09 | 4.76 → 5.35 | 210 → 187 |
| Pass | 15 m | 5.04 → 5.79 | +0.75 | 5.27 → 6.02 | 5.50 → 6.30 | 182 → 159 |
| Pass | 28 m | 6.83 → 7.34 | +0.51 | 7.20 → 7.72 | 7.37 → 7.85 | 136 → 127 |
| Settlement | 7 m | 3.24 → 3.69 | +0.45 | 3.60 → 4.01 | 3.85 → 4.36 | 260 → 229 |
| Settlement | 15 m | 4.17 → 4.96 | +0.78 | 4.51 → 5.32 | 4.84 → 5.71 | 207 → 175 |
| Settlement | 28 m | 6.20 → 6.64 | +0.44 | 6.61 → 8.37 | 6.88 → 7.29 | 145 → 137 |

The renderer reported 95.8–96.3 MiB more video memory. Geometry counts and
draw calls were unchanged at all nine poses. Forest shadow draws stayed at
350, 166 and 164 at 7, 15 and 28 m respectively.

Each row uses one paired run. The forest pair ran after the test suite, with
no other benchmark detected at the start or end of either run. Two earlier
pairs in opposite orders averaged a 0.94–1.00 ms GPU increase across the three
distances. Another attempt overlapped a competing job and the control at 28 m
rose to 10.92 ms, so it was excluded. Other Godot jobs overlapped the settlement
measurements. Treat those as indicative. These results cover a single discrete
GPU and do not establish idle or integrated GPU performance.

## Image checks

The [leaf calibration](../../tools/leaf-mips.gd) uses the imported compressed
alpha chains. Across 127 textures and 800 measured mip levels, mean absolute
coverage error against each texture's first level fell from 2.25 to 1.07
percentage points. The forest exposed 28 calibrated colour textures and 21
calibrated depth textures. Each depth sampler matched the visible scales.

In two adjacent forest frames with wind running, count pixels with a change over
16 in any 8-bit RGB channel in the rectangle from (180,110) to (2190,1190),
exclusive of the far edges. Use the same 2,170,800 pixels for the mean absolute
channel difference between neighbours four pixels apart horizontally. The second
measure checks that smoothing did not erase local contrast.

| Camera | Pixels changing by over 16 | Mean change per channel | Four-pixel contrast |
|---|---:|---:|---:|
| 7 m | 1.409% → 0.301% | 0.758 → 0.702 | 16.07 → 17.00 |
| 15 m | 2.076% → 0.384% | 1.068 → 0.956 | 17.86 → 18.15 |
| 28 m | 0.971% → 0.127% | 0.554 → 0.606 | 10.35 → 10.38 |

The share of large changes in the forest fell by 79–87%. At 28 m the mean
change still increased slightly. The settlement at 28 m also showed a small
increase in large changes, from 0.067% to 0.075%.

This is a spot check that includes animation, independent of the mip coverage
test. It cannot isolate shimmer from intended movement or guarantee identical
detail on every frame. Inspect the nearest grass, gaps in trees, lit edges of
roofs, snow, paths and pickups. The rider, pickups and tree silhouettes remained
readable. Fine leaves and roof lines looked softer during the pan. The HUD
draws after the contrast pass. The GTAO resolve protects highlights using the
combined opaque colour and does not have a separate emissive buffer.
