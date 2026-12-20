# Adventure map surfaces and shadows, 20 December 2026

Godot 4.8 .NET, Forward+ Vulkan on an RX 7900 XT, High at native 2560 × 1440.
All times are viewport GPU milliseconds. These short runs cover stationary cameras.
They do not measure performance on integrated graphics or during sustained camera
movement, day transitions or painting. See the [raw samples by run](map-surfaces-2026-12-20/).

## Static shadows

The [settlement run](map-surfaces-2026-12-20/verified-settlement.csv) alternated
cached, native, native and cached rendering in the same process. Each block settled
for 40 frames and measured 150. The table averages two medians per mode. Both modes
kept the same textures resident, so the comparison excludes baking and uploads.

| Camera | Native | Cached | GPU time saved | Shadow draws |
| --- | ---: | ---: | ---: | ---: |
| 15 m | 4.979 | 4.657 | 6.4% | 26 |
| 28 m | 6.640 | 6.555 | 1.3% | 18 |

Automatic selection cached 40 buildings in 46 MiB. The broader comparison mode
used 49 MiB for 42. Each settlement placement had a distinct orientation or scale,
so tile sharing alone saved no memory here. The [earlier forest comparison](geometry-shadow-culling-2026-12-20.md#static-depth-replay-in-game)
showed little benefit from including smaller casters.

The probe checked matching LOD bias, exclusive casting, the 64 MiB limit, removal
at close zoom, rebuilding on return and removal for cinematics. Paired views kept
the building shadows in place with fine differences along roof edges. Of 3,097,600
compared pixels, 15,556 at 15 m and 4,466 at 28 m differed by more than 16 in at
least one 8-bit RGB channel. This includes temporal variation. All image comparisons
omit the top 100 and bottom 130 rows.

## Terrain and water

The [terrain probe](../../tools/terrain-water.gd) used native shadows throughout.
Each entry compares the median before and after the surface changes. One run per
build and map sampled 150 frames after 130 settling frames per camera. Small changes
such as the mill overview are within plausible run-to-run variation.

| Scene | Close, 7 m | Travel, 15 m | Overview, 28 m |
| --- | ---: | ---: | ---: |
| Shores | 3.724 → 3.629 | 5.462 → 5.279 | 6.729 → 6.514 |
| Settlement | 3.954 → 3.652 | 5.163 → 4.906 | 6.838 → 6.707 |
| Mill | 5.709 → 5.470 | 7.240 → 7.119 | 8.844 → 8.825 |

The terrain shader reads four IDs in one fetch and retrieves the nine water flags
in one fetch. Packing costs three additional bytes per tile, or 192 KiB per
256 × 256 level for each CPU or GPU copy. The mill has river strips only and
the settlement has no lake surface. They help isolate the terrain work.

On shores, two nonempty water chunks needed eight triangles, down from 378.
At 15 m and 28 m the visible primitive count fell by 370 and draws rose by one
(176 to 177 and 188 to 189). Close zoom stayed at 69 draws. Across nine image
pairs the mean absolute difference in the most changed channel per pixel stayed
below 0.17 out of 255. At most 3,690 pixels per pair exceeded 16. Visual checks
included shorelines, bank reflections, fog reveal and memory, editor coasts,
ridges and height edits. No visible chunk seams appeared.

The timing runs preceded a correction to the contact tint reader. It now takes
the red channel of each four-byte terrain texel. Rechecking all nine camera
pairs after the correction gave a maximum mean difference of 0.124 and at most
2,382 pixels over 16. The repeat ran alongside tests and was used for images only.

## Reproduction

Build with `dotnet build EternalWars.sln -p:Optimize=true`. Generate the settlement
with [check-landscapes.ps1](../../tools/check-landscapes.ps1) using `-Scenes settlement`.
Use [shores](../../tools/smoke/shores.ewmap.json) and
[mill](../../tools/smoke/landscapes/mill.ewmap.json) for the other two maps.
Set `$env:GODOT` to the Godot console executable, `$map` to the map's absolute path
and `$dir` to a separate existing output directory per run. Use the RX 7900 XT's
device index on the test machine.

```powershell
$probe = (Resolve-Path tools/terrain-water.gd).Path
$mode = '--native-shadows'
'{"interface":{"graphics":"High","showObjectLabels":false}}' | Set-Content "$dir/settings.json"
& $env:GODOT --path src/Apps/EternalWars.Game --script $probe --gpu-index 0 --disable-vsync --fixed-fps 24 --audio-driver Dummy -- $mode "--geometry-dir=$dir" "--map=$map" "--settings=$dir/settings.json" "--saves=$dir/saves" --light-day=4 --player=1 --reveal --others=ai --seed=42 --autoinput=7:key:Enter
```

For the settlement shadow comparison use [static-shadow-game.gd](../../tools/static-shadow-game.gd)
with `$mode = '--cache-first'`. The probe switches casting internally. Each run
writes PNG captures and a `times.csv`. The stored terrain files use `control-`
for the earlier build and `fixed-` for the updated one.
