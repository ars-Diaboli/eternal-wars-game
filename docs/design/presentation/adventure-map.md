# Adventure map

[Guide index](../presentation.md)

## Adventure map readability

Wind piles snow into banks and scours parallel ridges into ice. Exposed dry ground forms folded
channels and sandstone beds, while volcanic ground forms broken basalt shelves. Detached rock
stacks occur only off steep coasts in deep water. These forms share the surface under paths and
models and leave tile passability unchanged.

At the foot of scenery, carry the terrain across the seam in irregular patches (ADR-797).
Moss favours sheltered forest ledges. Sediment collects low, damp surfaces darken and catch
light, and snow banks against the bases of trees and stone on frozen ground. Keep paths and
entrances clear. Use the explored ground under each part of the model, including on slopes.

Carry the same local materials across site foundations, mine yards and town walls (ADR-810).
Break up the seam with low ferns, sedges or dry grass where an outer wall borders open land.
Leave metalwork, moving parts and the entrance lane clear. Loose pickups and artifacts disturb
only the ground immediately beneath them. Remove the mark when the viewer loses the object.
At creature dwellings carry the worn approach up to the raised gate, keeping the neighbouring visitor visible (ADR-863).

Keep small identifying details legible against similar ground. The Magi eyes carry their
colour across the glass petals. Pale armour picks out the fallen adventurer at dusk.
Cooler leaves and exposed stone separate the clover field and forest glen from grass.
Apply snow, regional weathering and ground contact over these finishes.

Follow the [entrance path rules](art-direction.md) for oriented sites. Check the approach
at travel zoom with a guard present and again after the guard leaves.

Group [orchards and fields](../../papers/landcare/README.md) by the season and condition of
the settlement. Mix tree silhouettes along a row. Set young shoots beside growing grain,
or cut rows beside the last standing wheat. Broken rails and regrowth mark abandoned farms.
These are fixed scenery choices in the map editor. Passing weeks do not advance the harvest.

When scenery blocks the camera, a gold diamond marks the selected rider and a small pale ring
marks a currently visible visit point. Both fade at overview distance and hide in clean captures.
The one-cell Quest Guard and Border Guards omit the ring so the scribe’s book and coloured
keyhole shields stay visible. Quest Gates and Border Gates keep the ring.
Route lights have a dark edge to keep them distinct against bright roofs, stone and snow.

At normal play zoom, players should see who can act, where they can travel and what is worth approaching
before they hover or turn on the grid. Apply these rules to art briefs, hand-built and generated maps,
rendering and map UI (ADR-582).

- **Give the current action first claim on attention.** The selected hero, route and destination lead.
  Heroes, guards and towns stand out across the scene. Sites and pickups stand out locally. A chest beside
  an oak should catch the eye before the oak. Keep terrain types distinct and group detail into patches
  with quiet ground between them. Use the [geometry and detail targets](../../technical/geometry.md#authoring-limits)
  to make interactables distinct from similarly sized scenery at 1440p.
- **Design for the view from above.** Give each role a stable silhouette across biomes and reinforce it
  with light against dark, material or clear space. Enlarge the identifying feature where needed, such as
  a roof, gate, banner or creature's wings. Keep the rider distinct from a guard and the guard's stance
  clear against similar scenery. Show stacked cut ends on collectable wood and irregular branches on debris.
- **Make movement legible.** Keep walkable scatter low and broken up. Give blockers solid mass and clear
  ground contact. Trace roads through bends, junctions and terrain changes. Where a road serves a building,
  lead the eye to its actual entry tile. Keep the guard's position and the approach it threatens clear.
  Check the route preview before implying a safe bypass.
- **Protect the view beyond the footprint.** Check where crowns, roofs, cliffs and shadows fall on screen,
  including neighbouring tiles. Leave quiet space around pickups, feet, entrances and signs. If scenery
  hides an actionable object or breaks the route, adjust its shape, placement or contrast while preserving
  the playable footprint.
- **Use accents consistently.** Preserve the [camera and UI](camera-and-ui.md#camera-and-ui) conventions for player colours,
  selection and route signs. Back up colour with shape, pattern or contextual text for ownership, danger
  and availability. Keep ambient motion, glints, mist and glow quieter than actions. Identity must survive
  a still frame with atmosphere off. Use hover and selection for detail and respect the viewer's
  [knowledge under fog](../adventure-map.md#fog-of-war) in every cue.

### Creature guards

Use [skinned travel models](../../technical/asset-pipeline.md#skinned-adventure-guards) for all 189
adventure guards in the game and editor. Battle models share their rigs and motion (ADR-819, ADR-824).
Show the creature the viewer remembers. An unresolved random guard keeps its marker until
the game chooses a creature. Anchor the feet or hover shadow to the threatened tile. Keep upgrades
distinct at travel zoom and leave the hero's banner and route visible.

Stagger the idle poses between tiles. Let a guard glance around, breathe and move its tail or wings
without stepping off the tile. Flyers rise and settle over their shadows. Keep the light on feathers
and weapons low enough to distinguish them from pickup glints and spell effects.

### Reviewing a change

1. Inspect a representative game frame at normal zoom with nearby scenery and no hover help. In a quick
   five-second look, find the hero, threat, reward and way through where present. Then preview a route
   and check its end tile and action. For shared art, compare the editor view too.
2. Stress the likely failure. Try the most similar ground colour and a contrasting terrain for new art,
   both rotation limits for tall scenery, and far zoom for small objects and road continuity. Check close
   zoom for ground contact. For lighting or detail changes compare High and Low, including deep shadow.
3. If something disappears, check a greyscale frame for weak contrast or reduce the image to judge
   silhouettes. Record the scene or seed, views checked and any remaining ambiguity.
