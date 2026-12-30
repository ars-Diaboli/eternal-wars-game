# Combat models

The [catalogue](../../src/Core/data/creatures.csv) has 189 creatures across 11 groups.
Use the [roster brief](roster/README.md) for all 171 outside Haven. The builders in
`roster/` group related bodies together, including neutral relatives. The dispatcher
in [generate.py](generate.py) maps each ID to its builder.

## Haven generation brief

Author nine pairs from the [approved portraits](../../docs/content/prompts/creature-icons/haven.md).
Each actor needs a closed, three-dimensional body, its own equipment, a skeletal skin, one opaque surface,
paint on both faces and the existing per-stack heraldry and hit flash. Share these skeletons with the
[adventure guards](../../docs/technical/asset-pipeline.md#skinned-adventure-guards).
Use real metres in the GLB and fit the actors to the existing battle footprints. Local +X faces the enemy,
+Y points up, +Z is the near side. Root the skeleton over the centre of the base.

Plan at 2560 × 1440 High, normal travel zoom. The adventure reference is 15 m and 63 px/m.
Use the [battle camera](../../docs/papers/battle-scene-plan.md#articulated-creatures) to check these
actors in open and packed formations. Reserve the higher detail of an interactable
(1.5–2× comparable scenery) for exposed surfaces and silhouettes. Keep the 2 px² review threshold.
Apply the [geometry limits](../../docs/technical/geometry.md#authoring-limits) to the entire skin including equipment.

| Bodies | Approx. fitted size in px | Travel target | Combat maximum |
|---|---|---:|---:|
| Footman, Crusader, Pikeman, Guardian | 36 × 50 | 2,100 | 300,000 |
| Archer, Marksman, Zealot, Inquisitor | 36 × 48 | 2,100 | 300,000 |
| Monk, Priest | 34 × 48 | 1,850 | 300,000 |
| Paladin, Sacred Warrior | 58 × 69 | 3,000 | 400,000 |
| Griffin, Royal Griffin | 72 × 55 | 3,600 | 400,000 |
| Lancer, Champion | 76 × 61 | 4,200 | 400,000 |
| Radiant Spirit, Seraph | 76 × 65 | 4,000 | 400,000 |

The [guard cap](roster/README.md#fitted-size-and-limits) applies to every travel version.
The exporter writes all 189 combat meshes under `scenes/battle/detail` and derives
the adventure guards under `scenes/battle` from those meshes. Both use the same
bone order, rest positions, scale, release sockets and clips.

## Adventure guards

Budget the complete guard at 2560 × 1440 High, 15 m travel zoom. Use the
[fitted sizes and travel targets](roster/README.md#fitted-size-and-limits) for
the imported detail levels. Keep the 2 px² review threshold. At the nearest
zoom allow up to 10,000 triangles, including weapons, mounts and wings.

[The reducer](guard_mesh.mjs) collapses edges to original vertex samples.
It gives extra weight to faces, hands, weapons, fangs and heraldry and retains
the original two-joint skin weights and both paint channels.
Give narrow attachments such as chains and weapon grips extra weight in
both passes. Keep the end rings on skeletal wing fingers. On the Medusa
guards, retain both bowstring segments and widen their cross sections
around the existing nock and bow tips.
The authoring limits above apply to the fitted sculpture. Export the guard draft
from that sculpture before reducing combat geometry. The final pass on each
mesh keeps at most 70% of its input triangles. It protects ground contact patches
on the combat rig and complete faces at the guard's silhouette extremes.
Apply it once at build time. Resampling motion does not simplify either mesh.

## Portrait anatomy

The [finishing pass](physique.py) works in the fitted bind pose on both
reduced meshes. It shapes the torso and limbs along the joints, then uses
the [human](portrait_human.py), [fantasy humanoid](portrait_kindred.py)
or [animal](portrait_fauna.py) landmarks to shape the face. Measure the eye
line relative to the skull pivot, including any tilt. Keep the same units
as the workshop, with +X forward and +Y up. The pass transports smooth
normals and bakes short-range occlusion into the existing paint. The
[clearance pass](clearance.py) fits the riders’ armour and the Dire Wolf’s
collar, and blends the Footman, Marksman and Priest hems toward each
advancing thigh. Preserve index order, UVs, bind transforms and animation
tracks. Check both stride extremes from the front and side.

Run the portrait detail pass on both reduced skins after fitting the clothing.
The [forest](art_forest.py), [tower](art_tower.py), [depths](art_depths.py),
[marsh](art_marsh.py), [elemental](art_flux.py) and [wild](art_wild.py)
studies share the same rig coordinates. Use the guard flag for features that
need extra width after reduction. Check the original portrait, a front and
profile view, and the animated silhouette before refreshing the guard packs.

Use the full generator when editing anatomy. The `--guards-only` command
derives its mesh directly from the finished combat skin. Neither that
command nor `--motion-only` should repeat the finishing pass.

Check the lowest contact point and the silhouette at travel zoom after importing. The map uses
the same surface regions as combat, packed into one 16 × 14 atlas of 128 px
tiles. Each tile contains mip 4 of the corresponding combat sheet, indexed
by the creature's [primary paint slot](panels.csv). Repack it after any change
to the sheets or palette. Import as linear data with VRAM compression and mipmaps.

To rebuild guards from installed combat assets without resampling the poses,
run the following commands, then follow [rebuild and review](#rebuild-and-review)
from the geometry audit onwards.

```powershell
npm install --prefix tools/haven
python -B tools/haven/generate.py --guards-only --jobs 4
python -B tools/haven/guard_textures.py
```

The guard index packs in `models/actor_lods/guard_*.res` refer to the imported
guard vertices. If you change vertex order or geometry, rebuild both sets of
indices against the new Game imports, verify their mesh signatures and check
the silhouettes at both zoom transitions.

## Portrait materials

For every catalogue group, run `python -B tools/haven/combat_textures.py` with NumPy and
Pillow after changing the portraits or panel coordinates. Each 2048 × 2048 combat sheet
combines portrait colour with surface detail for the creature's materials, including
metal, skin, feather grain, scales, bone, bark and elemental patterns.
The RGB channels modulate colour, relief and roughness in bind space. Import as linear
data with VRAM compression and mipmaps. The map uses the shared atlases alone.

To bake selected factions, use
`python -B tools/haven/combat_textures.py --faction sylvan --faction conflux --jobs 4`.
Use `--out <folder>` for a test bake. Each region has its own seed so the results
stay stable when changing the number of workers or the selected factions.

The detailed combat mesh supplies base colours and bind coordinates. Keep the
pixel regions in `portrait_finish.py` and `portrait_finish.gdshaderinc` in sync.
The three 1024 px regions hold the main surface, metal or ice, and skin or
a second body material. The lower right holds four 512 px regions for hair,
leather, and two details chosen for the creature. For example, a wyvern has
wing membrane and bone where a Thane has wood and mail. Keep dedicated UVs
on vanes, wings and wrapped scales. Check the generated material against
the portrait at close range and in a moving pose from the battle camera.

Follow the [approved portraits](../../docs/content/art/creature-portrait-review-2026-12-28-haven.csv)
for adult proportions, stances, equipment and the difference between ranks. Footman, Pikeman
and Archer wear mail beneath their tunics. Reserve plate for the armoured ranks. Model the
edge, boss and curvature of each shield and the individual overlapping vanes of the wings.

Use the [roster briefs](roster/README.md) for all other creatures. Check leaf skirts, wing membranes,
horse tack, stone, scale armour and the difference between forged and living bodies.

[Livery](livery.gd) samples 512 px portraits into one 1024 × 1024 atlas shared by
the map and battle. Keep mipmaps on. The two shield panels use sRGB colour. The other swatches
vary the value of the underlying dye. After a painting changes, check the sample rectangles
before rebuilding the atlas from the repository root.

```powershell
& $env:GODOT --headless --audio-driver Dummy --path src/Apps/EternalWars.Game --script (Resolve-Path tools/haven/livery.gd).Path
```

All 189 creatures sample [portrait panels](panels.csv) for fabric, hair, metal,
feathers, scales, membranes and elemental surfaces. Each row selects a rectangle in
the original portrait. Rebuild the 2048 × 1792 sheet after editing a source image or
rectangle, then import in each app. Keep mipmaps enabled and alpha border correction
off. Alpha stores relief.

```powershell
& $env:GODOT --headless --audio-driver Dummy --path src/Apps/EternalWars.Game --script (Resolve-Path tools/haven/panels.gd).Path
```

[Patina](patina.py) samples short rays against the bind mesh to shade seams without baking
moving weapon shadows across a body. UV signs select the portrait group in
[the shader](../../src/Godot/EternalWars.Godot.Assets/shaders/creature_livery.gdshaderinc).
V stores rest depth offset by ±3. The last five bits of the absolute U value
encode the local finish. Each triangle must use one finish. The remaining bits
give the panel number relative to the offset below. Codes stay exact in half precision.

| Groups | Slots | U | V | Slot offset |
|---|---|---|---|---:|
| Haven, Academy | 0–35 | + | − | −4 |
| Sylvan, Conflux, Dungeon, Dragon Utopia | 56–114 | − | − | 55 |
| Inferno, Necropolis | 120–155 | + | + | 116 |
| Stronghold, Swamp Bestiary, neutral | 156–213 | − | + | 155 |

Slots 36–55, 115–119 and 214–223 supply shared details.
Local finishes 18 and 19 give fire and energy bodies a glow distinct from their sparks.
UV2 carries rest XY or local coordinates on shields, wings, scales, faces and shirts.

## Rebuild and review

From the repository root, use Python 3 with NumPy and Pillow, Node.js with npm
for the offline reducer, and the project's .NET 10 SDK. The generator samples
the [motion profiles](#motion) on the actual joints
for the entire catalogue, checks joints, skin weights and size budgets, then writes the
[combat scenes](../../src/Godot/EternalWars.Godot.Assets/scenes/battle). Edit the Python
geometry and pose source before regenerating. Rebuilding replaces edits made directly to the GLBs.
Use `--faction academy --faction neutral` to limit the export to specific ID prefixes.
Use `--jobs 4` to build four pairs in parallel. The exporter holds completed pairs on disk
until the selected set passes validation. Use `--out .shots/rebuilt` to compare files before installing them.

```powershell
npm install --prefix tools/haven
python -B tools/haven/generate.py
dotnet run --file tools/geometry-audit.cs
dotnet build EternalWars.sln
foreach ($app in 'Game','MapEditor','Harness2D') {
    & $env:GODOT --headless --path "src/Apps/EternalWars.$app" --import
}
$preview = (Resolve-Path tools/haven/preview.gd).Path
$out = New-Item -ItemType Directory -Force artifacts/creature-combat
& $env:GODOT --path src/Apps/EternalWars.Game --script $preview -- $out.FullName
./tools/smoke-godot.ps1 -NoBuild -Only 'game-adventure-guards-*,editor-adventure-guards'
./tools/smoke-godot.ps1 -NoBuild -Only 'game-roster-high-*,game-roster-low-*,game-actor-pursuit-seraph,game-actor-counter-sacred-warrior,game-actor-return-fire,game-actor-crossbow'
```

The geometry audit covers static assets and both skinned versions. The exporter and Godot preview enforce the caps on
the whole combat skin. Omit the output directory and use `--headless` for the preview's
checks alone. A rendered run writes front, standing (three-quarter), side, reverse
(rear three-quarter), rear and action sheets for each group (e.g. `neutral-standing.png`).
Append faction IDs such as `dragon-utopia neutral` after the directory to limit the run. The sheets fit
each figure and its equipment in the cell. Judge relative size and overlap from the game
camera on High and Low.

Append `haven academy --studio` after the output directory to inspect full geometry
at three times the usual resolution. The matching `guard-` sheets show the travel versions.
Use `--combat` or `--guards` to export one tier at a time.
Add `--busts` for face and shoulder comparisons. This camera fits the vertices
weighted to the head joint and renders one actor at a time to keep neighbouring
weapons and wings out of the frame. Check full figures as well to judge head
size, neck placement and the balance of shoulders, waist and legs.
Use `--hands` for a close view of the posed right grip or talon. Inspect it
from both sides and during the strike to check the weapon contact.
Use `--equipment` to compare the torso, belt, weapon grips and hanging cloth
at a consistent scale. Mounted knights are framed around the rider's seat.

Check the game and editor from the adventure camera after changing meshes or joints. The editor
fixture loads the full catalogue. The two game fixtures include a repeated archer and both camera turns.

```powershell
./tools/smoke-godot.ps1 -NoBuild -Only 'game-adventure-guards-*,editor-adventure-guards'
```

## Motion

Each [profile](../../src/Core/EternalWars.Core.Domain/Presentation/MotionStyles.cs) sets the
gait, idle gesture, secondary habit, attack form, period, energy, weight and gesture timing
for one creature. Bind the profile to the global rest pivots **after** fitting the skeleton.
The [sampler](poses.cs) uses the same joint functions as combat. Map guards share the idle
loop, with a different starting phase at each position. Keep numeric suffixes on repeated
limbs and heads so they can move in sequence. Check the impact at 0.24 seconds and the
full draw at 0.12 seconds in the exported clips. The travel clip shows a 1.5-unit move
in place. In combat the distance and duration determine stride count and wing cadence.

For the 125 ground walkers, measure each footprint along the path. During support,
the leg reaches back by the exact distance travelled. At speed the swing covers more
ground between contacts. The first and last footprints match the sculpted stance.
Keep the supporting joints aligned with the path and turn at the ends. Long wings
beat more slowly. Neck, arm and weapon follow-through use the fitted levers and the
weight of the creature.

The [travel profiles](../../src/Core/EternalWars.Core.Domain/Presentation/TravelProfile.cs) cover
the 49 flyers, nine ground-path floaters and six serpents. For winged rigs, check the
downstroke, delayed wrist and feather fan, leg tuck and braking flare. Keep the upper
and lower faerie wings on separate channels. Check tail clearance at both ends of a
flight, especially when the tip curves back towards the chest. Wingless creatures
lead with the torso and trail cloth, rings, feet or tendrils. For serpents, measure
the wave along the path and rotate the grounded coils only around the vertical axis.

Use the [attack profiles](../../src/Core/EternalWars.Core.Domain/Presentation/AttackProfile.cs)
to set the wind-up, signed sweep and rise of each blow and the length of its follow-through.
Compare a melee attack from the front and side. The torso leads the weapon, and the limb
rows, necks and trailing parts recover in sequence. Check both attacks for each of the
43 shooters. The bow arm should stay up as the string returns, the crossbow should kick
back and a heavy throw should carry the torso forward. Keep both sides of the contact
and release cues identical, including the full-draw socket and body offset.

Biped ankles come directly from the fitted rest pose. For other legs, preserve parent
links and numeric suffixes, including reversed gait labels. After changing one of these
meshes or rigs, run `python tools/haven/foot_contacts.py` on the fitted combat models.
This measures fused paws, hooves and insect feet and updates the [landmarks](../../src/Core/EternalWars.Core.Domain/Presentation/FootLandmarks.cs).
Then resample the clips and run `python tools/haven/test_ground_travel.py` to check
stationary support in path space on both tiers.

For movement edits, run `python tools/haven/generate.py --motion-only` with the workshop
Python. This samples both installed tiers with their existing binds, geometry and paint.
Use `--out` for a separate review folder and `--faction` to limit the selection. Import
the updated assets in all three apps and check travel, attack and recovery in profile
and from the front. Check feet and weapon grips during the blend into movement.

After importing, render a 24 fps contact sheet sequence. The default groups show 18 creatures.
Append space-separated catalogue IDs in groups of six to review specific creatures. Idle plays at its
authored speed. The other actions play slowly for inspection.

```powershell
$motion = (Resolve-Path tools/haven/motion_preview.gd).Path
$out = New-Item -ItemType Directory -Force artifacts/creature-motion/frames
& $env:GODOT --path src/Apps/EternalWars.Game --script $motion -- $out.FullName
```

Compare the moving models with their paintings in a rotating view that fits each
actor independently. Render all 64 pages for 6,144 frames at 24 fps, or append a
page number from 1 to 64 for four seconds.
Haven occupies pages 1–6, Academy 7–12, Sylvan 13–18, Conflux 19–23,
Dungeon 24–29, Dragon Utopia 30–32, Inferno 33–38, Necropolis 39–44,
Stronghold 45–50, Swamp Bestiary 51–56 and neutral creatures 57–64.

```powershell
$march = (Resolve-Path tools/haven/march_preview.gd).Path
$out = New-Item -ItemType Directory -Force artifacts/creature-march/frames
& $env:GODOT --path src/Apps/EternalWars.Game --script $march -- $out.FullName
```

## Humanoid proportions

Use the [Rigify human metarig](https://docs.blender.org/manual/en/dev/addons/rigify/metarigs.html)
as a common adult reference (ADR-833). [The fitter](human_rig.py) uses measurements from
Blender 5.3's `rigify/metarigs/human.py` divided by its 1.9796 standing height.
Measure to the bare crown, excluding helmets, hair, horns and plumes.

| Landmark or length | Fraction of standing height |
|---|---:|
| Ankle, knee and hip joint heights | 0.043, 0.271, 0.542 |
| Shoulder, neck base and head pivot heights | 0.800, 0.838, 0.900 |
| Chin to crown | 0.121 |
| Upper arm and forearm | 0.146, 0.133 |
| Open hand, wrist to fingertip | 0.107 |

These are rest measurements. A bent knee lowers the hip and a closed grip ends at the palm.
Choose stature, shoulder line and unadorned head length per sculpt. Adjust breadth, reach,
leg length and hand scale for the race. Keep the rider's seat and the feet of the mount
fixed. Fit the upper body of hybrids above the waist, retaining secondary arms, wings and tails.
Use the [other reference frames](#non-humanoid-proportions) for animal and crawling rigs,
trees, the Kappa pair and the Behemoth pair.

The export step fits the existing animated joints and weighted vertices together, rebuilds
normals and inverse binds, and preserves each translation relative to its new rest position.
Reduce the fitted combat mesh once for the guard. Use the existing motion names and parents
for both tiers. Check boot contact, cuffs, necklines, the draw and release, and both grips
on shared weapons from multiple angles. Run `python tools/haven/test_human_rig.py` with NumPy.

## Non-humanoid proportions

[The frame catalogue](fauna_rig.py) assigns the remaining 57 designs to 30 references
(ADR-834). Use the standing or crouching pose of the portrait. Fit the joints and
weighted surface in the same coordinate system as the human rigs. Keep the existing
parents and motion axes, including alternating leg labels and all extra heads. A limb
with only two controllers can still have an intermediate bend in its skin.

| Designs, including upgrades | Reference and fit |
|---|---|
| Wolves, Hell Hound, Cerberus | [Rigify wolf](https://docs.blender.org/manual/en/2.90/addons/rigging/rigify/basics.html), with a lower hunting stance and separate bite chains for the hellhounds |
| Moon Doe, Unicorn, Hell Charger | Rigify horse, with a higher hip and narrower build for the doe |
| Jungle cats, Manticores, Griffins | Rigify cat hindquarters, with the appropriate front paws or talons and separate bat or eagle wings |
| Gorgons, Owlbears, Mammoth | [Bovine and mammalian limb landmarks](https://carta.anthropogeny.org/sites/default/files/file_fields/pubexchange/pubexchange/Quadruped_Skeleton_Manual.pdf), plantigrade bear paws and [elephant limbs](https://pubmed.ncbi.nlm.nih.gov/18723530/) with an articulated trunk |
| Roc, Fire Bird | Rigify bird, with different hip, poll and wing heights for the raptor and long-tailed forms |
| Ghouls, Behemoths, Treants | [Great ape](https://apeanatomyevolution.com/wp-content/uploads/2019/03/2011-Gorilla-Orang-Anat-Record.pdf) forelimbs for the crawlers and clawed giants. Use a planted root spread, trunk forks and crown for the trees |
| Kappa and Kappa Shaman | [Folded frog hind limbs](https://content.ucpress.edu/chapters/11098.ch01.pdf#page=9) and a terrapin vault. Turn the shell over the spine before placing hanging moss |
| Weavers, Mantis, Serpent Fly | [Spider](https://www.uky.edu/Ag/CritterFiles/casefile/spiders/anatomy/spideranatomy.htm) leg pairs around the prosoma, or [mantid](https://extension.usu.edu/planthealth/research/beneficial-insects-mantids) grasping forelegs over walking legs or a coiled abdomen |
| Basilisks, Hydras, Haspids | [Sprawling reptile](https://pubmed.ncbi.nlm.nih.gov/14581602/) limb pairs and [serpentine](https://etc.usf.edu/clipart/25900/25937/snake_skelet_25937.htm) necks or coils. Preserve independent jaws and the cobra hood |
| Wyverns, dragons | [Pterosaur](https://www.geol.umd.edu/~tholtz/G204/lectures/204wings.html) wrist support for the Wyverns. Four supporting limbs for drakes with bat, butterfly, exposed skeletal or absent wings |
| Spectator, Beholder, Wisp, Worldwatcher | [Flexible arms](https://pmc.ncbi.nlm.nih.gov/articles/PMC10755184/) around a central bell for the floating eyes. Concentric rotating bands around a suspended core for both orbs |

The four Rigify measurements come from Blender 5.3's `rigify/metarigs/Animals`.
Normalise the quadrupeds by hip-to-shoulder distance, and the bird by hip height.
The other references guide the joint layout. Their dimensions are art-directed for each
fantasy shape. Ground the lowest pad, claw, root or coil while retaining clearance for
the four suspended designs. Check the head, back, belly, wing folds and contact points
from both sides and during travel and attack. Run `python tools/haven/test_fauna_rig.py`
with NumPy and the Git LFS models checked out to compare both tiers' inverse bind
matrices, action samples and floor heights.

## Editing the skeleton

The GLBs include vertex colours, two UV channels and a single skinned mesh. The first UV
selects cloth, metal, luminous paint, team colour, fur or mail. The second anchors the grain
to the bind pose. The battle shader adds the finish and team tint. A general glTF viewer
shows the base colours. Keep the root `Body_C` 0.39 battle units above the floor, rest axes
aligned with the model, and joint names in the form `Motion_L`, `Motion_R` or `Motion_C`
with optional suffixes. The runtime derives the conversion from metres from the root height.

Each GLB carries `idle`, `travel`, `strike`, `hit` and `defeat`. All 43 ranged creatures
also carry `shot`. Outside Haven, give shooters a joint ending in `_muzzle` at the release
point. Its ancestors determine the fitted launch position at full aim. The clips let
artists preview the poses independently.
In play, the [battle actor](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleCreature.cs)
samples the joints on the combat clock so hit flashes, projectile release, movement and
cancelled playback stay in sync. The [battle scene plan](../../docs/papers/battle-scene-plan.md#articulated-creatures)
lists camera checks for representative families. The preview logs joint, triangle and clip counts per ID.
