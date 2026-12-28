# Haven combat models

## Generation brief

Author nine pairs from the [approved portraits](../../docs/content/prompts/creature-icons/haven.md).
Each actor needs a closed, three-dimensional body, its own equipment, a skeletal skin, one opaque surface,
paint on both faces and the existing per-stack heraldry and hit flash. Keep the map guards separate.
Use real metres in the GLB and fit the actors to the existing battle footprints. Local +X faces the enemy,
+Y points up, +Z is the near side. Root the skeleton over the centre of the base.

Plan at 2560 × 1440 High, normal travel zoom. The adventure reference is 15 m and 63 px/m.
Use the [battle camera](../../docs/papers/battle-scene-plan.md#articulated-creatures) to check these
combat-only actors in open and packed formations. Reserve the higher detail of an interactable
(1.5–2× comparable scenery) for exposed surfaces and silhouettes. Keep the 2 px² review threshold.
Apply the [geometry limits](../../docs/technical/geometry.md#authoring-limits) to the entire skin including equipment.

| Bodies | Approx. fitted size in px | Target triangles | Maximum |
|---|---|---:|---:|
| Footman, Crusader, Pikeman, Guardian | 36 × 50 | 2,100 | 3,000 |
| Archer, Marksman, Zealot, Inquisitor | 36 × 48 | 2,100 | 3,000 |
| Monk, Priest | 34 × 48 | 1,850 | 3,000 |
| Paladin, Sacred Warrior | 58 × 69 | 3,000 | 6,000 |
| Griffin, Royal Griffin | 72 × 55 | 3,600 | 6,000 |
| Lancer, Champion | 76 × 61 | 4,200 | 6,000 |
| Radiant Spirit, Seraph | 76 × 65 | 4,000 | 6,000 |

## Rebuild and review

From the repository root, use Python 3 with NumPy and the project's .NET 10 SDK. The first
command samples [CreaturePose](../../src/Core/EternalWars.Core.Domain/Presentation/CreatureRig.cs)
for the Haven catalogue, checks indices, skin weights and size budgets, then writes the
[combat scenes](../../src/Godot/EternalWars.Godot.Assets/scenes/battle/haven). Edit the Python
geometry and pose source before regenerating. Rebuilding replaces edits made directly to the GLBs.

```powershell
python -B tools/haven/generate.py
dotnet run --file tools/geometry-audit.cs
dotnet build EternalWars.sln
foreach ($app in 'Game','MapEditor','Harness2D') {
    & $env:GODOT --headless --path "src/Apps/EternalWars.$app" --import
}
$preview = (Resolve-Path tools/haven/preview.gd).Path
$out = New-Item -ItemType Directory -Force artifacts/haven-combat
& $env:GODOT --path src/Apps/EternalWars.Game --script $preview -- $out.FullName
./tools/smoke-godot.ps1 -NoBuild -Only 'game-roster-*-01,game-roster-*-02,game-actor-pursuit-seraph,game-actor-counter-sacred-warrior,game-actor-return-fire,game-actor-crossbow'
```

The travel audit covers static assets. The exporter and Godot preview enforce the caps on
the whole combat skin. Omit the output directory and use `--headless` for the preview's
checks alone. A rendered run writes standing, action and reverse sheets. The sheets fit
each figure and its equipment in the cell. Judge relative size and overlap from the game
camera on High and Low.

## Editing the skeleton

The GLBs include vertex colours, two UV channels and a single skinned mesh. The first UV
selects cloth, metal, luminous paint, team colour, fur or mail. The second anchors the grain
to the bind pose. The battle shader adds the finish and team tint. A general glTF viewer
shows the base colours. Keep the root `Body_C` 0.39 battle units above the floor, rest axes
aligned with the model, and joint names in the form `Motion_L`, `Motion_R` or `Motion_C`
with optional suffixes. The runtime derives the conversion from metres from the root height.

Each GLB carries `idle`, `travel`, `strike`, `hit` and `defeat`. The two archers and two
clerics also carry `shot`. These clips let artists preview the poses independently.
In play, the [battle actor](../../src/Godot/EternalWars.Godot.Shared/Battle/BattleCreature.cs)
samples the joints on the combat clock so hit flashes, projectile release, movement and
cancelled playback stay in sync. The [battle scene plan](../../docs/papers/battle-scene-plan.md#articulated-creatures)
lists the joint and triangle counts and camera checks for each pair.
