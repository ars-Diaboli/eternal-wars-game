# Interactable materials and travel views, 28 December 2026

**Closed.** The main interactable model rework is complete. The trial decisions below
record the review findings. Any further improvements will be handled through separate plans.
Creature dwellings remain outside this review.

[Findings for all 294 models](audit.csv) · [Haven, a rider and nearby sites](scale.webp) · [Woodland at dusk](woodland.webp) · [Low preset](woodland-low.webp)

## Ground treatment in play

The [adventure map](../../design/presentation/adventure-map.md#adventure-map-readability)
uses local deposits, wall vegetation and worn approaches (ADR-810). The frames below compare
the same scene before and after the ground work at travel zoom.

| Terrain | Before | With ground treatment |
| --- | --- | --- |
| Woodland | [Before](pre-f.webp) | [After](final-f.webp) |
| Marsh | [Before](pre-w.webp) | [After](final-w.webp) |
| Snow | [Before](pre-n.webp) | [After](final-n.webp) |
| Sand | [Before](pre-s.webp) | [After](final-s.webp) |

## Visual review

The audit covers 120 artifacts, 28 small interactables, 86 sites including the legacy combat place,
50 resource works and 10 town exteriors. The game placed 285 models, including the regional mines
and mills. Three generic artifact markers, four unstyled mines and mills and two unused exteriors
were staged at their fitted size with representative materials. Their frames omit placement effects.

The comparison uses seed 42, a 15 m camera and 2560 × 1440 High. Day 4 gives daylight and day 7
gives the darkest dusk available. The [geometry review](../../technical/geometry.md) expresses size as
the side of a square with the area of the projected bounding rectangle. The CSV records each model's
travel size, mesh height without separate effects, material bindings and visual finding. Existing
quarry texture UID warnings fell back to the file paths.

Town exteriors span 406–448 equivalent pixels and resource works span 157–175. The mounted hero,
chest and lane remain distinct beside Haven. At dusk, long shadows cross the road. Low adds haze,
making the lumber pile harder to see. Snow separates dark pickups but softens adjacent roof shapes.
Keep the overall scale hierarchy and shadows.

Of 919 slots, 428 have shared import bindings. The sepulchre texture sheet serves 97 meshes and
the wagon sheet serves 53. Fifty-seven models share the same five slots. Vertex colours and rooflines
usually separate them. The 117 named artifacts each have their own inventory paint.

## Material comparisons

These ten trials cover 26 distinct meshes. The images show the original audit and trial
at travel zoom. The three approved finishes cover seven models and fourteen material slots.
The CSV preserves the observations and recommendations from the original audit.

| Trial | Baseline | Preview | Decision |
| --- | --- | --- | --- |
| Magi eye inlays | [Day 7](eye-before.webp) | [Trial](eye-after.webp) | Implemented |
| Fallen adventurer | [Day 7](lost-before.webp) | [Trial](lost-after.webp) | Implemented |
| Clover and forest glen | [Day 4](grove-before.webp) | [Trial](grove-after.webp) | Implemented |
| Ore and cinnabar | [Day 7](mineral-before.webp) | [Trial](mineral-after.webp) | Consider |
| Tavern smoke | [Day 7](air-before.webp) | [Trial](air-after.webp) | Consider |
| Timber and masonry | [Day 4](finish-before.webp) | [Trial](finish-after.webp) | Hold |
| Loot hardware | [Day 4](metal-before.webp) | [Trial](metal-after.webp) | Hold |
| Fine artifact silhouettes | [Day 7](paint-before.webp) | [Trial](paint-after.webp) | Hold |
| Portal currents | [Day 7](portal-before.webp) | [Trial](portal-after.webp) | Hold |
| Tavern lantern | [Day 7](lamp-before.webp) | [Trial](lamp-after.webp) | Hold |

### Magi eye inlays

At dusk, the black and green eyes look almost identical. The tiny iris carries most of the colour. Bring the four colours out across the existing glass petals and lighten the ivory. Keep the bronze rims and the dark centre.
All four variants separate sooner at travel zoom. The red and blue still rely on hue in greyscale.

### Fallen adventurer

The cloak takes on the colour of the worn ground. The figure nearly disappears at the end of the path. Cool the pale cloth and lift the highlights on the helmet, breastplate and greave. The pose, ground and mesh stay fixed.
The armour picks out a human silhouette in deep shade, even on Low. The cloak stays subdued.

### Clover and forest glen

From above, the clover reads as grass scatter and the glen blends into nearby trees. Lighten the existing leaf faces, shift them towards cooler greens and lift the exposed stonework.
The four-leaf shapes and the gap in the glen are easier to find. Both sites stay quieter than a pickup.

### Ore and cinnabar

Both deposits are broken rock with small metallic inclusions. Their outlines converge at dusk. Warm the ore seam on the left. On the right, give the silver in the cinnabar a cool glint against the red mineral.
The deposits separate in greyscale too. The silver reads rather like ice in daylight, which makes this a trade-off.

### Tavern smoke

The pale chimney plume competes with the lit windows when the rest of the roof is dark. Use 62% of the current smoke opacity and fade older puffs faster. Preserve the drift and chimney position.
The chimney remains active while the roof stays visible. On Low the thinner tail can disappear in the haze.

### Timber and masonry

Timber and weathered stone share roughness and normal strength on 112 models. The textures and painted colours already differ. Test warmer, smoother timber and cooler, rougher masonry on a keep, market, tavern and lumber warehouse.
The change is clearest on the warehouse. It reddens the market and some roof trim at dusk. Keep the current shared finish.

### Loot hardware

Six metal slots sample the stone area of the wagon texture. The adjacent mine hardware samples brushed iron. Move only the metal UVs to the iron quadrant. Coins, jewels and wood keep their current texture coordinates.
Fittings change a little up close. At travel zoom the difference is slight, and this alone does little for the fallen figure.

### Fine artifact silhouettes

The amulet chain and slim bow lose detail against their own rarity light. Green details recede on grass. Increase the five displayed meshes by 14% around their local origins. Keep the existing rarity halos, paint and bobbing.
The gems get larger, but thin lines still disappear at distance. The halo identifies a reward more reliably than this size increase.

### Portal currents

The light behind the double chevron competes with its lower edge during the brighter part of the swirl. Reduce the bright currents, darken the centre and keep a brighter edge. The gold direction marks stay fixed.
The rim is cleaner, but the darker background also loses contrast with the shaded chevrons. Keep the current portal balance.

### Tavern lantern

The windows are legible at dusk. The entrance receives a smaller pool of warm light. Increase only the lantern’s local light by 55% at dusk. Leave the window emission, smoke and map exposure alone.
The extra light warms the wall more than it reveals the threshold. Existing window light is enough to find the building.
