# Presentation

> Part of the [game design](overview.md). Open items ❓: [open-questions.md](../../memory-bank/open-questions.md).

## Art direction
**Grim, dark fantasy** with **realistic lighting and PBR textures**, plus nods to the original (recognisable silhouettes for archetypal
creatures and buildings, heraldic player colours, iconic map objects).
- **Lighting**: physically based, low sun angles, volumetric fog, strong shadows; Godot Forward+ with SDFGI / VoxelGI or baked lightmaps, to
  be decided by a perf spike. The adventure map's light follows the week (below).
- **Palette**: desaturated earth tones on screen; player colours and interactive objects stay saturated so the map reads in a dark
  scene. The ground textures themselves are saturated, each terrain with its own colour and structure, and the light, fog and grading
  make the mood (ADR-244). On the adventure map, irregular light and dark patches follow each land surface
  across tile boundaries. Dune crests, tide marks, snow drifts, dappled forest light and fractured stone
  give the terrain patches distinct shapes that blend at biome borders (ADR-591).
  Desert sand keeps the bright highlights of beach sand with 40% of its darkening.
  The patches leave water, cliff faces and the glow of lava cracks alone (ADR-589).
- **Faction looks** (ADR-284): the owner's key paintings, one or more a town, set each faction's setting, light, landmark, buildings and
  colours; every faction asset follows them ([faction-art.md](../content/faction-art.md)). Shared: painterly realism from one camera,
  a low calm foreground, readable separate buildings, one focal point, warm light against cool shadow, magic glow only in small accents.
- **Materials**: PBR (albedo / normal / roughness), weathered and worn. **Post**: subtle grading, bloom on magic and glows only, vignette.
- **Terrain** (ADR-011, ADR-183) *(placeholder textures, objects and units)*: a smooth heightmapped landscape; the terrains' textures
  run into each other where biomes meet, over about two thirds of a tile (ADR-212), along wandering lines that do not follow the tile
  grid (a single tile of another terrain is a patch with rounded, wandering edges); a texture repeats every 8 tiles (ADR-415), its repeat hidden
  by cells that each shift it and blend into each other the same way; steep ground (past about 40°) takes the cliff picture from the sides
  (rock's picture until the cliff's own comes, ADR-478). Visual height must not contradict core tile data (cliffs = rock tiles).
- **Units** (ADR-466) *(placeholders until the models)*: creatures and heroes are figures of primitives that show their kind: a
  humanoid with its weapon, a beast on four legs, a rider, a dragon, a construct, an elemental; flyers winged, holy creatures haloed,
  demons horned. Heroes on the map ride with a tilted banner in their owner's colour and face where they walk.
  Town names sit above the gatehouse, clear of the rider. Known guards use portrait meshes where available
  (ADR-578, ADR-583). Small figures get a size boost, with a soft shadow at their feet and their caption below.
  Sparse grass blockers have a second, lower tuft and a contact shadow. Walkable grass keeps its loose profile.
- **Map objects** (ADR-627) use a model per visitable site. Doors, stairs, paving and openings lead to the
  visit position. The mounted hero stands in the opening. The pole follows the building's orientation,
  with the owner's flag above its roof. The windmill sails and water wheel turn about their own axles.
  Windows and lamps glow gently. A rotating disc and carved arrows distinguish the portals. Simple
  shapes remain available when an import is missing (ADR-492, ADR-497).
  Each town fits a 7 × 7 footprint with four free corners and a recessed gate. Its skyline follows the
  [faction paintings](../content/faction-art.md). Look for Haven's slate keep and sun belfry, Sylvan's
  branching Elder Grove, Academy's bronze orrery, Necropolis's cyan-tipped obelisk, Inferno's stepped
  furnace, Dungeon's violet crystal, Stronghold's horned lodge and the Bestiary's coiled stone totem.
  Taverns and marketplaces follow the nearest known town gate within 12 tiles on the same level
  (ADR-635). Farther away, the terrain at the entrance sets the style. A capture changes the flag.
  Look for the hanging inn sign, paired striped market awnings and shield between the dwelling towers.
  Dwellings take their style from the recruits, including Conflux and Dragon Utopia. Independent
  creatures share the neutral dwelling.
  Buildings, dwellings and hamlets turn up to 15 degrees to either side of their placed direction by tile.
  Towns, corner approaches and narrow crossings take smaller angles. A recessed gate stays
  centred on the approach. Smoke and the flagpole follow the model. Tile occupancy and paths stay fixed.
  Mines use all six tiles for equipment and stock,
  leaving the south approach clear (ADR-599). The six workshops (ADR-603) have a frame saw and log ramp, a timbered
  iron adit with rails, a gold headframe and winding house, a derrick over stepped crystal ledges, a whitewashed mercury
  works with brick retorts and a domed kiln beside the sulfur cut. The banner flies above the fitted roofline.
  The sawmill (ADR-607) stacks fresh planks between its saw and ramp. The blades move vertically and scatter
  a little sawdust on every fourth downstroke. The abandoned saw is jammed and silent.
  The ore cart pauses at the end of its rails, the gold winch raises a bucket and the crystal crane swings its load
  (ADR-611). Warm retorts and chimney smoke mark working mercury sites. Sparks and heat rise from the sulfur kiln.
  Smoke and vapor fade with visibility at their source and along their path. Ruins have still machinery, loose ropes
  and occasional falling debris. Deposits keep mineral reflections and natural sulfur vents. Seams, fragments and stock share
  the loose pile's material. The gold reflection and crystal glow stay on the exposed product. Timber frames, walls and
  machinery retain their own finishes. A shallow footing supports each yard on rolling ground.
  Resource sites turn 15 degrees left or right by tile (ADR-608). The yard fits inside its blocked tiles at either angle.
  The turn stays fixed when a deposit becomes a mine or a ruined mine reopens. Gold shares the coins' polished
  finish, with warm shadows, reflected sky and bright edges.
  Each other building has a shape of its own. Scenery follows its
  kind (peaks, water with a shore, trees, walls, ruins, dunes, rocks). Mirrored scenery keeps its intended
  silhouette and outward-facing surfaces through terrain changes and editor flips (ADR-594).
- **Object surroundings** (ADR-605) follow the current viewer's map. Building yards blend into the ground,
  with darker litter under trees and scree around rocks. Collectables leave the terrain unchanged. Removing a known object
  clears its mark. Selected hamlet models carry small work props. Crops require clear growing ground,
  and a brook mill needs an explored clear or muddy river beside its wheel to show a channel.
  These details have no collision or interaction of their own.
- **Ground contact and reflected light** (ADR-725). Trunks, stone and compatible foundations
  pick up a little soil colour where they meet the slope. On High with Atmosphere enabled,
  explored ground reflects light onto the scenery and hills screen some skylight. Keep the rider,
  guards and pickups free of the soil tint.
- **Entrance paths** (ADR-632) start at a building's visit tile or a cottage's turned doorway. Worn lanes
  run to nearby roads, or between neighbouring doors where a clear yard separates them. They stay on
  explored ground, avoid other occupied cells, steep drops and rivers, and disappear with the Roads layer.
  Cart tracks serve mines. The verge widens at a town gate and short hitching rails flank an open, level
  approach. Grass shortens under the tracks. Only actual road tiles grant the movement bonus.
- **Working hamlets** (ADR-618). Wind turns the post mill's sails and stirs the cloth drying outside
  weavers' and dyers' houses where the yard is clear. Water flows through the millrace and turns the
  brook mill's wheel only while its connection is visible. Cottage, farmhouse and mountain home chimneys
  trail smoke in the breeze. The same gust passes through treetops and catches the light on grass tips.
  Fog hides the plumes. This activity adds no units or creatures.
- **Local illumination** (ADR-639). Gate and workshop lanterns light nearby stone and ground.
  Crystal seams pulse softly, hot fissures light the surrounding crust and furnaces shed occasional sparks.
  Light follows the turned building, including regional inns, market stalls and dwelling braziers.
  Each lifting paddle sprays water from the millrace. Petals drift from the mystical garden with the breeze,
  motes rise from shrine books and glints follow the tilted rim of a portal. Small particles fade at overview
  zoom. Fog suppresses the local effects both at their source and on the surface behind them.
- **Regional materials** (ADR-661). Fixed buildings take a finish from the majority of their blocked
  cells. A tie keeps the original surface. Dust gathers on desert roofs, moss and damp streaks spread
  over marsh foundations, and woodland walls carry lichen and trailing growth. Highlands expose stone,
  lava leaves ash and soot, cursed masonry cracks and underground walls show damp mineral seams.
  Yard pieces follow their own tile. Flags, monsters and pickups retain their identifying colours.
- **Winter scenery** (ADR-604) uses conifers on snow where available. Snow collects on the exposed upper
  surfaces of nature models. Each tree and its undergrowth follow their tile. Autumn tundra stays bare.
  Towns, mines, deposits and other fixed sites collect snow on roofs and ledges (ADR-606). A structure or
  single scenery model takes snow when a majority of its blocked cells are snow or ice. Only sites without
  blocked cells use the entrance tile. Walls retain their colour, mine resources stay identifiable and
  loose pickups, guards, flags, water and volcanic effects keep their own materials.
- **Object labels** (ADR-602) are off by default. Enable “Show adventure map object labels” under F10 → Settings.
  A caption appears only once the player has explored the entrance. Hover extends the viewing range of eligible captions.
  The editor keeps its labels independently.
- **Tile grid** (ADR-183): an overlay of thin lines on the tile edges, a setting on this computer: "Show the tile grid on the map" in the
  F10 menu's "Settings" tab, off by default; the map editor has its own "Grid" box, on by default.
