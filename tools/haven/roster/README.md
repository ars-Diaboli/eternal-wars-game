# Combat model brief

Cover all 171 creatures outside Haven, keyed by [catalogue ID](../../../src/Core/data/creatures.csv).
Use the [portrait briefs](../../../docs/content/prompts/creature-icons/) and the existing battle
silhouettes as references. Reuse the [Haven](../README.md) shape library, bone naming, clip sampler,
shader and exporter. Model the entire body from all angles. Give upgrades distinct equipment,
anatomy or stance, keep weapons attached and support team colour. The same rigs stand guard on the
[adventure map](../../../docs/design/presentation/adventure-map.md#creature-guards).

Match the [resting pose](../../../docs/content/prompts/creature-icon-prompts.md#resting-poses)
on both mesh tiers. Check the hands at rest and at the release frame. Attach the shot socket
to the moving hand, string or muzzle even when there is no visible projectile at rest.

Budget the complete skinned actor with weapons and wings at 2560 × 1440 High, 15 m travel reference,
63 px/m. Keep the 2 px² review threshold and [authoring limits](../../../docs/technical/geometry.md#authoring-limits).
Use 1.5–2× the visible detail of comparable scenery. Check battle fit on the actual formation plates.

## Sylvan and Academy

Follow the [Sylvan](../../../docs/content/prompts/creature-icons/sylvan.md) and
[Academy](../../../docs/content/prompts/creature-icons/academy.md) paintings for stance,
clothing, weapons and anatomy. Compare a pair from the front, side and rear. The silver
Pegasus needs a recognisable armoured rider and the two firebirds need distinct wing arcs.
Check the stone and obsidian wing joints, four Naga hands and the continuous tail seam.
Preserve the release point of every shooter. See [portrait materials](../README.md#portrait-materials)
for the atlas and UV convention.

## Other rosters and their neutral relatives

Use the same [portrait materials](../README.md#portrait-materials) on every rig. Compare each
rank with its own portrait. Check exposed ribs, bandages and torn cloth against the darker
armour in Necropolis. Keep Inferno horns clear of the wings and the three hound jaws distinct.
View Dungeon riders and their mounts in profile. Check Stronghold weapon grips and mounted bows
at release. Keep the swamp heads readable from above and the Conflux elements distinct in shadow.
Inspect dragon wing roots from behind, then the open jaws and horn silhouette from the front.

The [dispatcher](../generate.py) chooses builders by body type. A change to a builder can
affect neutrals, Haspids or undead dragons in another group. Rebuild the full catalogue into a
scratch directory and compare the affected IDs before installing a partial export.

## Fitted size and limits

| Catalogue size | Estimated travel pixels | Travel target | Guard cap | Combat cap |
|---|---:|---:|---:|---:|
| Small | 36 × 48 | 2,100 | 10,000 | 300,000 |
| Medium | 68 × 64 | 4,000 | 10,000 | 400,000 |
| Large | 100 × 88 | 6,500 | 10,000 | 500,000 |

These are whole-body triangle limits. Build a travel mesh and a dedicated battle mesh with its own [2K material sheet](../README.md#portrait-materials).
Keep the same hierarchy, bind transforms and sampled clips on both versions.

Use local +X forward, +Y up, +Z near camera. Keep feet around y=0, head at 1.1–1.35,
the Body_C pivot at 0.39 battle units. Scale to metres for export. The game fits the
figure to its catalogue footprint. Add clearly visible limb, jaw, wing and weapon movement.
