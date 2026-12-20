# Terrain clutter and vegetation plan

The ground should tell a player where a clearing is damp, where a path is worn and where a hillside is exposed.
Keep routes, entrances, pickups and blockers easy to read from the adventure camera. Follow the
[map readability guidelines](presentation.md#adventure-map-readability). Track delivery in the
[roadmap](../../memory-bank/roadmap.md).

## 1. Plant communities and grass

Group related plants in irregular patches with quiet spaces between them. The ranges below are approximate
spans in cells. A patch can cross tile and rendering boundaries.

| Community | Character | Span |
|---|---|---|
| Wildflower meadow | One dominant species among tall stems, occasional contrasting blooms | 3–8 |
| Fern colony | Overlapping fronds, moss and fallen leaves | 2–5 |
| Mushroom colony | Caps of different sizes and ages around decaying litter | 1–3 |
| Dry grass | Pale stalks, seed heads, bare soil | 3–7 |
| Brambles | Creeping stems, small leaves and sparse berries | 2–4 |
| Woodland litter | Drifts of leaves, twigs, pinecones and bark | 2–6 |
| Rocky outwash | Irregular stones becoming finer downhill | 2–5 |

Mix two or three compatible silhouettes locally. Use short meadow grass, taller stems with seed heads,
broad woodland blades, wind-shaped highland grass, upright marsh sedges, curled dry stems and russet tundra
tussocks. Give neighbouring patches a common lean with individual variation.

## 2. Vegetation along landscape features

Keep the travelled surface clear. Let short flattened grass at road edges grow into taller verges with a few
flowers. Place rushes, mud, small stones and exposed roots along freshwater banks. Give ponds reeds, lily pads
and duckweed in suitable shallows. Arrange washed-up material along the shore.

Extend ferns, ivy and leaf drifts onto walkable ground at known woodland margins. Let deep shade favour litter,
needles and mushrooms. Keep grass and sheltering moss close to boulders, gravel below them and thin cover on
steep ground. Favour lush growth in hollows and shorter, drier growth on exposed crests.

## 3. Long, ground-hugging shapes

Use branching ivy, exposed roots, thin forked branches, flowering creepers, leaf and needle trails, bark,
windblown grass, gravel fans, wrack, driftwood, moss and lichen. Vary length from about one to five cells.
Follow the ground, taper the ends and stop at incompatible surfaces. Keep silhouettes low and leave gaps so
players can distinguish passable litter from logs, resource piles and obstacles.

## 4. Integrate vegetation with terrain materials

Share placement information between vegetation and terrain shading. Show loam where grass thins, muted dry
straw, flattened verges, changes in grass maturity, cool moss under ferns, dark leaf litter, and subtle contact
shading. Carry the pattern into distant views. Keep roads and yards readable.

On dry and rocky ground use dust at stone edges, gravel in cracks, wind-shaped sand, salt, hardpan and lichen.
On wet or cold ground use matte soil with darker hollows, moss along peat channels, exposed stalks or stone
through snow and windblown snow beside obstacles. Reuse the terrain textures and avoid sharp tile outlines.

## 5. Specialist terrain sets

| Terrain | Proposed details |
|---|---|
| Sand | Thorn branches, desert blooms, dead roots, windblown debris |
| Beach | Seaweed strands, shell deposits, tide-line debris and wet pebbles |
| Snow | Buried twigs, dead stalks, exposed stone tips, frost-covered bushes |
| Ice | Trapped bubbles, embedded stones, frost feathers and pressure fractures |
| Lava | Charred debris, volcanic ash, crust flakes and blackened roots |
| Cursed lands | Twisted vines, dark flowers, thorns and pale fungi |
| Subterranean | Cave moss, shelf fungi, minerals and dangling root ends |
| Wasteland | Brittle weeds, dried pods, cracked clay flakes and salt crust |
| Coal mine | Coal fragments, dust, splintered wood and rust stains |

Keep decorative minerals and flowers quieter than collectables.

## 6. Environmental motion

Grass, reeds and flowers share travelling gusts. Reeds sway slowly and flower heads move more quickly.
Floating plants rise and drift as a whole at the waterline. As a visible hero leaves vegetation, nearby
blades press down and recover over 0.72 seconds. A change of viewer or level clears the effect.

On Medium and High with Atmosphere and Ground clutter enabled, a few open patches in live sight carry
tumbling woodland leaves, butterflies among meadow flowers or midges over marshes and shallows.
They shrink away between 13 and 21 m. The editor shows the underlying planting without these flights.
See [regional plants](../content/environment-gaps.md) for the species that share the existing scatter.

## Constraints and checks

Use repeatable placement, shared materials, instancing and distance-based detail. Keep every single-cell
object under **1,000 triangles**. Suggested targets for new pieces follow.

| Piece | Triangles |
|---|---:|
| Grass patch | 24–72 |
| Small flowers | 80–250 |
| Leaves or twigs | 20–100 |
| Mushroom group | 120–350 |
| Fern | 150–450 |
| Detailed single-cell clutter | 300–900 |
| Long vine or root | 100–250 per cell |

Keep surface variation in the terrain shader. Check the dense map against the existing performance budgets.
Inspect the game and editor at travel and close zoom, including slopes, biome boundaries, known and hidden
scenery, edits across chunk edges and the ground clutter toggle. Leave movement rules and saved maps intact.