- **Ground clutter** (RMG-20, ADR-425, ADR-434, ADR-554, ADR-562, ADR-623, ADR-625) grows in irregular colonies
  with quiet ground between them. Neighbouring wildflowers share a dominant species. Short and tall meadow grass,
  broad woodland blades, windblown highland grass, marsh sedges, dry stems and tundra tussocks bend with the breeze.
  Grass shortens along roads, thins on steep ground and grows taller in hollows. Ferns, ivy and leaf litter spread
  from woodland edges. Rushes favour wet banks and floating plants grow in shallow water.
  Up to three small pieces per tile add local detail, including desert blooms, kelp, frost bushes, frozen shale,
  cinders, dark flowers, cave fungi, clay flakes and mine timbers. Low vines, roots, branches and drifts of leaves,
  gravel or wrack can span several cells. They stop at terrain changes, roads, rivers, known objects and unexplored ground.
  As grass fades with distance, moss, mud, worn soil and contact shade carry the same pattern across the surface.
  [Decorative density](../technical/geometry.md#decorative-density) falls gradually for small grass
  patches, daisies, bramble runners and [regional plants](../content/environment-gaps.md).
  Returning to the same zoom restores the same plants. [Environmental motion](ground-cover-plan.md#6-environmental-motion)
  includes recovering grass and floating leaves. Airborne details appear only in live sight.
  Clutter is passable and absent from map files and saves. The same terrain and known surroundings give the same
  placement. **Ground clutter** in F10 → Settings and the editor's View menu controls this layer. Both default to on.
- **Relief** (ADR-075, ADR-181, ADR-182, ADR-478, ADR-483, Warcraft III-like): looks only; no rule, the AI or a battle reads it, and the
  battlefield stays flat. Walkable ground lies between **0 and 4 cell widths** high, water below 0, impassable rock above 4; a corner
  where water meets anything else is the shoreline: at 0 a beach; beside walkable ground it may stand up to 4, the lip of a **cliff coast**
  dropping straight into deep water (its bed a cell down at the first corner). The height is the map's own data, one value **per tile corner** in steps of
  1/8 cell width, so tiles always meet; the [generator](random-maps.md#relief) sets it by terrain and the
  [map editor](tools.md#map-editor) reshapes it within the same limits. Heights by terrain *(placeholders)*: swamp and ice 0–0.25; beach
  0.5; sand 0.75; grass, dirt and cursed lands 1; forest floor and subterranean 1.25; wasteland 1.5; snow 2; rough 2.5; highlands 3; lava
  3.25; rocky ground 3.5; shallow water's bed −0.25 (flat); deep water's bed sinks 0.5 a corner from the shore, down to −1.5.
  **Cliffs**: impassable rock rises from the walkable ground at its foot, 2.5 cell widths at its edge and 0.75 more each corner further
  in, broken by crags; the 3D view lifts rock up to 1.5 more by how much rock surrounds a point, so a rock wall one tile wide stands up
  and its corners are rounded. **Water** lies at height 0 over deep and shallow water. Temperate and tropical water show the bed near
  shore, turn opaque with depth and have travelling crests and broken foam. The ground changes to the bed at the waterline.
  The view evens out the eighths' small terraces
  on walkable ground (a corner with walkable ground round it is drawn as a mean of its near neighbours within 2 eighths of it, and of the
  beach's corners near it, so a bank slopes evenly down to the water), evens out the bed, and rounds the waterline, so a diagonal shore
  follows a continuous slope even on flat maps. Beyond the last playable cell the water shallows into an irregular
  strip of exposed bank before the outer cliffs (ADR-626). A cliff coast's edge follows the coast's line, with larger
  height changes drawn as stored.
  Objects stand on ground levelled to their entrance's height; heroes walk over the slopes; roads, rivers and route markers lie on the
  ground; a click picks the tile under the cursor on any slope. Underground has the same limits and no
  drawn ceiling. Older maps get their terrains' heights, blended, when loaded.
- **Natural landforms** (ADR-609). A long swell carries low grassy hills, wind-shaped dunes and deeper
  snowdrifts. The forms blend across terrain boundaries and fade out at the waterline. Cliff faces show
  inclined strata. Existing rock obstacles carry broken shelves and loose stones, with moss on grass,
  red sandstone in the desert and snow-capped slate in alpine passes. Gravel shows through shallow fords.
- **Forest edges and foothills** (ADR-624). Adjacent trees form a canopy across separate obstacles.
  Tall interiors taper to lower crowns around clearings. Trees beside explored water and visible fresh
  or muddy channels grow fuller. Fallen trunks lie along the slope and large boulders sit partly buried.
  Mountain and mesa shelves step down toward exposed sides, with the lowest fragments facing downhill.
  Sheltered mountain margins carry occasional local shrubs. These details belong to the blocked scenery.
- **Cliff faces** (ADR-622). Rock shelves project from steep slopes, with broken seams across the beds.
  At a cliff coast the ground cover follows the curve of the lip and exposed stone darkens at the waterline.
- **Water by shoreline** (ADR-580). Water tiles touching at an edge or corner share one surface per level. Each distinct bank tile
  except impassable rock casts two votes. Lava favours molten crust, wasteland favours acid, cursed lands favour maroon water,
  underground and coal mines favour subterranean water, swamp favours peat water and sand or beach favours tropical water.
  Grass and forest floor favour green ponds for bodies of up to six tiles. Other banks favour temperate water. Nearby palms,
  marsh plants, mires, backwater scenery, volcanoes and woodland contribute one vote per occupied tile. Ties and empty shores
  use temperate water above ground and subterranean water below. Walkable shallows exclude lava and acid. Surface choice
  affects appearance only and is recalculated when the editor changes the banks or scenery.
  Shore foam follows the waterline. Sunlit ripples play across the shallows of temperate and tropical water
  and green ponds, fading into the deeper water colour (ADR-614).
- **Pickups** (ADR-437, ADR-484, ADR-587) read by shape and material. Piles turn 30–45° off the grid.
  Loose piles share their mines' moving reflections (ADR-615). Light travels along coin rims, catches iron facets
  and shifts inside red crystals and mercury flasks. Small wisps rise from sulfur. Wind lifts sawdust from cut logs.
  Loose lumber and its sawdust use 80% scale. The light spans the same area as for other resources.
  Coins in an open treasure chest catch the same moving light as loose gold. Small flashes pick out individual gems.
  A soft light picks out the silhouette of a resource pile in its own colour. Chests, Pandora's Box and loot
  that disappears on collection have a warm glow. It fades under fog and stays quieter than artifact light.
  Campfire flames rise between the logs, with drifting sparks and coals inside the stone ring.
  Treasure and mage chests show their contents. One loose lid bridges three square supply crates.
  Sealed Pandora’s Box and the fallen adventurer have inspection names without floating captions.
  Artifacts float at 70% of model scale. Their rim, glints and soft light spilling onto the ground
  match the hero screen's rarity colours, including green for set pieces. Each catalog entry
  has its own model. Inscribed scrolls use the model for their spell level. Unresolved random
  pickups retain their tier shapes (ADR-592).
- **The week's light** (ADR-489): the adventure map is lit by the day of the week, a look only: day 1 dawn (a low rose sun in the east,
  mist in the valleys), day 2 morning, days 3–5 full day, day 6 a golden afternoon, day 7 dusk (a low orange sun in the west, a violet
  sky, fireflies over grass, forest and marsh). A new day's light eases in over 3 s. The underground keeps one steady light.
- **Surface lighting** (ADR-621). With Atmosphere on, cool skylight fills the shade under roofs and trees.
  Shadows stay sharp at contact and soften with distance on High and Medium. Cloudy weather diffuses the sun.
  A faint haze starts beyond the camera focus, strongest in low places at dawn and dusk. It fades in deep shadows.
  On High, ground-truth ambient occlusion (GTAO) darkens crevices and the bases of trees and buildings.
  Short screen-space contact shadows anchor feet, grass, fences and props. Keep the rider and route
  easy to distinguish from dark ground during pans and after a handover (ADR-719).
- **Image stability** (ADR-723). On High with Atmosphere on, use temporal antialiasing on the adventure
  map. Keep wind moving through the canopy, maintain small gaps between branches and preserve the
  sharpness of labels and interface text. On High and Medium, soften glints smaller than a pixel.
  Keep the colour of glowing pickups, spells and lava visible in crevices.
- **Atmosphere** (ADR-488): the map is drawn with screen-space ambient occlusion, a thin mist lying in the low ground (a volume of fog
  thickest at the bottom, thicker at dawn and dusk), cloud shadows drifting over the ground and the water, and a colour grade by the
  ground the camera looks at, eased as it moves (warmer over sand and lava, cooler over snow, drained over cursed lands, a little
  muted underground). The opaque scene receives this grade before the fog of war, so stars, clouds and parchment keep their colours.
  Bloom lifts only what is brighter than white: the pickups' glow, lava and spells, on the map and
  in battle. A graphics setting on this computer: **"Atmosphere"** in the F10 menu's "Settings" tab, on by default; off drops the
  occlusion, the mist, the cloud shadows, the grade, the wind and the birds (the week's light and the bloom stay).
- **Local weather and water** (ADR-659). Showers move across explored rainy regions. The ground stays
  damp briefly and drops make rings on open water. Snow gathers behind obstacles. Occasional dust
  devils, shafts of sun, heat shimmer and cold-water wisps stay local. Atmosphere turns weather off.
  Nearby visible banks, trees and buildings reflect in open water where the camera can see them.
  Broken ice, floating debris, submerged plants and fallen branches are decorative. Only a road
  crossing gives a bridge's movement benefit.
- **Zone atmospheres** (ADR-574). Use the map editor's Atmosphere tool to paint a region or Fill a connected
  patch of the same terrain. Erase restores the automatic biome. Preview shows the result in the editor with
  medium effects and no sun shadows. Templates offer the same parameters and a seeded choice per zone.
  Automatic follows the week on ordinary land and picks a characteristic look on special terrain. Weekly
  uses the normal day light. The 38 named looks include eight general presets and three each for volcanic,
  frozen, cursed, underground, coal, marsh, desert, tundra, forest and coastal regions.
  Intensity blends the look with the ordinary week. Blend tiles (1–12, default 6) controls camera adaptation
  across the border. Weekly light lets the time of week modify the look. The sun's direction is shared.
  Weather controls gentle variations in light and gusts. Wind sets their base strength. Particles and Sound
  enable local effects and ambience. Only explored cells contribute. A filtered terrain tint marks local
  differences while the camera adapts to a new region in about three seconds. Moisture darkens hollows
  in matte ground (ADR-629). Marshes have bands of brown peat, cool moss and olive hummocks. Ice, cliff faces
  and open water keep their own light response. Low graphics omits
  weather particles. These settings never change movement, encounters or battle rules.
- **Graphics level** (ADR-530, ADR-552): how much the 3D scenes may cost the graphics card, a setting on this computer beside "Atmosphere":
  **High** (default) draws the whole look; **Medium** leaves out ambient occlusion and screen-space contact shadows,
  draws the mist as height fog (still thickest in the low ground) and half the fireflies, and draws the scenery and
  object models from their light textures (256 px a side against the full set's 1024, a sixteenth of the video memory; softer only at the
  closest zoom, from the next game begun or loaded, ADR-552); **Low**, for integrated
  graphics, also leaves out the bloom, the fireflies and the void's nebula (its stars stay), draws smaller hard shadows nearer the
  camera and the 3D scenes at a base scale of three quarters of the window's resolution. On Low the adventure map samples
  one pattern per terrain, varying its coordinates smoothly to hide repetition. Neighbouring terrain types still blend by height,
  and the colour, lighting and glow maps move together (ADR-705). The level holds on the map, in battle
  and in the town scene. The "Atmosphere" switch keeps its meaning (the mood on or off) at every level.
- **Map resolution** (ADR-725). In F10 → Graphics, Auto adapts on integrated graphics and keeps the preset
  scale elsewhere. Fixed keeps the preset on any adapter. Dynamic lowers 3D resolution when the GPU
  falls behind. Dynamic (FSR 2) reconstructs the picture using previous frames. It can preserve finer
  detail and costs extra video memory. The HUD stays at full resolution. Cinematic views, towns and
  battles use the preset. On High and Medium, sustained GPU load also reduces weather and fireflies.
  Selection markers, routes and action effects keep their normal timing.
- **Scenery detail distance** (ADR-673, ADR-720, ADR-721). High retains finer shapes and surface detail farther away.
  Low switches sooner. This covers [map models](../technical/geometry.md#map-pilot-levels) from ground cover
  and trees to guards, pickups, artifacts, mines, sites and town exteriors. The graphics preset determines
  which textures are loaded. Preserve the outlines of wings, rewards and entrances as the camera moves.
- **Editor hardware** (ADR-590, ADR-705). The map editor supports Medium and High only. Low-end hardware, including the
  Zen 4 integrated Radeon, is outside editor support. The editor shows the whole map. Its "Model textures" preference
  selects High (1024 px, default) or Medium (256 px) from the next map opened. Both keep native rendering and full
  terrain shading. The [editor timing target](../technical/development.md#editor-timing) is 120 FPS while painting
  on the RX 7900 XT. [Map detail](../technical/geometry.md#map-pilot-levels) adapts independently.
- **Memory** (ADR-558): how much the game keeps loaded to spare a wait, a setting on this computer below "Graphics": **Auto** (default)
  keeps the town scenes of the factions the people at this screen hold (their towns', each person's in the town list's order, at most
  eight) while the computer's free memory leaves 2 GB over and the game's video memory leaves room under the town scene's 1 GB for one
  more and for one to open after it; one goes when no room is left to open one; on the Low graphics level it keeps one. **Keep more** keeps one a faction whatever the computer reports; **Keep less** keeps one.
  A kept town scene opens at once. Local hot-seat games can prepare model files for starting areas of up to 128 remembered
  objects. With one town layout kept, only the next two local players are considered at a time. This does not reveal
  other players' maps or run in a LAN game (ADR-666).
- **No first-sight stutter** (ADR-494): as a game begins, every way the map draws something (the water, the glows, the effects, each
  kind of object) is drawn once out of sight, so the first time one comes into view does not stall a frame.
- **A living world** (ADR-489): trees, shrubs and ground plants sway in the wind (a vertex shader; stiff pieces such as pebbles, bones,
  leaf litter and logs not, and the nature models keep their normal and roughness maps and let light through their leaves);
  water laps on the beaches (bands of foam running up the shore and back); a few birds circle near the camera, on the surface;
  flags ripple on their poles and a thin column of grey smoke drifts from each town's chimneys (ADR-529).
- **Adventure flags** (ADR-211, ADR-683). Cloth shows the last known owner's colour, grey for neutral sites.
  A town bears its own faction's figure, even after capture. Mines, dwellings and resource providers bear the
  starting faction of the owner the viewer last saw. Their flags stay plain when neutral or when the owner
  started without a town. The editor previews the first owned town by id and leaves a random faction unresolved.
  Light or dark stitching contrasts with the cloth and fades at overview distance so the colour remains clear.
- **Adventure map reactions** (ADR-645). At 4, 8 and 13 permanent building and dwelling levels, a town gains
  details inside its courtyard. Only the last observed stage appears in fog. Weekly recruitment stock leaves
  dwellings unchanged. During a witnessed mine capture the old flag lowers, the yard changes hands and the
  new flag rises. A cleared ore mine sheds its boards. Neutral or abandoned mines are dark, still and quiet.
  Riders leave brief hoofprints on snow, stir dust on dry ground and brush nearby vegetation. The viewer must
  see the rider and both ends of a step as it happens. Battle approaches and subtle, fading ground scuffs
  are restricted to participants with direct sight. Losing sight removes the marks.
- **Effects** (ADR-487, ADR-587) include glints rising over artifacts.
  In battle each spell bursts in its school's colour on its target (fire orange, water blue, air pale cyan, earth
  ochre, others violet), a spell on an area at its centre and on each stack it hurts; a lasting spell, healing (green) or a revival
  (gold) rises round the stack as a glow. Effects play with the battle's
  animations (not in quick combat or at instant speed).
- **Roads and rivers** (ADR-428, ADR-482): painted strips laid along the paths. A road follows a smooth line through its tiles: round
  at each turn, inside the corner tile, and wavering a little on straight stretches as HoMM3's hand-drawn roads do (each tile's point
  pushed up to 0.12 of a tile sideways, fixed by its place). Dirt tracks sink into wagon ruts with occasional mud,
  gravel crowns rise above the shoulders and uneven cobbles crack or give way to exposed foundation.
  At wider junctions wheel tracks sweep between connecting roads. Snow and sand drift over quiet verges,
  and wet wheel tracks darken at riverbanks. Loose stone and small weeds break up the eroded verge.
  Some forks carry a wooden sign pointing along two exits. Milestones mark occasional straight stretches
  and low stone courses support steep cuts and the outside of uphill switchbacks. A few longer
  courses have a lintelled drainage opening (ADR-583, ADR-600, ADR-632).
  Rivers follow a recessed bed that widens at bends and confluences. Gravel bars, wet silt, reeds,
  exposed roots and occasional driftwood break up the banks. Every connected river drains toward one outlet.
  An end facing a lake or sea takes priority. Inland, water runs from high or mountainous terrain toward a
  lower end. Tributaries, junctions and rock wakes follow the same current through local rises. Closed loops
  keep one direction. Downhill reaches can form rapids and cascades (ADR-646). A coastal outlet
  meets the water at a low outlet or falls over the cliff, with spray at the foot and icicles on frozen banks.
  Shallow shelves reveal cobbles. Lily pads gather in quiet ponds and peat channels (ADR-634).
  Lava moves more slowly under patches of cooling crust. Dirt roads always ford the river over wet gravel.
  Gravel roads occasionally cross on timber spans with stone supports. Cobbled roads favor low masonry
  arches. Both require suitable approaches and have small drains along the edges. Spans are about
  one tile long and less than half a tile wide, with no other bridge within four tiles.
  Known towns, dwellings, taverns, markets and inhabited hamlet buildings within five tiles make
  bridges more likely. Here a roofed shrine can replace a cobbled road's milestone (ADR-669).
  The road-to-road movement bonus applies at both fords and bridges (ADR-598, ADR-614).
- **Fog of war** (ADR-099, ADR-176, ADR-179): a smooth fade from visible to hidden over about two tiles, never a hard cell edge, so a revealed
  circle reads as a round clearing; a partly explored object shows its explored part.
  Choose one of three looks in Settings on this computer (ADR-636). **Dark** (default) shows the Celestial Abyss.
  Sparse dust clouds, fine threads and translucent blue veils drift between occasional violet nebulae.
  Blue-white, ivory and amber stars twinkle above the haze, with occasional shooting stars.
  **Clouds** shows sunlit cloud banks with blue-grey folds and drifting wisps.
  **Parchment** shows a compass rose and scrollwork on warm paper. An irregular ink wash with fine hatching follows
  the explored boundary. Revealed tiles open over 0.9 s as the hero's step plays. Large reveals open in a wave from their middle.
  In Refog, all three looks show [remembered land](adventure-map.md#fog-of-war) in subdued slate blue.
  **Map edge** in Settings (ADR-610) marks the explored outer boundary independently of the fog look.
  **Cliffs and mist** (default) shows broken rock fading into drifting mist. **Ornamental frame** traces the edge with engraved bronze.
  The land and water extend one tile past the playable area. Along the broken rim, stone shows through the
  ground in patches, leaving snow in the hollows (ADR-630). A single cliff drops to 12 tiles below sea level.
  Irregular shelves project from the face.
  Chipped blocks catch the light above dark fractures and rusty seams. Thin wisps cross the seams while denser clouds
  drift across lower shelves. The outer wisps fade unevenly into the sky
  (ADR-612, ADR-613, ADR-616, ADR-617, ADR-619, ADR-620).
  On parchment the rock fades into ink. Both edge styles fade under unexplored fog.
  Where nothing is drawn, only the fog shows. Without a viewer (the map editor, the replay's whole-map view) the whole map is clear, with the chosen backdrop around it.
  Rendering only: the rules keep cell-by-cell visibility.

### Regional landscapes

Sheltered and exposed stretches of the same terrain blend across many tiles (ADR-635). Elevation,
wind-facing slopes and local dampness affect the pattern. Meadows thin into summer grass, fallen
leaves give way to moss, and the channels in marsh peat widen on damp ground. Sandstone bands yield
to dune crests and powder to wind streaks. Local stone, ash, soil or snow shows through worn yards
and approaches. Ground type, travel costs and the height of the surface stay the same.

### Landscape history and site motion

Broken paving, shingle washes, old slips and excavation timbers follow the ground. Scattered
foundations, discarded shields, abandoned fires and wagon fragments suggest earlier use.
An occasional dry ruin carries a collapsed aqueduct. These pieces have no visit action.
Remains on open ground are low enough to cross. Old shields never indicate a recent battle.

At close range the factory hammer and bellows share a cycle. An observatory near explored
water sweeps a faint beam. Ice drips, small stones fall intermittently and gusts carry litter
through ruins. On fertile ground, vegetation gradually takes over an abandoned mine during
the first 28 days and disappears when the mine is restored. The effects respect current sight.

## Adventure map readability

Wind piles snow into banks and scours parallel ridges into ice. Exposed dry ground forms folded
channels and sandstone beds, while volcanic ground forms broken basalt shelves. Detached rock
stacks occur only off steep coasts in deep water. These forms share the surface under paths and
models and leave tile passability unchanged.

When scenery blocks the camera, a gold diamond marks the selected rider and a small pale ring
marks a currently visible visit point. Both fade at overview distance and hide in clean captures.
Route lights have a dark edge to keep them distinct against bright roofs, stone and snow.

At normal play zoom, players should see who can act, where they can travel and what is worth approaching
before they hover or turn on the grid. Apply these rules to art briefs, hand-built and generated maps,
rendering and map UI (ADR-582).

- **Give the current action first claim on attention.** The selected hero, route and destination lead.
  Heroes, guards and towns stand out across the scene. Sites and pickups stand out locally. A chest beside
  an oak should catch the eye before the oak. Keep terrain types distinct and group detail into patches
  with quiet ground between them. Use the [geometry and detail targets](../technical/geometry.md#authoring-limits)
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
- **Use accents consistently.** Preserve the [camera and UI](#camera-and-ui) conventions for player colours,
  selection and route signs. Back up colour with shape, pattern or contextual text for ownership, danger
  and availability. Keep ambient motion, glints, mist and glow quieter than actions. Identity must survive
  a still frame with atmosphere off. Use hover and selection for detail and respect the viewer's
  [knowledge under fog](adventure-map.md#fog-of-war) in every cue.

### Reviewing a change

1. Inspect a representative game frame at normal zoom with nearby scenery and no hover help. In a quick
   five-second look, find the hero, threat, reward and way through where present. Then preview a route
   and check its end tile and action. For shared art, compare the editor view too.
2. Stress the likely failure. Try the most similar ground colour and a contrasting terrain for new art,
   both rotation limits for tall scenery, and far zoom for small objects and road continuity. Check close
   zoom for ground contact. For lighting or detail changes compare High and Low, including deep shadow.
3. If something disappears, check a greyscale frame for weak contrast or reduce the image to judge
   silhouettes. Record the scene or seed, views checked and any remaining ambiguity.

## Compact controls

Keep the interface compact (ADR-204, ADR-691). Prefer a single recognisable icon or image for a button, control
or visual label. Show the control name, any shortcut and a short explanation in the status bar on hover or focus.
Keep the name available to assistive technology and scripted input. The map editor uses tooltips where it has no status bar.

- **Check recognition at play size.** Look at the control alongside its neighbours before hovering. Give each action
  a distinct silhouette and consistent meaning. If two icons look alike, improve the artwork, contrast, scale or spacing
  first. Keep click targets easy to hit. An absent caption alone is no reason to add text.
- **Keep useful information visible.** A creature portrait can carry its stack count and a resource icon its amount.
  Leave off captions that only name the picture. Detail pages, reports and other views designed for reading or
  comparison can use persistent names, column headings, units and explanations. Judge each part by its purpose.
  A report can have labelled columns and a compact toolbar.
- **Show one choice as pressed** (ADR-692). In the game, use a group of icon buttons for mutually exclusive
  controls. Keep the active button inset with a distinct rim while the other buttons stay raised. Hover and focus
  can preview another choice without changing the selection. Do not use radio buttons. Keep independent on/off
  settings as checkboxes and mark only the selected entry in a dropdown list.
- **Use a consistent selection highlight** (ADR-697, ADR-700). Use the player's assigned colour when the player is
  known. Otherwise use the same beige (`#E0B060`, `UiTheme.Accent`) as the titles, headings and small icon details.
  Keep the high-contrast palette available. Give selections and highlights the same rim thickness
  and glow intensity at the same UI scale across buttons, slots, lists and panels. Keep the saved choice inset
  when the pointer or focus moves. Preserve independent warning, ownership and availability cues. Check all
  player colours, the fallback and high contrast on both light and dark artwork.
- **Say it once** (ADR-694). Avoid repeating a title in adjacent headings, panels or controls. When a status
  bar already shows the command name and shortcut, start the neighbouring description with the effect or the
  reason it is unavailable. For example, pair “Quick combat [Q]” with “Finishes the battle immediately.
  You cannot resume manual control.” Keep warnings, prices and other consequences intact.
- **Separate groups with space** (ADR-696). Leave a clear gap between neighbouring edges. Avoid double borders,
  frames around rows of bevelled buttons and dividers pressed against controls. Reuse the town's two-column
  grid in narrow panels. Keep the same reading order, button size and status hints as a single row.
- **Show what the action affects** (ADR-696). A similar verb can have very different consequences. Use
  distinct silhouettes for the targets. Dismiss stack shows a stack with a removal mark and Dismiss hero
  shows a portrait with that mark. Before committing, identify the creature type and count or the named hero
  and affected belongings. Check the two actions side by side at play size, including disabled states.
- **Share army controls** (ADR-696). Across hero, exchange and town, show Split as a fork, One as a stack
  sending out a single unit marked “1”, Spread as equal columns, Singles as one unit in each of several slots
  and Gather as inward arrows. Retain the actual army count. Space the final action (Dismiss stack or Send kind)
  apart from the shared commands. Check One and Singles at the smallest town size before removing captions.
- **Check the exception.** Before proposing a permanent label, identify what the player needs to read while acting or
  comparing and why the status bar cannot serve that need. Keep explicit choices and consequences clear. For example,
  the End turn hourglass stands alone, while its confirmation names the affected heroes, shows their remaining
  movement and offers “Cancel” and “End the turn”. Keep spell descriptions, recruitment costs, campaign objectives,
  setup field labels and report headings visible where players need them (ADR-699).

## Camera and UI
- **Loading and screen transitions** (ADR-642). The home menu sits against the shaded side of a Gothic cloister.
  New games show The War Council. Saved games and replays show Necropolis. The bar advances at generation and world-building milestones.
  Cancel is available during generation. In Graphics, Screen transitions offers Normal, Reduced (brief fades) and
  Instant. Input is available as pages open. Hero movement and combat retain their own speed settings.
- **Camera** (ADR-022): tilted **15–30° from vertical** (more tilted zoomed in), **rotatable ±45°**, zoom, pan. It glides (ADR-485),
  easing in and out over 0.35–0.9 s by the distance, to the hero picked (Tab, the hero list, a new turn's first hero) and to what the
  shown events point at (a computer hero coming into sight, a battle's place); it jumps between levels; panning by hand stops a glide.
  Manual panning eases at both ends and wheel steps accumulate into a smooth zoom (ADR-654). The camera follows
  a fraction of explored relief at close range. Where trees cover the selected rider, the overlapping branches
  fade. The strategic view stays in focus.
- **Screenshots and cinematic view** (ADR-654). F11 hides the interface, route, selection, grid and labels.
  F8 frames the location from a lower angle, centring the courtyard at an explored town gate.
  F7 starts a four-second flyover. Use WASD, Q/E and the
  wheel to reframe. In either mode, Ctrl+1 through Ctrl+9 store views and 1 through 9 recall them for this
  viewer and level until the game closes. Esc restores the play view. F12 saves a clean PNG in
  `user://screenshots` from any adventure view. Fog and turn timers still apply. In Graphics, Cinematic
  depth of field toggles soft focus for F8 and F7 only. It starts on.
- **UI**: a HoMM-style side panel on the right, or the left when mirrored (ADR-191, ADR-309, ADR-313): the minimap in a framed panel in
  the top corner, which takes the clicks on it, and the town list in its own panel below; the hero list at the other edge; the bottom row above the
  status bar; the resources on the top bar and the calendar (date, week's event; a tournament's countdown, "Battle in 5 days", ADR-366) on
  the status bar's right end (ADR-225, ADR-309);
  full-screen town and hero screens. F10 opens Save and load, Settings (hero travel, tooltips, hints, map options and language),
  Sound, Layout (timeline, mirror, UI scale and panel opacity), Graphics and [Battle](#battle-screen).
- **Bottom row** (ADR-309): above the status bar, framed panels of one height: from the edge away from the minimap the selected hero's
  card and its army strip, from the minimap's edge End turn and the action buttons (mirrored with the layout). With no own hero selected
  the card and the strip are hidden and the others keep their places.
- **Hero card** (ADR-309, ADR-310): the portrait as tall as the card, the same margin to its frame all round (a click opens the hero
  screen), two thin bars beside it (movement green, experience to the next level gold; the numbers in their tooltips), then three rows:
  the level and name ("Lv 3 | Orrin"); Attack, Defence, Spell power and Knowledge; morale and luck as icons with a signed value ("+2",
  "−1") and the mana left as an icon and a number (the maximum in its tooltip), then "Hero 1/1" when the player may have only one hero (a
  tournament's, ADR-366; why in its tooltip); the card 360 px wide.
- **Army strip** (ADR-309, ADR-653). All seven slots are square when they fit beside the other controls.
  Otherwise they keep their height and narrow to a 2:3 ratio. Empty slots are dim. Each stack shows the creature portrait and a
  large count. Hovering shows its name on the status bar. A click opens the hero screen and a right click opens the creature's information window.
  If the compact strip still needs more room, its inner end fades out over the map. Hovering reveals the full strip over the
  action buttons. Where the cut would leave the strip under half its compact width (ADR-315), the action buttons move up, just above
  the place they leave (beside the minimap's panel, towards the middle, where they would cover it), and the strip takes that place; a
  list whose foot would stand under them stops above them.
- **Action buttons** (ADR-210, ADR-309, ADR-316): two rows of four square icon buttons: Move (Space), spell book (C), kingdom (K),
  quests (Q); puzzle map (P), dig (G), marketplace (M), menu (F10). The hero screen (H, the hero card) and the level switch (L, the
  minimap's caption) have no button. No labels: each one's name and key
  come from one hotkey table, which the keys also follow, and show on the status bar ("Dig [G]"); a greyed button adds why ("Move [Space]
  · Click a cell to plan a route first"). Move walks the selected hero along the route shown on the map; it is greyed with no hero, no
  route of its or no movement left today. The spell book and dig act on the selected hero and are greyed without one (the spell book also
  when the hero has none); the marketplace without a town marketplace. In the replay viewer Move and the spell book, dig and marketplace
  buttons are greyed. The spell book opens over the map ([Spell book](#spell-book)): the adventure spells cast from its pages, the
  battle spells and warcries explained. Show an open document with a seal for Quests (ADR-698).
- **End turn** (ADR-204, ADR-309, ADR-310) uses a 72 px hourglass centred in a square tile as tall as the bottom row.
  The tile has a single frame and no caption. Hovering shows "End turn [Z]" and the current day on the status bar.
  Seven dots mark the days of the week near the tile's edge, starting at the top and continuing clockwise.
  Past days use the player's colour, today adds a soft glow and future days are grey. The hourglass brightens under the pointer,
  dims during another player's turn and is absent from the replay viewer. If a hero can still move, clicking the hourglass or
  pressing Z opens a centred question such as "Mara and Aldric can still move. End the turn?" Choose End the turn or Cancel.
  Z or Enter confirms, and a new turn closes the question.
- **Top bar** (ADR-309): the six resources (short amounts past 6 digits for gold and 4 for the others, the full one in the tooltip) in the
  top corner away from the minimap, within the status bar's 16:9 width, on a layer over the full-screen panels. The town, hero and exchange
  screens stop short of it, and while one is open it runs across that width.
- **Status bar** (ADR-186, ADR-204, ADR-309): a narrow stripe along the bottom of the adventure map, as wide as the screen up to 16:9 and a
  centred 16:9 width on a wider screen. The battle, town and hero screens and the screens before a game have the same stripe; windows over
  a screen use that screen's bar; the map editor keeps pop-up tooltips. On the left the subject: the icon and name of what the pointer is
  over (a HUD control's icon and label, a town building's name, the hero, object or ground under it on the map), then a divider and the
  detail: the subject's description while the pointer is over it (a control's tooltip, a building's state, a map object's wording by
  ownership: "Yours: +2 ore a day" against "Produces 2 ore a day when captured"), else the latest message; the hotkey hints are the
  first. The detail is always one line (a description's line breaks become " · "). While the bar shows, a short tooltip (up to three lines
  and 120 characters after translation) appears there alone, including on artifacts. Longer tips keep their pop-ups.
  For lengthy descriptions with a sheet, the bar gives the inspection gesture (ADR-506, ADR-685). On the
  adventure map the calendar is on the right (ADR-225). On the adventure map the menu is one of the action buttons; in battle the
  "Menu [F10]" button stands on the bar's right end, and before a game and in the replay viewer's battles in the bottom right corner. In
  the replay viewer the bar stands above the viewer's bar. What it says in battle is in the [battle screen](#battle-screen).
- **Icon buttons** follow [Compact controls](#compact-controls). Use square buttons with 48 px icons in bars and panels,
  36 px in the adventure and battle action grids and 32 px in rows, window headers and the replay viewer's bar.
  Replay actions include Play/Pause, Next turn, Next day, Skip to the result and Play from here (ADR-309).
  Keep playback beside speed. Use a pennant for Next turn, a sunrise for Next day and a branch beside
  “Play from here” (ADR-698). Make it clear before activation, including by keyboard and controller, that
  this starts a separate game and preserves the replay.
  Play/Pause shows the action available on the next press. The square close “×” sits at the top right and matches
  its row's button height or a text button's height beside a title alone (ADR-225). A button whose icon is missing
  keeps its text. Window footer actions (OK, Accept, Start, Back, Close, Save, Load) sit at the right of their row
  and fit a small icon followed by their text.
- **Turn banner and timer** (ADR-091, ADR-309): "<Player>'s turn" with the player's crest (its first town's faction) on the player's
  colour at the top centre. With one person at the game it shows for 3 s when that person's turn starts, and not in the computer's
  turns; in hot-seat and LAN games it stays while every turn lasts ("Everyone's turn" on a simultaneous day). The replay viewer has none.
  A timed game's clock is a pill just under it, over the map and the battle: the time left ("1:05"), white above a minute and red from
  it down, "0:30 stopped during the battle", "Time is up: the turn ends as soon as it can"; each warning ("1 minute left!") shows 3 s
  in a red ribbon under the pill.
- **Minimap** (ADR-309, ADR-633). Shaded terrain, wooded areas, rock ridges and shorelines show the shape of the level.
  Roads and rivers join across tiles, with the road drawn as a bridge at crossings. Unexplored ground is dark and textured.
  With refog, terrain and sites outside sight fade to muted colours. Enemy heroes
  disappear when the player loses sight of them.
  - Castles and pennants use player colours. Gold rings mark selected heroes. A mine shows its resource inside its owner's
    rim, ivory for neutral. Crossed swords mark guards, including a small badge on guarded mines. Violet spirals mark portals
    and turquoise stairs mark underground gates. Small decorations have no pins.
  - A plus on a symbol means more sites or heroes share its space. Selected heroes take priority, then visible symbols
    before remembered ones. A light line with dark edging and gold corners follows the camera within the map borders.
  - Under the map, on one line, the level
  caption ("Surface" or "Underground" with that level's icon; a click switches level; not on one-level maps), then Zoom in and Zoom out,
  which zoom the camera as the wheel does. Left-click the minimap to centre the view on the point under the pointer.
  Hold and drag to pan smoothly, even within a tile. The map fills its sunk slot up to the slot's rim
  (ADR-316); its longer side is 320 px, less on a low screen so that the minimap's panel takes at most a third of the screen's height
  (never under 140 px).
- **Hero list** (ADR-309): at the edge away from the minimap, down on the bottom row (above the hero card) and growing up to the top bar, one entry per hero and growing with them, no heading:
  the portrait, as tall as a town's picture in the town list (ADR-553; a lettered placeholder while a hero has none), then two thin upright bars, movement left (green) and mana (blue); the
  selected hero's entry framed in the player's colour. Hovering one puts the name on the status bar and a card beside the list, towards
  the middle: name and level, movement and mana as numbers, the four stats, the army's seven slots. A click selects the hero. More heroes than
  the edge holds scroll with the wheel. In a computer's turn the lists and the resources stay the person's, never the computer's.
- **Town list** (ADR-309, ADR-313): its own panel on the minimap's side, the hero list's twin: down on the bottom row (above End turn
  and the actions) and growing up to the minimap's panel, one entry per town and growing with them, no heading and no text; more towns
  than the room holds scroll with the wheel. An entry is the town's picture filling it, a wide painted view of its town type, walled or, without a fort, a village (the faction's crest while a picture is missing), the governor's portrait in the top corner and the build mark in the
  bottom one: a hammer on a stone while the town can build today, a green check mark once it has built today (ADR-553); a keep with a laurel wreath instead when
  nothing is left to build: every building at its last level and every dwelling line built out or closed by the 7-of-9 rule (ADR-030),
  the Grail building and a second Capitol not counted. The name and the build state go to the status bar on hover; a click centres the
  map on the town and opens its screen.
- **Route** (ADR-581) uses rising green wisps for today. Later days alternate dimmer red and ivory, starting with red tomorrow.
  A larger wisp marks a plain destination. A red cross marks an explored blocked tile, an amber exclamation mark an attack,
  and a turquoise star a visit, pickup, town entry or friendly meeting. The arcs rotate parallel to the terrain.
  The status bar shows travel days and movement left on arrival. The selected rider stays lit in shadow and
  shows an animated effect in its owner's colour (ADR-595). The hero's home town determines the shape.
  Haven and Necropolis share rising light reeds, Sylvan and Dungeon share branching ley lines, Academy
  and Inferno share ghost embers, Stronghold and Bestiary share drifting frost breath, and Conflux
  and Dragon Utopia share starfall. Heroes without a recognised town use light reeds.
  A collected pile stays on the map until the walking hero reaches it.
- **Heraldry** (ADR-211): each town type has a crest (its figure on a painted shield). It stands before the faction's name wherever the
  UI names one: the town list, the town and hero screens' titles, the kingdom overview, the tavern's sheet, the new-game screen's
  factions, the leaderboard and the map editor's faction choices.
- **Cursors** (ADR-204, [cursor-prompts.md](../content/prompts/cursor-prompts.md)). Menus and panels use an arrow. On the adventure map
  the horse shows a reachable destination, with a day badge for longer journeys. Selection, visits, exchange, attacks, towns, spells
  and blocked cells have contextual cursors. The destination marker has no extra floating action icon.
  In battle, a sword (melee), a bow or a broken arrow (a shot dealing half or less; a shot that loses damage carries the share
  it keeps on the same small plate, as a fraction in lowest terms: 7/8, 1/2, 7/16 with Darkness; ADR-553), a wand or a ring (one-target or area
  spell), a boulder (the controlled siege engine), a boot, wing or portal (walk, fly, teleport), and a blocked sign. Over an enemy the
  pointer's place round the target's centre (eight 45° sectors) picks the side to strike from, one of eight; the sword points that way and the cells the
  attacker would stand on are highlighted; an unreachable side gives way to the nearest reachable one. Still images drawn at 64 px, shown at 43 px (the arrow, the hourglass and the
  blocked sign at 32 px); while an image is missing the nearest system cursor stands in (arrow, hand, cross, forbidden, busy). Controls show the arrow.
- **Adventure cards** (ADR-687) use a shared illustration, subject and labelled consequences. A required choice keeps all offers
  available for comparison. Make each consequence row selectable, with the choice and effect together (ADR-699).
  Keep the selected row visibly pressed and use a separate Confirm action. The player can change the selection
  freely before submitting. Long lists scroll.
  A full army confirms its checked stacks with Keep. Messages and dialogues require acknowledgement with OK after the last line.
  Battles and hero exchanges keep their own controls.
  Pickups, site visits and passive notices show the outcome without dimming the map or requesting a game command.
  Continue or Escape dismisses one. Movement leaves unread cards in the player's queue. Required decisions take priority and
  handover hides the queue until its owner's return. The map dims behind a question, End turn's question and the LAN pause card.
  The pause card stands in the middle with "Game paused", why,
  and on the host "Computer plays <colour>" buttons; no Resume.
- **Hover card** (ADR-309): resting the pointer on a map object or a hero for a moment shows a small card beside it: the name, the owner
  ("you", a player's name, "none") and what it gives ("+2 ore a day"); no picture, none for the bare ground, none over a HUD control or
  while the map is dimmed. The name and its description are on the status bar at once.
- **LAN chat** (ADR-194, ADR-309, ADR-313): over the map between the minimap's panel and the town list when there is room for it, else
  beside the minimap's panel towards the middle; over a battle, see the [battle screen](#battle-screen).
- **Language** (ADR-496): the screens' language, in the "Settings" tab, each language by its own name (English by default; "Pseudo
  (testing)" accents and lengthens every line moved to the text tables, to find those not yet moved and layouts too tight). Kept in
  `settings.json`; the open screens' labels, buttons and tabs change at once, lines already written when their screen is next opened.
- **Window mode** (ADR-186). The game starts in a 1920 × 1080 window by default. In the game and map editor,
  use Settings or Alt+Enter to switch between Windowed and borderless Fullscreen at the screen's own size.
  The mode applies immediately and is saved in `settings.json` for the next launch.
- **Icons and Cursors** (ADR-421, ADR-700). Graphics → Icons offers **Aluminium** (the default, with small
  beige details), **Beige** (the inverse on command icons and Hall symbols) and **Coloured** (painted variants
  where available). Keep the same outline, proportions and meaning across finishes. Use the
  [shared accent](#compact-controls) for the sand, coin, seal or other distinguishing detail.
  Cursors have independent Aluminium and Coloured choices. Both preferences live in `settings.json`.
  Cursors change immediately. Icons update as screens reopen, including the full HUD on restart.
- **Layout** (ADR-118, ADR-156, ADR-309): the "Layout" tab sets the battle's timeline (in the bottom row, the default, or at the top) and the adventure map's HUD:
  the default arrangement or its mirror, left and right swapped. The change shows at once and is kept in `settings.json` with the speeds,
  not in saves. An older saved layout loads as the default or its mirror, whichever side its HUD stood on. The Layout page previews the
  effective UI scale and mirrored HUD arrangement in an illustrative map; the Graphics page shows the same sample with atmosphere on or off.
- **Window size and UI scale** (ADR-672): windowed apps are limited to 720–2560 pixels high; fullscreen keeps the monitor's native size.
  The game and editor offer 100 % from 720 pixels, 150 % from 1080 and 200 % from 1440, shared by the game's Layout tab and editor
  Preferences. The selected scale is saved, but resizing below its threshold temporarily uses the largest available scale no greater than
  the preference and never overwrites it. The game also lowers the effective scale to keep at least 960 by 540 of its own pixels where the
  HUD fits whole; this width-fit safety can produce a fractional effective scale.
- **Frames** (ADR-310, ADR-311): every frame of the game is drawn in code by one shader, not painted: the map's HUD (the column, the
  hero list, the bottom row, the top bar, the status bar, the turn banner and timer, the map's hover card), the screens and their
  windows, questions, notices and the pause card, dialogs, tooltips, the menu's panels, cards and tiles, lists and text fields, and every
  button. The look: a near-black face with a faint top-to-bottom shade, corners
  of 6 px, a thin grey rim lit from the upper left (bright where it faces the light and near the lit corners, fading and a little worn
  along the edges, near black on the far side), a dark line inside it and a soft drop shadow. Panels stand out with a slight bevel;
  slots (army stacks, the hero and town entries, the portrait, the minimap, a tile, a list, a text field) are sunk in; buttons bulge
  slightly, light up under the pointer, sink while held and dim when disabled. The selected hero's entry takes the player's colour on its
  rim with a glow, a town's entry its owner's colour on the rim, the turn banner its player's, a town's windows its faction's accent, a
  building tile its state's colour and a spell its school's. Windows, dialogs and tooltips are opaque; a screen's panel over the main
  menu's picture lets a little of it through. Each part keeps the content margins of the frame it replaced, so nothing moves.
- **Panel opacity** (ADR-310): 40, 60, 80 or 100 % (the default), chosen on the "Layout" tab, applied at once and at start, kept in
  `settings.json` with the interface settings; a value off the list goes to the nearest (the smaller of two as near). It is the
  opacity of the HUD frames' faces; their rims and shadows stay whole, and a button's face is never under 55 %.
- **Theme** (ADR-191, ADR-294, ADR-311): the frames above, and the controls the shader does not frame drawn flat to match: a
  near-black face and a thin grey rim with 6 px corners on tabs, drop-down menus, scroll bars, sliders, progress bars and
  check boxes. Dividers are quiet grey lines. A window's title sits over a divider. Every control the screens use has the look, so no default
  Godot control shows. High contrast keeps flat boxes in light frames. The aluminium base is pale satin metal with worn edges and
  a dark outline (ADR-312). Paired pictures share a silhouette. Fixed resource, skill, school, spell, artifact and faction art keeps
  its identifying colours. The war machines are shown in colour wherever they appear (the hero and exchange
  screens, the tavern, the blacksmith, the battle); the silver take only draws an empty war machine slot (ADR-553). Both takes of an icon have the same subject and shape; while one is missing, the other shows. Attack is a
  double-headed axe, damage (min–max) crossed swords. The files are in `textures/ui/icons/<common|game|editor>/<colour|alu|both/<look>>/<area>/`
  and `textures/ui/cursors/<look>/`; the map editor shows the default looks. Two faces: headings and titles in a carved
  capital face, the rest in a humanist sans, body text at least 16 px at 1080p; two pairings are proposed for the owner's pick (Cinzel with
  Alegreya Sans, the default, and Marcellus SC with Fira Sans), the licences beside them in `fonts/`. The map editor keeps the colours and
  Godot's font in its compact variant.
- **Army rows** (ADR-294, ADR-433): an army is a row of seven slots led by its hero's frame (the hero's portrait; a dimmed hero icon
  without a hero), each stack shown by its
  portrait and count. Drag a stack onto a slot to move it, merge it with the same creature or swap it with another; **Shift** + drag asks
  how many to split off, **Ctrl** + drag moves one creature, a double or right click opens its information. The quick arrangements
  (ADR-407): **Ctrl** + click splits off one creature into the first free slot, **Alt** + click spreads the stack evenly over the free
  slots (the stack keeps what does not divide), **Ctrl** + **Alt** + click puts one creature in every free slot, **Shift** + **Alt** +
  click gathers every stack of the creature into this one. Where the row has another army across (the exchange's other hero, a town's
  garrison and visitor), a hovered stack shows an arrow badge that sends it there (Shift + click: how many), and **Alt** + drag onto the
  other row sends every stack of the creature. A slot's tooltip lists the gestures it takes. A click picks a stack and a click on another
  slot moves it there (Shift: split, Ctrl: one creature). The **action strip** under a row acts on the picked stack, for the keyboard and
  the controller: Split, One, Spread, Singles, Gather, Send and Send all, and Dismiss (Delete, or a stack dragged onto it; asks first,
  not in an exchange). Each button greys with the reason in its tooltip. Refusals and what an arrangement left behind ("Two stacks
  stayed: no free slot") go to the screen's status line. In a town, a stack the town can upgrade carries an arrow badge with the price in
  its tooltip, and a hero's frame dragged onto the other row swaps the heroes, moves the visitor in or leads the garrison hero out. The
  town, hero and exchange screens use the rows and the strip.
- **Counts and costs** (ADR-294): a count is chosen in a dialog with a slider, − and +, Max (what the treasury pays for), a typed number,
  the cost of one, the total and the treasury after paying, short amounts in red (recruiting, splitting a stack). The split dialog also
  has quick buttons: 1, Half, All but one and Even (the spread instead of the move), with both sides' counts shown ("18 · 6"). A cost
  shows what the player lacks in red, and its tooltip names the shortfall.
- **Artifacts** (ADR-596) use silver-white for Treasure, blue for Minor, yellow for Major and orange for Relic (the
  tier, an assembled relic, the Grail), a set's piece green whatever its tier. An artifact tile has a face washed in that colour, a rim of
  it and the rarity's corner mark (a square, a dot, a diamond, a star, three leaves), so the colour is never the only cue; its tooltip names the
  artifact in the colour. A missing artifact picture falls back to the item's initials. A place an
  assembled relic blocks shows the relic dimmed. While an artifact is moved, the places that take it are ringed and marked and the rest
  dim. The [paper doll](#hero-and-exchange-screens) shows thirteen artifact slots. Sorting the backpack by slot,
  tier, value or newest and filtering by slot kind change only the view.
- **Spacing** (ADR-118, ADR-163): one set of margins and gaps for every panel:
  4 px between slots and the cells of a grid (army slots, paper doll, backpack), 6 between rows, 8 between controls side by side, 16
  above a section's heading (Army, Worn artifacts, Buildings, ...), 8 inside a panel, 16 inside a screen or window over the map, 8 from
  the window's edge to the HUD parts and between them.
- **Preferences panel** (ADR-680): the same category pages are available before and during play. Before a game, Settings in the main menu opens
  Graphics, Sound and Layout without loading a map. In F10, general settings, Sound, Layout, Graphics and Combat are separate from Save/load.
  Pages scroll within a bounded viewport; the footer stays in one place across categories with Reset category, Apply and Resume (Close before a
  game). Reset affects only the selected category; changes apply immediately and Apply or leaving with Resume/Close saves them. The Layout and
  Graphics previews are illustrative, not a loaded or performance-representative map scene.
- **FPS limit** in Graphics caps the game's frame rate across menus and gameplay. Release builds default to 120 FPS
  and debug builds to Unlimited. Reset category restores the build default. Unlimited removes the game's cap and leaves VSync unchanged.
- **Before a game** (ADR-163): the main menu, the new-game screen and the leaderboard stand on a full-window picture (cropped to fit, never
  stretched, a little darkened), in dark panels that let some of it through. The main menu is a column on its left. The game's "Menu [F10]"
  button shows only in a game (F10 still opens the menu). The F10 menu and the result screen are opaque, so the map does not show through.
- **Audio** (ADR-486) *(placeholder sounds)*: driven by the game's events, never polled. **Effects**: a step, gold and pickups, chests,
  artifacts, flagging, building, recruiting, a level up, learning, digging, teleports, adventure spells, visits, hiring, the day, week and
  turn starts; in battle the strike, the shot, a death, healing, morale and each spell school, played with the animation they belong to;
  the game won or lost. Only what the person may hear: steps and actions in sight and within about 14 tiles of the camera (fainter
  further off), their own actions in the turn shown, never what the fog hides. **Music** by the screen: the main menu, the adventure map
  (the underground its own), the town screen, battle, victory and defeat, crossfading over 2.2 s; a mood with several pieces plays them in
  turn. **Ambience** (ADR-641) follows the camera across explored ground. Meadow birds give way to crickets at dusk.
  Surf, woodland, wind, marsh, embers and underground echoes blend as the camera travels. Snow softens the mix.
  Up to four nearby sounds move across the stereo field as the camera pans or turns. Rivers and falls, rustling trees,
  shifting sand, mountain rockfalls and bubbling lava follow the landscape. Mill machinery, distant carts and bells,
  hammers and magical tones require a site in sight. Zooming out quiets these details. Changing viewers clears the mix.
  The **interface** plays a click on every
  button. Five volumes on this computer, in the F10 menu's **"Sound"** tab: master, music, effects, ambience and interface (5 % steps),
  and "Mute", kept in `settings.json`. Debug builds use a separate `settings.debug.json` and start muted until the player enables sound.
  An explicit settings path takes precedence. Until the real sounds come, each is a short stand-in made in code; a file in `audio/` replaces
  it by name (`audio/README.md`).

<a id="battle-screen"></a>

## Battle screen
ADR-314, in the adventure HUD's look and frames (ADR-309, ADR-310, ADR-311); the report of its making:
[battle-hud-plan.md](../papers/battle-hud-plan.md). The field is the 3D [battlefield](combat.md#battlefield); the HUD stands over it, the status bar along the bottom as on the map. Each side's portrait rim, timeline rims, stack bases and stack panel
rim take its player's colour, neutrals bone grey. No mirror: the attacker stays on the left. A siege adds nothing to the HUD.
- **Field framing** (ADR-736). At normal zoom the field fits between the upper plates or timeline
  and the lower controls with room for the collapsed log. Expanding the log leaves the camera still.
  The outer edge remains visible with cell lines off. Reach covers every square of every legal landing
  with a stronger contour along its boundary. Deployment keeps the side's colour with reach off.
- **Battle landscapes** (ADR-736, ADR-737). All 19 walkable terrains continue past the last rank.
  The ground, patches of wear, horizon, plants and cover follow the encounter terrain. Grass has
  clover and ivy boulders, snow has frosted firs, ice has blue ridges and coal has a worn haul track.
  Shallow water shows the bed through the ripples. Lava glows most strongly outside the grid.
  Snow, ice, sand, beach, rough, wasteland and shallows use dark grid lines and a deeper blue reach.
  Keep tall scenery outside machine positions and the tower and street approaches. Ground variation
  and planting stay in place across damage and reload. Low keeps a subset of the same planting.
- **Detail distance** (ADR-741). The battle camera uses the map's scenery setting, render scale
  and overlapping detail bands. Group the smallest litter separately from the verge. Give creatures
  35% more projected size for detail selection. Use the resting footprint so a wing beat cannot
  change the paint. Keep counts, team rings and the grid independent of model detail. Shadows cover
  the last rank and the ground two metres beyond it before fading, within the preset's range.
  Return to the strategy camera's shadow distance on exit.
- **Cover and stacks**. Fit each obstacle to its blocked cells. A cliff with an odd number of rows
  ends in a half-length section so both gaps stay open. Stacks use the map guard art where available,
  with mirrored poses, side plates, health bars and counts. Keep simple figures as fallbacks.
  Only combat footprints affect picking, movement or sight.
- **Actors** (ADR-739). The enamel band on a stack's base shows its side. A white rim marks the
  active unit. The body turns and the count changes sides with a controlled flyer. A turn, stride,
  wing stroke or hit flash belongs to one stack even when another shares its mesh. A flying body
  rises on an arc while its base follows the ground. Teleport briefly marks both ends. A fallen stack
  leaves the field until revived. Rebirth brings the Phoenix back above its original footprint.
  When ranks in an army's opening formation have at most one clear row between them, fit its
  guards more tightly and lower hovering bodies. Set tall flyers toward the front of their
  own plates to clear the rank behind them. Keep this scale through movement, control
  changes and loading. Put the count and health bar toward the field, over the stack's own
  plate when another stack occupies that space. The legal footprint stays the same.
- **Machines and missiles** (ADR-739). A machine's rectangular base marks its single legal column.
  The carriage extends away from the field. The Ballista launches a bolt, the Cannon fires a ball,
  the Catapult swings its arm and lobs a stone, and the Glaivethrower launches a spinning blade.
  A miss travels beyond the wall. The striped canvas tent bears a cross in the owner's colour.
  The supply cart carries three bundles of arrows.
- **Spell effects** (ADR-739). A brief seal marks a cast. Damage breaks the seal into rays,
  healing adds rising green light and summoning opens a violet ring. Lightning branches above
  the target and Meteor Shower drops embers. Persistent zones outline their exact cells.
  Consecrate has a sun disc, Darkness has rolling violet mist and Fire Wall has rising flames.
  Thornwall has crossed briars and Bone Wall has paired rows of ivory spikes. Each zone expires
  independently. Skipping animations clears transient effects and preserves the surviving zones.
- **Side plates**: top left the attacker, top right the defender, mirrored: the hero's portrait rimmed in the side's colour (a side
  without a hero shows its strongest stack) and the side's name; a side with a caster adds its mana as the mana icon, a thin blue bar and
  "14 / 24". A click on the portrait opens the hero's information window: one's own hero in full, the opponent's as the Scouting of the
  viewer's hero in the battle shows it (ADR-125). The spell book's button stands beside the plate of the side the book is for.
- **Round plate**: top centre, "Round 3", or "Deployment" during the deployment step, as tall as the map's turn banner; a timed game's
  pill stands under it.
- **Bottom row**: above the status bar, three framed panels of one height in the adventure HUD's sizes, edges in line: the stack panel,
  the timeline and the action grid.
- **Stack panel**: bottom left, as wide as the hero card; the stack under the pointer (on the field or the timeline), else the active one.
  Its portrait as tall as the panel; the name and count, with defending, native terrain and the spells on the stack as small marks at the
  line's right (each named on the status bar); then icons with numbers in two rows of matching columns: damage, Attack, speed, morale and,
  for a shooter, shots; health, Defence, initiative, luck and, for a creature caster, its casts left. The numbers are the effective ones;
  a creature without morale shows "–" there, a war machine only the numbers it has. A missing icon leaves the number's short name.
- **Timeline** (ADR-314, ADR-657). It sits in the middle of the bottom row or under the round plate when set to Top.
  Slots are square when the full turn order and waiting divider fit. Otherwise they narrow to 2:3 at the same height.
  The stack's portrait fills the slot (the defender's mirrored to face
  its enemy, its name while it has no portrait), the count in the corner, rimmed in its side's colour. The active stack first with a
  bright rim, the stacks still to act this round, a bronze groove, then the waiting stacks dimmed; as many as fit the panel, from the
  front. The pointer on an entry lights the stack on the field and shows it in the stack panel; a right click opens its information
  window.
- **Action grid** (ADR-694). At bottom right, group Wait (W), Defend (D), Quick combat (Q), Combat settings,
  Spell book (C) and Menu (F10). Wait uses an upright hourglass smaller than End turn, without day markers.
  Defend keeps its shield. Each of a creature caster's own spells with a cast left adds a column while it acts,
  up to three (its spell's icon, else the cast icon, ADR-514).
  - Keep the exits separate. Retreat (R) uses an arrow leaving a doorway. Surrender uses a white flag with a coin.
    Show the consequences before commitment, including the surrender price or the reason for refusal.
  - Show the name, any assigned shortcut and the effect or refusal in the status bar on hover or focus.
    Surrender has no shortcut. Quick combat is off between two computers (ADR-195). Tournament battles disable
    Retreat and Surrender and explain this in the first round's prompt (ADR-366).
- **Spell book** (C): the book ([Spell book](#spell-book)) over the battle, with no world map tab: the hero's battle spells and the
  warcries it knows (ADR-067), each greyed with its reason (cast this round, not enough mana). A spell aimed at a side or the whole
  field is cast at once; any other is armed: the status bar asks for its target ("Teleport: click the stack, then where it goes (Esc
  cancels).") and a two-click spell for its second aim; Escape or another stack's turn drops it. Picking a warcry cries it. Warcries have no buttons of their own.
- **Combat settings** (ADR-684). The battlefield window and F10 → Battle share animation speed, grid and reachable cells.
  The two overlays default to on. The deployment zone always shows. Instant skips animations while the player keeps command.
  These settings apply immediately and persist on this computer. Resetting Battle leaves hero travel unchanged.
  The separate [auto combat choice](combat.md#auto-and-quick-combat) on this tab belongs to the player in this game.
- **Log**: above the action grid, three see-through lines of the latest events; the pointer on it opens it upwards to the battle's last
  20 lines, no higher than the screen's top quarter.
- **LAN chat**: at the bottom left above the stack panel.
- **Status bar**: the latest message is the prompt ("Swordsmen to act"), a refusal or, while the other computer plays, its last move.
  The pointer over the field names what a click would do: a move, a blow or a shot with its estimate ("Swordsmen · Attack the Wolves:
  38–45 damage, 1–2 die; they strike back"), a siege structure, an armed spell's aim with its estimate or why it cannot be cast there.
  The estimate is the lowest and highest damage of the blow, shot or damage spell without luck and the fewest and most creatures those
  kill; for a blow or a shot also whether the target answers: "they strike back", "they shoot back" (a shooter with ranged
  retaliation), or "no return blow" (a target with none left this round, an attacker that is not answered, a blow whose weakest roll
  kills the whole stack before it could answer). Morale, luck, a second blow and the return blow's own damage are left out.
- **Windows over the field**: while one is open the field takes no command and shows no preview; a click beside it or Escape closes
  it.
- **Keys**: the action grid's keys above; Enter starts the battle; Enter or Escape leaves the battle report; Escape
  also cancels a deployment drag.
- **Deployment**: the deploying player's columns tinted in their colour; no timeline; a wide Start battle in the middle of the bottom row,
  and the grid shows only Quick combat, Combat settings and Menu. A stack is placed by dragging it, or by a click on it and then on a
  cell; while carried its place shows under the pointer, over the HUD too.
- **Battle report** (ADR-684). Victory or Defeat refers to the one player at this screen. With both or neither side here,
  the title names the winner. Below the reason, the attacker and defender each have a row with portraits, counts and a total,
  including zero. The winner's rewards include experience, raised troops and acquired loot. The action below the scrolling
  report identifies what follows, including a skill choice, results, replay or the map. Auto combat uses these same rows
  for its preview and lists available loot before backpack limits.
- **Narrow form**: below 1,400 px of UI width the stack panel keeps the portrait, name and count, damage, Attack, health and Defence in a
  narrower panel, without the marks, and the log keeps two lines; the UI scale is lowered as on the map.
- **Replay viewer**: the bottom row stands above the viewer's bar; the action grid keeps Combat settings, the spell book (greyed) and
  Menu.

<a id="town-screen"></a>
## Town screen
ADR-246, ADR-294, ADR-296, ADR-297, ADR-300, ADR-301, ADR-302, ADR-304, ADR-504; the plan and its 3D scene: [town-screen-plan.md](../papers/town-screen-plan.md).
- **Main screen**: under the resource bar, whose small close button leaves the town; the player's towns float in the main area's
  top-right corner as the adventure map's town list (a click opens one; [ and ] step through them). The main area is the town's 3D scene where its town type
  has a layout (every playable town type has one), else the faction's key painting; a layout the memory setting did not keep (ADR-558) is
  built when its town opens. During a switch the former town remains dimmed until the next town dissolves into view. The waiting panel names the destination after 0.3 seconds of rendered waiting. In the scene each built building stands on its plot (a greybox block with
  a roof and its name on a sign until it has a model), in scaffolding on the day it goes up, and unbuilt plots are bare land; once the
  town has the Capitol its two closed dwelling plots hold citizens' homes. Streets and houses fill the town in three steps by the town
  hall's level (village, town, city); walls rise with the fort as the siege has them (the wall and gate, then the moat, then towers);
  banners fly in the owner's colour, and the garrison hero's banner on the keep. The pointer over a building outlines it in bronze and
  shows the hand, its name and state on the status bar (built or not, and what its next level waits for); a click opens its window (or
  its information, for one without a window) and a right click its information. Bare land the town can still build on picks too: it shows
  a ghost of its building, and a click opens the Hall with that building selected. ← and → (the controller's d-pad) walk the plots as a
  ring round the town, Enter (A) opens the one reached. The scene opens at the town's hero shot: Q and E turn it up to 25° either way,
  the wheel or + and − zoom in two steps; a building's window opens at once while the camera eases toward the building behind it, and
  back when the window closes. A new building closes the window and plays its construction scene (at instant speed neither): the camera eases to it and it rises
  through its scaffolding in dust (with the Capitol, the citizens' homes too), 1.5 s at normal speed, by the speed setting for the
  player's own heroes (none at instant); a click ends it. From the map the screen fades through black into the hero shot (0.5 s, by the
  same setting, none at instant), and the town's scene is loaded ahead, so it opens at once. The
  adventure map and its side panels are put away while the scene shows. The bottom bar, as tall as two [army rows](#camera-and-ui)
  (ADR-433), holds square icon buttons in grids as the adventure map's action grid, left to right: the faction's emblem; Swap, Exchange
  (the garrison hero and the visitor trade on the exchange screen, HXS-6) and the garrison hero's button (into the garrison or lead out)
  in a column; the garrison over the visiting hero (a click on the visitor's portrait opens the hero screen); the action strip two wide
  and four high (Split, One, Spread, Singles, Gather, Send, Send all and Dismiss for the picked stack; Dismiss asks first); the windows'
  quick buttons (greyed while their building is not built: the Hall and Recruitment always open, ADR-435), the governor's and the built
  buildings without a window of their own, three high; then the daily income, next Monday's growth (each line's parts in its tooltip:
  base, fort, artifacts, growth building, Grail; next week's event is drawn on Monday), Upgrade all (asks first) and Recruit all over the
  quick recruitment row: seven cells as an army's, a built dwelling's creature in each with how many wait, a click opening its dwelling
  window. The date is the status bar's.
  - **Recruitment and bulk actions** (ADR-695). A single pennant opens Recruitment. Layered pennants with
    a plus open the Recruit all preview. Give Upgrade all and Recruit all the same button size, icon size and
    clickable area as the town service grid at every UI scale. Keep the plan and price visible before purchase.
- **Windows**: one at a time over the dimmed main area, as large as it; Escape closes it, a second Escape leaves the town. B, R,
  G, V, M, S, F and C open the Hall, Recruitment, the Mage guild, the Tavern, the Marketplace, the Blacksmith, the Fort and the Caravan; U
  is Upgrade all, H the visiting hero's screen, Space swaps the heroes, X opens their exchange.
  - **Hall**: the buildings in columns by kind (Core, Military, Magic, Dwellings, Unique; the `kind` column of `buildings.csv`) as tiles
    with distinct building silhouettes and a separate state symbol (ADR-699, ADR-700). Dwellings show the creature.
    Size each tile to fit its full price. Keep names, levels, costs, state
    and prerequisites visible. Draw requirements as lines between tiles. Hovering a tile lights its chain of requirements
    and dims the rest. The dwellings stand as the 7-of-9 block, a column per tier. A click selects a tile for the card below: the next
    level, its cost with what is lacking, the requirements as ✓ / ✗ buttons that select them, what it gives, the refusal, Build and
    **Show in town** (the Hall closes and a ghost of that level stands on its plot until Escape or a click); a dwelling that would close
    others draws them crossed through, with the warning on the card.
  - **Recruitment**: three columns. On the left, over the window's whole height with the title beside it, the town's nine creatures in
    five rows by tier, as large as the height lets them be, with how many wait; the unbuilt ones faded but selectable; one picked.
    Beside them its creature card with pressed Base and Upgraded portraits when both exist, and **Recruit** for the creature shown (greyed while its
    dwelling is not built, and for the upgraded one until it is upgraded) and Recruit all under it. The 512 px portrait on its faction's
    backdrop fits the space above the armies. A dwelling on the strip opens its card, building and upgrade controls.
    **Recruit** lets the player choose the garrison or visiting hero, defaulting to the garrison when both have room. **Recruit all**
    lists each stack, stock, expected growth and destination above the combined price. Both deliver immediately.
  - **Map dwellings** and town recruitment share stack portraits and the quantity dialog with caravan hiring (ADR-688).
    Show stock, expected growth next Monday before the week event, destination, arrival, unit price, total and remaining funds.
    The slider, typed number, single steps, Half, a week's growth when available and affordable Max all update the same order.
    Direct hires join the visiting hero at that hero's price. Caravan hires use the destination governor's discount.
  - **Mage guild**: a shelf per level, dark with what it needs until built; the spell buildings' spells framed in their school's colour;
    the visiting hero's known spells marked, those learned on this visit marked apart, those it cannot learn greyed with the reason; the
    spell book is bought here. The war lodge shows the warcries by level.
  - **Tavern** (ADR-481): the Thieves' Guild and the week's rumour on one line; under them the heroes for hire as large portraits with
    their names, two to a row, the picked one rimmed in the player's colour, and Hire for it under them; beside them the picked hero's
    sheet (ADR-500), the hero as Hire brings it: the hero screen's card without the portrait, narrow (ADR-508; the crest, naming the
    faction, beside the name in gold, level and class; the four stats, under them experience, mana and movement as icons over their
    numbers, then the preferred creature, specialty and starting spell tiles); beside it its skills as the hero screen's tiles in a box
    three groups tall that scrolls beyond them; under both its army as the town's army rows show one, only to look at (ADR-505), and under
    that its artifacts as large as the skills in one row that scrolls sideways (ADR-512: the spell book, which a click opens as the hero
    screen's book over the town screen, only to read, and the war machine it comes with; a returning hero's own). Every box keeps its
    place from hero to hero; the window is as wide as the offers and the sheet. The Tavern's quick button names the next hire.
  - **Marketplace** (ADR-697). Each side shows six resource pictures with stock counts. Name the resource and
    the side in the status bar on hover or focus. Keep the pair, rate, quantity slider, Max, resulting balances
    and Trade visible in the centre. Show the Resource Silo's income and allow sending to an ally when available.
  - **Fort**: the walls, keep, towers, gate and moat of its level,
    the next level's gain, the garrison's strength and the siege bonus of the town's buildings.
  - **Caravan** lists owned dwellings and stores in reach, including depleted sources, and the incoming and outgoing caravans.
    Selecting a garrison stack adds destinations for sending all or part of it. Review the destination, estimated arrival day and
    total charge before dispatch. Estimates use the owner's remembered map and visible heroes, assuming unexplored ground
    is passable. Dispatch checks the actual route. A resource pickup takes all stored goods and shows the provider's next yield.
  - **Blacksmith** cards keep machine stats, the visiting hero's ownership and price aligned, including on unavailable purchases.
    The **governor** window compares the current governor and the selected candidate on Stewardship, both discounts, incoming
    caravan capacity and the town's marketplace contribution. It names any other post the candidate would leave.
  - The **Undead Transformer** pairs each input with its output and names the garrison or visiting hero in both the list and the
    final review. Choose at most one result per stack. Cancel has initial focus and keeps the selections. Convert commits the
    reviewed stacks together after a permanent loss warning.
- The 2D harness keeps the earlier one-screen town panel as a tool (TOWN-16).

<a id="hero-screen"></a>
## Hero and exchange screens
ADR-407, ADR-460, ADR-461, ADR-463 and ADR-689. See the [hero screen plan](../papers/hero-screen-plan.md).
- **Hero screen** (H, the hero card or the hero list): one page over the map, which scrolls only when the window is too small for it; its
  close button stands at the very end of the resources' bar above it (ADR-463). Every panel is 16 px inside at the sides and 12 px at the
  top and bottom. Under 1,600 px of UI width the portrait card is narrower and gear tiles measure 50 px instead of 72.
  - **Portrait card** (left): the portrait framed in the player's colour and, under it and together as wide, the preferred creature's portrait (its tooltip
    names the creature, its upgrade and the battle bonus) and the specialty's icon; beside the portrait the crest and, beside it, the name in
    gold (a click: the hero's information, with the map's biography when detailed) above the level and class, Attack, Defense, Spell power and Knowledge as icons
    with the values under them, then morale, luck and scouting; each tooltip lists the value's sources. Experience, mana and movement are
    icons before bars with "current/total" inside (experience out of what the next level needs). When level-ups wait, a line with Open.
    Under them the secondary skills: each group the hero has as a whole row of its three skills, large icons (80 px), each learned one's level as I … IV on the spell book's rank badge at its corner (ADR-502), packed close
    together. Hover or focus a skill to see its name and effective level above the grid. Unlearned skills are dim.
    The tooltip includes group points. A click or controller Y opens the information window.
  - **Dismiss hero** sits at the foot of the portrait card. The question names the hero and lists the troops,
    machines, spell book, equipped and carried items and governorships that will be lost. It explains whether
    the hero can return at level one and whether the town keeps its garrison. Cancel has initial focus.
  - **Paper doll** (centre, ADR-701, ADR-704). Both screens show plate for Might or hooded robes for Magic.
    Each has a male and a female cut, chosen from the displayed portrait. Equipment appears only in the slots
    over the figure. Centre the helmet on the head, armour on the chest and boots on the feet, with the neck and cloak at the shoulders,
    weapon and shield at the hands, rings at the hips and four miscellaneous slots in a column on the left.
    Keep the feet close together under the boots slot (ADR-707). Fit the figures to adult proportions
    with the inseam just below halfway and the knees about 28% of standing height above the soles.
    Allow for the extra height of a pointed hood (ADR-708). Both robes part above the knees to show
    trousers and tall boots. The male coat has long embroidered side panels. The female robe has curved,
    overlapping folds and a modest flare that leaves the ring slots clear.
    Empty slots have a translucent fill and an outline. Leave the inside blank and show the slot name
    on hover or focus. Use solid fills in high contrast. Dim the figure while an artifact is picked or
    dragged so valid destinations stand out.
  - **War machines** occupy three places at the top left of each figure on both screens (ADR-710, ADR-712).
    Leave a gap before the four miscellaneous slots and align the last slot with the bottom of the equipment area.
    Scale the figure proportionally to fit, keeping the artifact tiles the same size as the backpack tiles.
    In both views, show machine names and
    availability in the status bar on hover or focus (ADR-699). Keep
    “Siege only” visible for an offensive machine below Advanced Ballistics. Use a dashed slot for absent equipment.
    Keep “Missing” if the empty slot can be mistaken for disabled equipment. Inspection sheets retain machine names.
  - **Equipment actions** flank the boots on both screens. Give the spell book an artifact-sized cell
    under the left ring. On the right, stack the relic name above Take off all and align Join or Take
    apart beneath it. Ctrl + Tab toggles the hero screen's book. During an exchange each hero's book
    opens for inspection only. Escape returns to the same transfer.
  - **Artifact tooltips**: the slot and what it gives; a relic's or set's piece adds its whole: how many pieces are worn, what the whole
    gives and each piece worn, carried or missing (ADR-501; the information window too); a carried one what putting it on would change.
  - **Backpack** (beside the doll): the count, the sort and the slot filter over a five-wide grid that shows as many rows as its box holds,
    more only as the artifacts need, so its scroll bar shows only when they do not fit.
  - **Heroes** (right): the player's heroes in a column from the top, the shown one raised; a click switches ([ and ] too).
  - **Army** sits below the gear. Beside its seven square slots, hover or focus the **Loose** or **Tight** icon to preview
    the starting troop columns. The diagram and army share a frame. Start at two visible squares across and widen
    to fit the deployed stacks. Each number identifies the army slot. The pressed icon shows the chosen formation (ADR-462, ADR-692).
- **Exchange** opens between two heroes on the map or a visiting hero and a garrison hero in town. Their equipment
  and backpacks face each other. Each army sits below its inventory and the right army in town is the garrison.
  At narrow widths **Hero cards** switches both inventories to portrait cards and back.
  - The centre names the sender, recipient and selection. Picking an item or stack sets the direction. **Reverse
    direction** clears the pick and exchanges the roles. The army headings preview both outcomes for the selected
    transfer, a specific destination or a focused group action. The quantity dialog updates the two counts together.
  - Group one-way transfers by scope and keep both swaps together in a separate group (ADR-697). Keep the
    scope of Transfer All explicit. Outline the destination backpack once and highlight the specific slot under
    the pointer. Keep the full movement instruction in the status bar and the selection and outcome in the panel.
  - **Transfer selected** sends one stack or artifact. **Split and send** chooses the quantity to send across.
    **Split** uses a free slot in the same row. **Send kind** sends all stacks of the selected creature.
  - **Transfer All** gives all eligible troops, machines and artifacts. Each category can also move separately.
    Swapping armies and swapping worn gear are separate actions. **Undo** (Ctrl + Z) restores both sides to when
    the exchange opened. **Done** ends the exchange.
  - Dragging, hover badges and click-to-place share the army and artifact shortcuts. Alt, Shift and Ctrl with
    Left or Right give the army, artifacts or everything respectively. Space swaps armies and Ctrl + Space swaps worn gear.
- **Refusals** go to the status bar; a button the rules refuse is greyed with the reason in its tooltip.
- **Mirror**: the map's mirror runs the hero screen's columns the other way; the exchange keeps the mover on the left.
- **Controller and keyboard**: Tab and the arrows (the d-pad) move the focus, which a bright rim marks; Enter (A) acts on the focused
  control (an artifact: put on or take off); Y opens the focused control's information window and closes it; X or the Menu key lists the
  focused stack's or artifact's actions (the strip's buttons, put on or take off, give to the other hero, Information), a refused one
  greyed with its reason; B or Escape closes.
- The LAN chat hides while a town, hero or exchange screen is open.

## Spell book
ADR-493, ADR-675. The adventure map, the hero screen and the battle open the same book; the mage guild keeps its own screen.
- **The book**: a tooled oxblood leather cover with brass corners, open on two parchment pages, scaled to fit the screen. The left page has
  six spells in two columns: a picture in a gilded frame (its school's emblem on its colour while it has none), its plain name in ink, and a
  line under it with level, rank II or III and mana cost. An unavailable spell is dimmed and marked in red; its full reason appears on the
  right page. Hover, focus or right-click a spell to inspect it there; the bounded page scrolls long notes and effect details without covering
  either page. A left click still casts or arms an available spell; unavailable spells only select their explanation.
- **Rank**: ranks II and III show as a numeral on a gilded badge at the picture's lower right corner, in its line and in its tooltip,
  never in the name.
- **Filters**: category tabs across the top (All, World map, Offensive, Buffs, Debuffs, Summoning; the battle's book has no World map), the
  eight school and warcry bookmarks on the right, and an independent tier picker at the foot of the book. Each filter resets the visible
  page and its inspected spell without changing the others.
- **Categories**: what a spell is for comes
  from its effect: hurting (damage, a slaying, a zone that burns), helping own stacks (buffs, healing, reviving, moving, lifting the
  enemy's spells off them, a sacrifice for mana), hampering the enemy (curses, lifting its spells, a zone that only blocks or darkens) or
  bringing creatures (summons, copies, raising the dead). Rally is a buff, Intimidate and Terror debuffs.
- **Bookmarks** (right edge): eight silk ribbons, always in the same places: every spell, Light, Nature, Arcana, Death, Chaos, Shadow,
  Warcries. One with nothing under the open category is faded. The left page shows the open bookmark's lines under the selected filters; the book opens at
  every spell (a hero of Primal Fury at its warcries). The Ledger of Ages and Eavesdrop read again for the week stand beside their spells.
- **Turning and closing**: the lifted page corners, the arrow keys, Page Up and Down and the mouse wheel turn the pages, which fade across.
  The mana there is now is on a small brass plaque at the foot, by a crystal (outside battle its tooltip adds the most mana). The wax seal, Escape, C or a click beside the book closes it.
- **Art**: the painted pieces of [spellbook-prompts.md](../content/prompts/spellbook-prompts.md); each missing one is drawn in code.

## Kingdom and scouting reports
Fit short reports to their rows, including Kingdom, Caravan and intelligence tables (ADR-699). Cap the height
at the available space and scroll longer reports. Move a shared date or source to the heading only when it
applies to every row. Preserve detailed columns, units and sorting. Distinguish similar entries by subject
only when the player knows that subject.

ADR-678. The kingdom overview, the Thieves' Guild and the adventure intelligence panel use the same scrollable table with visible, clickable
column headings. Clicking a heading sorts by text or number; clicking it again reverses the order. The kingdom names each income source and
detail, labels amounts as daily income or provider stock, and shows all six resources with zeroes explicit. Daily and stored totals remain at the
bottom, outside sorting. A source or total still opens its information sheet on a right click.

The Thieves' Guild names each category and its unit and keeps one player per column. It shows ranks and the existing best-hero or best-creature
names, not the underlying resource or army balances. A tavern still limits rows by the player's tavern count; the Den shows all rows, and a
tournament keeps the guild closed.

Intelligence tables name each fact and unit and include its source and report day when supplied. They show only data supplied by the spell or
Scouting report: hidden stack counts stay as ranges, range totals remain ranges, and fields not shown by Scouting stay Unknown rather than
becoming zero. A known empty count is shown as zero. Report dates are not historical per-object sighting dates; if a Scouting snapshot has no
date, show Unknown rather than the current day. A map button on an explored report location centres the reported tile on its
level. Town reports use the remembered entrance. Jumps never track a moving target or reveal fog (ADR-687).

## Information windows
ADR-118, ADR-154, ADR-178, ADR-190. A right click opens the window of what is under the pointer: on the map a hero, a stack, a town, an object or the ground;
in battle a stack; on the screens a stack, a skill, a spell, an artifact or a building; in the kingdom overview a row (what it pays,
then its town, mine, provider or hero) or the totals; in the tavern a hero for hire; on a decision prompt what it is about (the object
visited and what it offers, the stack, the hero) and each skill, town or stack to choose. It shows only what the player may know (Scouting,
ADR-125; objects under the fog as last seen).

Right-click a control to inspect beside it. World picks use the pointer. The window switches sides at the edge,
keeps the source visible when space allows and scrolls long details. The Menu key or controller X opens actions
for a focused stack or artifact. Information and controller Y use the same sheet (ADR-685).

Hold the right button to read until release. A quick click leaves details open until an outside click or key.
**Keep open** pins the snapshot while other controls remain usable. Right-click another item to replace it.
Escape, the close button or Y dismisses it. A hidden source or a change of viewer also closes the sheet. On a
touch screen (ADR-190) a finger held still for half a second opens it and it stays open when lifted; a tap is a click, a moved finger a drag. The
"Detailed tooltips" setting (off by default, the F10 menu's "Settings" tab, kept with the speed settings) adds the formulas and the raw numbers.
A line of numbers shows each stat (Attack, Defense, Spell Power, Knowledge, Damage, Health, Speed, Initiative, Shots, Morale, Luck) as its
icon before the value, as the creature card and the tavern's sheet do (ADR-435).

## Speed settings
ADR-088, ADR-090, ADR-095. Player settings (`settings.json` in the user data folder, not in saves; they change nothing in the game) for own
heroes (every human player's) and computer heroes (with "don't show") under F10 → Settings, and battle animations under F10 → Battle
and in the battlefield's combat settings window (ADR-684). Speeds are slow (half), normal, fast
(double), instant. Heroes walk eased (ADR-485): they set off and slow to a stop at the route's ends, step on without a pause between
  tiles, bob a little, lean into the walk and turn smoothly towards each next tile. A computer turn plays back hero by hero where the player can see, the camera following;
the next turn waits for it.
