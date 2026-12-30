# Mounted hero model brief

Build all 36 [mounted hero references](../../../docs/content/art/mounted-heroes/README.md)
as separate skinned GLBs. Each complete model includes mount, rider, harness, staff or spear
and a player-coloured pennant. The combat master has a ceiling of **250,000 triangles**.
The matching close-view LOD0 has a ceiling of **100,000 triangles**. Use **35,000**
for LOD1 between close and normal zoom and **10,000** for travel (LOD2). Each
budget applies to the entire visible actor on the same rig.

Fit the standing figure including standard to 1.86 map units high on one cell, centred at
ground level, +X forward, +Y up, +Z near camera. At 2560 × 1440, 15 m, 75° vertical FOV,
allow about 100 × 95 px in the travel view. The eight quarter-cell layers suggest 12,000
triangles for an interactable. The travel mesh targets 3,200 with a 10,000 ceiling
and the 2 px² review. Keep heads, weapons and mount outlines distinct at this scale.

Reuse the combat workshop's skinned beasts, palette and joint conventions. Build new
boars, rhinos and cats where the catalogue lacks a matching mount. Fit the rider to
the saddle on each creature, with a clear hand grip and visible faction emblem.
In 3D the pennant flies behind the rider along −X. Keep the whole pennant above
the helmet, including crests, antlers and plumes, and extend the pole to suit.
The eight town factions use the same cuts as the castle banners in `TownFlags.Cut`.
Conflux uses two crystal points and Dragon Utopia a swept wing.

## Rebuild and inspect

The [game models](../../../src/Godot/EternalWars.Godot.Assets/scenes/mounted-heroes/) are stored
in Git LFS. Fetch the hero icon textures and reference sheets before
rebuilding. Run from the repository root with Python 3.10+, NumPy and either Pillow or libpng16,
Node.js with the dependency
from `tools/haven/package.json` installed, and Godot 4.8. Set `GODOT` to the Windows
console executable or pass its path to `review.ps1 -Godot`.

```powershell
. ./tools/project-python.ps1
Invoke-ProjectPython tools/haven/heroes/assemble.py --jobs 4
Invoke-ProjectPython tools/haven/heroes/travel.py --source artifacts/mounted-heroes/lod0 --tier lod1 --out artifacts/mounted-heroes/lod1 --jobs 4
Invoke-ProjectPython tools/haven/heroes/travel.py --source artifacts/mounted-heroes/lod0 --out artifacts/mounted-heroes/map --jobs 4
./tools/haven/heroes/review.ps1
Invoke-ProjectPython tools/haven/heroes/install.py
```

After importing the scenes, run `& $env:GODOT --headless --audio-driver Dummy --path src/Apps/EternalWars.Game --script "$PWD/tools/haven/heroes/check_motion.gd"`.
This compares the imported skeletons and skin bindings and checks that every
actor can move, cast and return to idle.

The default output is `artifacts/mounted-heroes`. To regenerate one pair, append
`--only inferno-might-male` to the assembly command. The review requires the full set.
It checks the GLBs, writes `measurements.csv`, renders the combat poses, a portrait
and a motion sheet from each combat mesh and three travel angles per map mesh (LOD0 when no map
folder is supplied), and builds an offline
`index.html`. Switch the gallery between **Mounted** and **Portraits** to review
the whole roster. Choose **Portrait** on a model to inspect facial features and shoulder armour.
Use **Compare** for the reference art and studio pose. In either rotating view,
scroll over a detail to zoom, Shift-drag to pan and double-click to reset. The travel images are
centre crops at the intended pixel scale. The table averages projected dimensions and
the share of triangles below 2 px² across the three headings, including hidden surfaces.

The face builder samples fine skin colour variation from the existing hero icons.
It registers the brows, cheeks and lower face against each sculpt, keeping the
eyelids, nostrils and lips separately modelled. The GLBs carry this as vertex
colour and need no external portraits.

