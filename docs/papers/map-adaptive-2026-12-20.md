# Adventure map lighting and GPU load

Godot 4.8 .NET, Vulkan Forward+, 1920 × 1080 output, optimized debug build.
These are local stress checks with the entire landscape revealed. Each cell is
one run with 48 timed frames, after 55 initial frames and 36 settling frames
at each distance. The camera visits 15, 7 and 28 m. The 24 Hz simulation step
makes animation comparable. Durations use live GPU timestamps and elapsed
frame time with VSync and the frame cap disabled. Separate Godot windows were
open on this machine. These samples predate the final fog check on terrain
contact. Use the normal-sight game probe for rollout decisions.

## Integrated Radeon

The Low forest test uses the same terrain contact shading in all three modes.
Fixed renders at 1440 × 810. Auto and Dynamic (FSR 2) both settled at
960 × 540 and kept the HUD at 1920 × 1080.

| Distance | Fixed GPU p50 / p95 ms | Auto GPU p50 / p95 ms | FSR2 GPU p50 / p95 ms | Frame p50 ms, Fixed / Auto / FSR2 |
|---|---:|---:|---:|---:|
| 7 m | 108.15 / 111.33 | 91.09 / 93.24 | 107.45 / 108.61 | 109.19 / 92.19 / 108.48 |
| 15 m | 115.94 / 120.38 | 91.97 / 96.04 | 107.36 / 108.39 | 116.86 / 93.20 / 108.45 |
| 28 m | 134.34 / 135.32 | 98.52 / 100.50 | 110.86 / 114.13 | 135.23 / 99.49 / 111.97 |

Auto reduced median GPU time by 15.8%, 20.7% and 26.7% respectively. Even
the best result exceeds the 33.33 ms target. At 15 m, video memory was
258.5, 227.8 and 344.1 MiB respectively. The renderer reported 373, 373 and
403 draws and 4.32, 4.29 and 4.29 million raw primitives including shadows.
Auto softened fine grass and the distant rider. FSR2 recovered more fine detail
at additional GPU and memory cost. All three restored the preset in cinematic views.

A separate Medium dusk test kept live fireflies at 15 Hz, with 30% emission
against the preset's 50%, then returned to 30 Hz for the cinematic shot.
The fixed-particle control held 30 Hz. Other workloads overlapped these runs,
with especially large changes at 28 m. This checks adaptation, and does not
establish a reduction in frame-time spikes.

## Radeon RX 7900 XT

High at native resolution. The control bypasses terrain contact and indirect
light. In the forest it also locks particles at the full rate. The active budget
stayed at that rate on this GPU. Both paths use the same build and shader code.

| Landscape | Distance | GPU p50 ms, control → enabled | GPU p95 ms, control → enabled | Draws in both |
|---|---:|---:|---:|---:|
| Forest | 7 m | 5.21 → 5.24 | 5.49 → 5.57 | 626 |
| Forest | 15 m | 6.36 → 6.38 | 6.73 → 6.61 | 469 |
| Forest | 28 m | 7.44 → 7.58 | 7.79 → 7.90 | 473 |
| Settlement | 7 m | 2.41 → 2.44 | 2.62 → 2.70 | 134 |
| Settlement | 15 m | 3.02 → 3.04 | 3.38 → 3.32 | 160 |
| Settlement | 28 m | 4.20 → 4.24 | 4.61 → 4.59 | 136 |

Raw primitive counts and shadow draws matched between each pair. The small
timing differences can include run variation. Check trunk bases, shaded walls,
yard edges and pickup readability. FSR2 at 75% on the settlement used 2.00,
2.37 and 2.93 ms at 7, 15 and 28 m respectively.

## Reproduction

Build the game and import shared assets. Generate the forest and settlement
with [check-landscapes.ps1](../../tools/check-landscapes.ps1). Confirm the GPU
indices in the engine log. Give each run its own folder.

```powershell
$dir = (New-Item -ItemType Directory -Force .shots/map-auto).FullName
'{"interface":{"graphics":"Low","scaling":"Auto","showObjectLabels":false}}' | Set-Content "$dir/settings.json"
& $Godot --path "$PWD/src/Apps/EternalWars.Game" --script "$PWD/tools/map-adaptive.gd" `
  --audio-driver Dummy --fixed-fps 24 --disable-vsync --gpu-index 1 -- --low `
  "--map=$PWD/.shots/landscapes/forest.ewmap.json" --light-day=4 "--geometry-dir=$dir" `
  --player=1 --reveal --others=ai "--settings=$dir/settings.json" "--saves=$dir/saves" `
  --seed=42 --autoinput=7:key:Enter
```

Change `scaling` to `Fixed` or `Fsr2` and add `--expect-fsr2` for the latter.
Omit `--low` on Medium and High. For particles, use Medium, day 7 and
`--expect-lean` on a GPU under sustained pressure. Compare with
`--fixed-particles`. For lighting, use High and adapter 0 on this host.
Use `--no-terrain-blend --no-map-bounce` for the control. Inspect the
three stationary PNGs, the pan and the cinematic frame alongside `times.csv`.
