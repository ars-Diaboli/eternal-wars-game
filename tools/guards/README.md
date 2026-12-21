# Adventure guard meshes

Each creature in `src/Core/data/creatures.csv` has a guard GLB and a row in `motion.txt`.
The original portrait provides the outline and texture. A local [Depth Anything V2 Small](https://huggingface.co/onnx-community/depth-anything-v2-small)
estimate supplies depth across the visible surface. The generator rounds the cross section, closes the rim with a
second surface, tapers cropped edges and projects the same painting onto both sides. A full rotation exposes
the repeated texture and the compressed depth of overlapping parts. Cropped details cannot be recovered exactly.

UV is the portrait coordinate. UV2 contains wing influence plus the flight flag, then tail or cloth influence.
The adventure shader partially compensates for the high camera angle and animates the mesh from world position
and time. A GLB viewer shows an unpainted rest pose. The view selects [world paint](../../docs/technical/development.md#guard-paint)
separately. [Articulated combat models](../../docs/papers/battle-scene-plan.md#articulated-creatures)
are built independently. Keep the adventure guard for every creature.

## Regenerate

For a paint edit with unchanged pose and outline, update the UI portrait, run
`python tools/model-textures.py --guards-only` and follow the [import checks](../../docs/technical/development.md#guard-paint).
This needs Pillow only. The full geometry workflow below also runs that same paint step.

Run from the repository root in an isolated Python environment. Install NumPy, Pillow, SciPy and ONNX Runtime.
The generation run used Python 3.13, NumPy 2.3.4, Pillow 13.0.0, SciPy 1.18.1 and ONNX Runtime 1.32.0.
Download the [pinned ONNX file](https://huggingface.co/onnx-community/depth-anything-v2-small/resolve/4472b7362082ad9968fee890ca0f1e5aca36b93d/onnx/model.onnx) to `.shots/depth.onnx`.
The depth script verifies its SHA-256 and caches results by portrait content under `.shots/guard-depth`.

```powershell
python tools/guards/depth.py
python tools/guards/generate.py
```

The two stages use parallel workers. The generator calls the repository texture pipeline for both world sets.
Import Game, MapEditor and Harness2D after regeneration. For a rendered check, set $godot to the Godot console
executable and run the following in PowerShell.

```powershell
New-Item .shots/guards -ItemType Directory -Force | Out-Null
& $godot --path src/Apps/EternalWars.Game --script "$PWD/tools/guards/preview.gd" --resolution 1440x720 --fixed-fps 30 -- "$PWD/.shots/guards"
```

Append `light` to validate the 256 px set or `idle` to capture a rotated view and a 96-frame Sylvan sequence.
The preview sanity check requires a single mesh, external paint and fewer than 25,000 triangles for each of the 189 current units.
Budget creatures as interactables at **2560 × 1440** before generation. Apply the tighter
[screen-size intake limits](../../docs/technical/geometry.md#authoring-limits) to the result and
review triangles below 2 px² at normal travel zoom. The preview size only controls the contact sheet.
Preserve the portrait perimeter, UVs and UV2 motion weights during reduction.