The GLBs embed the base-colour grain, roughness and metallic strips, emission
palette and tangent-space normal map. UV0 carries the finish ID and UV1 addresses
the surface maps. Each tier derives its tangent frame from its own triangles and
the second UV set. The studio uses the embedded normals. The offline viewer
shares the grain and normal maps across the roster and reconstructs the tangent
frame from the compact mesh. Each exposed
neckline has separate skin and garment vertices at the material boundary.

The exporter bakes ambient occlusion from 48 views of the dense source triangles,
then shades worn edges and recesses before reducing either tier. Combat keeps the
original facial vertices around the eyes, nose and mouth. LOD0 gives their colour
and normals extra weight during simplification.

## Optional smaller export

Use the two direct exports for the hero gallery. For a separate lightweight copy,
keep the same 1.86-unit fit. The optional pass retains at most 70% of each input's
triangles, capped at **175,000 for combat** and **70,000 for LOD0**. The travel
review uses the same camera and 2 px² threshold.
Reuse the finished vertices, texture strips, joints and animation clips of each tier.

```powershell
Invoke-ProjectPython tools/haven/heroes/optimise.py --source artifacts/mounted-heroes --out artifacts/mounted-heroes-light --jobs 4
./tools/haven/heroes/review.ps1 -Output artifacts/mounted-heroes-light
Invoke-ProjectPython tools/haven/heroes/compare_renders.py --before artifacts/mounted-heroes --after artifacts/mounted-heroes-light
```

The first reduction pass targets occluded vertices across 48 directions. The
second accounts for normals, colour, skin weights and strand direction. Both
hold the front of the face, pennant and framing bounds in place. At LOD0,
the two Owlbears also use 96 views of the mount alone to identify buried
feathers. Keep the rider out of this check because the rider moves at idle.

Check per-model reductions in `savings.csv`. Compare the two exports of the same
sculpt to isolate simplification error. Review the head shape, hairline, shoulder
width and riding pose against the original paintings in the gallery.
The comparison script needs NumPy
and either Pillow or libpng 1.6. It measures foreground colour error and
structural similarity in the matched Godot renders. It also checks `lod-studio/`
if both sets have full-size studio renders of their LOD0 meshes.

## Materials and animation

Each GLB stores one skinned mesh with linear vertex colours, embedded material maps
and three clips. `Idle` loops over four seconds. The one-second `Move` cycle
represents two metres of travel. `Cast` releases the spell at 45% of the gesture
and settles back into the riding pose. Keep neutral keys during import so a
change of clip resets every animated joint. The player pennant uses finish 3 in `TEXCOORD_0.x`.
The second UV channel samples the finish, grain, normal and emission maps. Hair
uses tile 26. U folds around each lock to keep adjacent strands together at the
seam, and V runs from root to tip. All four tiers preserve this mapping.
In the orbit viewer, switch tiers and play, pause or scrub the three animations.
Open **Stride and cast** for a motion sheet. The first row shows a stride at
quarter-cycle intervals. The second shows rest, wind-up, release and recovery.
Inspect the far side too, where the lower end of the standard passes the mount.

The review runs `check.py --motion` on all tiers. In `motion.csv`, read the
lowest foot height relative to the ground, mean and peak absolute forward slip during
contact, maximum free-hand reach ahead of the head and largest displacement
of a foot during casting. Distances are in millimetres at map scale. Slip
tracks the same surface vertex across adjacent samples within 10 mm of the
ground, with 1/32 of the two-metre stride added to the mount's forward position.
Use these measurements alongside the renders. They sample a straight run on
flat ground and cannot predict every turn or contact with uneven terrain.

Use the standalone gallery GLBs to inspect the full-precision mesh.
The installer shares the two detail atlases across the roster and leaves the
skinned geometry, UV sets, bind poses and animations in each runtime GLB.
Run the Godot import for each app after installation. Keep mipmaps on both
atlases and automatic mesh LODs off. See the [map and combat detail rules](../../../docs/technical/geometry.md#mounted-heroes).
