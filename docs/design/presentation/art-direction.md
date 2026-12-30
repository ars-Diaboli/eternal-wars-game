# Art direction

[Guide index](../presentation.md)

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
  colours; every faction asset follows them ([faction-art.md](../../content/faction-art.md)). Shared: painterly realism from one camera,
  a low calm foreground, readable separate buildings, one focal point, warm light against cool shadow, magic glow only in small accents.
- **Materials**: PBR (albedo / normal / roughness), weathered and worn. **Post**: subtle grading, bloom on magic and glows only, vignette.
- **Terrain** (ADR-011, ADR-183) uses a smooth heightmap. The terrain textures
  run into each other where biomes meet, over about two thirds of a tile (ADR-212), along wandering lines that do not follow the tile
  grid (a single tile of another terrain is a patch with rounded, wandering edges); a texture repeats every 8 tiles (ADR-415), its repeat hidden
  by cells that each shift it and blend into each other the same way; steep ground (past about 40°) takes the cliff picture from the sides
  (rock's picture until the cliff's own comes, ADR-478). Visual height must not contradict core tile data (cliffs = rock tiles).
- **Units**. [Mounted heroes](#mounted-heroes) face the direction of travel.
  Town names sit above the gatehouse, clear of the rider. The 189 [creature guards](adventure-map.md#creature-guards)
  have skinned travel models that share rigs and motion with dedicated battle meshes (ADR-819, ADR-824).
  Keep small figures legible with a size boost, a soft shadow at their feet and their caption below.
  Sparse grass blockers have a second, lower tuft and a contact shadow. Walkable grass keeps its loose profile.
- **Map objects** (ADR-627). Mark the visit position with doors, stairs, paving or openings.
  A rider enters a walk-in site and visits a blocked interaction cell from a neighbouring tile
  (ADR-802, ADR-803). Align the pole with the building and fly the owner's flag above its roof.
  The windmill sails and water wheel turn about their own axles.
  Windows and lamps glow gently. A rotating disc and carved arrows distinguish the portals. Simple
  shapes remain available when an import is missing (ADR-492, ADR-497).
  Each town fits a 7 × 7 footprint with four free corners and a recessed gate. Its skyline follows the
  [faction paintings](../../content/faction-art.md). Look for Haven's slate keep and sun belfry, Sylvan's
  branching Elder Grove, Academy's bronze orrery, Necropolis's cyan-tipped obelisk, Inferno's stepped
  furnace, Dungeon's violet crystal, Stronghold's horned lodge and the Bestiary's coiled stone totem.
  Conflux's elemental shrines surround a floating orb. A dragon's head crowns the cliffs of
  Dragon Utopia. These two exteriors are art references outside the playable roster (ADR-804).
  Ore mines and sawmills follow the nearest known town gate within 12 tiles
  on the same level (ADR-635, ADR-751). Farther away, the terrain at the entrance sets the style.
  A capture changes the flag. Boarded entrances and broken roofs identify abandoned works.
  Decorative workshops have a bench in place of the approach and carry no flag.
  The timber inn with its great cask and the striped market with hanging scales each have one
  design across all regions. A shield between towers marks a dwelling.
  Every base recruit has a distinct dwelling, including independents, Conflux and Dragon Utopia
  (ADR-863). Show the recruit last seen there. Carry the first town building's silhouette onto
  the map and give its yard a recognisable purpose, such as a weapon rack, a shooting range or
  a feeding platform. Keep upgrade variants in town. Custom lines can use the faction or neutral lodge.
  At a [blocked interaction cell](../../technical/asset-pipeline.md#site-entrances) the building meets
  the visitor at the edge of the site (ADR-803). Extend the crypt vault, set the mill's hoist over a
  loading stage or project the shopfront. Give the visitor a clear destination at travel zoom. Show
  the door, winch, basin or counter below the eaves. Keep low steps and worn surfaces at the
  approach. Reserve room for the rider on walkable visits, including older maps.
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
- **Object surroundings** (ADR-605, ADR-810) follow the current viewer's map. Building yards blend into the ground,
  with darker litter under trees and scree around rocks. [Site foundations and loose pickups](adventure-map.md#adventure-map-readability)
  leave different amounts of disturbed soil. Removing a known object clears its mark.
  Selected hamlet models carry small work props. Crops require clear growing ground,
  and a brook mill needs an explored clear or muddy river beside its wheel to show a channel.
  These details have no collision or interaction of their own.
- **Ground contact and reflected light** (ADR-725). Trunks, stone and compatible foundations
  pick up a little soil colour where they meet the slope. On High with Atmosphere enabled,
  explored ground reflects light onto the scenery and hills screen some skylight. Keep the rider,
  guards and pickups free of the soil tint.
- **Entrance paths** (ADR-632, ADR-810) start at a site's interaction cell or a cottage's turned doorway. Worn lanes
  run to nearby roads, or between neighbouring doors where a clear yard separates them. They stay on
  explored ground, avoid other occupied cells, steep drops and rivers, and disappear with the Roads layer.
  Use paired wheel marks for resource sites and towns. The verge widens at a town gate and short
  hitching rails flank an open, level approach. Through gates wear on both sides. With no connection,
  fade the trail just beyond the threshold where the exit is clear. Grass shortens under the tracks.
  Only actual road tiles grant the movement bonus.
- **Working hamlets** (ADR-618). Wind turns the post mill's sails and stirs the cloth drying outside
  weavers' and dyers' houses where the yard is clear. Water flows through the millrace and turns the
  brook mill's wheel only while its connection is visible. Cottage, farmhouse and mountain home chimneys
  trail smoke in the breeze. The same gust passes through treetops and catches the light on grass tips.
  Fog hides the plumes. This activity adds no units or creatures.
- **Local illumination** (ADR-639). Gate and workshop lanterns light nearby stone and ground.
  Crystal seams pulse softly, hot fissures light the surrounding crust and furnaces shed occasional sparks.
  Light follows the turned building, including roadside inns, market stalls and dwelling braziers.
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
  [Decorative density](../../technical/geometry.md#decorative-density) falls gradually for small grass
  patches, daisies, bramble runners and [regional plants](../../content/environment-gaps.md).
  Returning to the same zoom restores the same plants. [Environmental motion](../ground-cover-plan.md#6-environmental-motion)
  includes recovering grass and floating leaves. Airborne details appear only in live sight.
  Clutter is passable and absent from map files and saves. The same terrain and known surroundings give the same
  placement. **Ground clutter** in F10 → Settings and the editor's View menu controls this layer. Both default to on.
- **Relief** (ADR-075, ADR-181, ADR-182, ADR-478, ADR-483, Warcraft III-like): looks only; no rule, the AI or a battle reads it, and the
  battlefield stays flat. Walkable ground lies between **0 and 4 cell widths** high, water below 0, impassable rock above 4; a corner
  where water meets anything else is the shoreline: at 0 a beach; beside walkable ground it may stand up to 4, the lip of a **cliff coast**
  dropping straight into deep water (its bed a cell down at the first corner). The height is the map's own data, one value **per tile corner** in steps of
  1/8 cell width, so tiles always meet; the [generator](../random-maps.md#relief) sets it by terrain and the
  [map editor](../tools.md#map-editor) reshapes it within the same limits. Heights by terrain *(placeholders)*: swamp and ice 0–0.25; beach
  0.5; sand 0.75; grass, dirt and cursed lands 1; forest floor and subterranean 1.25; wasteland 1.5; snow 2; rough 2.5; highlands 3; lava
  3.25; rocky ground 3.5; shallow water's bed −0.25 (flat); deep water's bed sinks 0.5 a corner from the shore, down to −1.5.
  **Cliffs**: draw impassable rock at 75% of its stored rise above the local foot (ADR-847).
  Keep the shared edge with land or water fixed. The surface adds a rounded ridge according to
  the surrounding rock cover, with a nominal lift of 1.125 cell widths and 35% variation either way.
  Even a one-tile wall keeps a distinct crest. Only steep faces receive additional ledges.
  **Water** lies at height 0 over deep and shallow water. Temperate and tropical water show the bed near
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
- **Cliff faces** (ADR-622). Broad capstones, broken shelves and tapering spires project from steep
  slopes. Offshore stacks widen below the waterline. The profiles use the same vertex budget.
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
  Keep the silver mercury bottle simple, with a visible cork and no handles.
  Loose lumber and its sawdust use 80% scale. The light spans the same area as for other resources.
  Coins in an open treasure chest catch the same moving light as loose gold. Small flashes pick out individual gems.
  A soft light picks out the silhouette of a resource pile in its own colour. Chests, Pandora's Box and loot
  that disappears on collection have a warm glow. It fades under fog and stays quieter than artifact light.
  Campfire flames rise between the logs, with drifting sparks and coals inside the stone ring.
  Treasure and mage chests show their contents. A teal crest marks the treasure lid and a blue stone centres
  the mage's star. A red eye seals Pandora’s Box. One loose lid bridges three square supply crates.
  Sealed Pandora’s Box and the fallen adventurer have inspection names without floating captions.
  Artifacts float at 70% of model scale. Their rim, glints and soft light spilling onto the ground
  match the hero screen's rarity colours, including green for set pieces. Each catalog entry
  has its own model. Inscribed scrolls use the model for their spell level. Unresolved random
  pickups use the winged medal, armillary orb and garnet crown (ADR-592). Give [all named artifacts](../../papers/artifact-depth/README.md)
  physical depth. Show the rims of shields and helms, the folds of cloaks, open chain links,
  rolled scroll ends, bevelled cutting edges and curved glass above a separate mount.
  Keep the inventory painting on these forms so players can recognise the same item from either view (ADR-799).
- **Removable guards and prisons** (ADR-800, ADR-823). Give each Border Guard a square
  stone tower with an arched door and a gilded shield tilted towards the camera. The keyhole
  identifies the colour by shape too. Red uses a triangle, blue a square, green a hexagon
  and black a decagon. Crown the Quest Guard’s Scribe’s Tower with an open book, quill
  and red wax seal. Keep the prison's curved ribs open above the cell and the brass padlock
  facing the approach. Check the [towers at travel zoom](../../papers/gothic-guards/README.md).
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
- **Town atmosphere** (ADR-832). Keep the view free of falling snow, rain, embers and other
  town-wide particles. Use the same switch for low mist, light shafts, spray, plumes and small
  lights around mushrooms, graves and lily beds. High shows both layers. Medium shows half the
  local lights and omits the mist, shafts and plumes. Low omits both layers.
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
  draws the mist as height fog and halves the fireflies. Both load the full 1024 px model textures.
  **Low** uses the 256 px set from the next game begun or loaded (ADR-750). Low, for integrated
  graphics, also leaves out the bloom, the fireflies and the void's nebula (its stars stay), draws smaller hard shadows nearer the
  camera and the 3D scenes at a base scale of three quarters of the window's resolution. On Low the adventure map samples
  one pattern per terrain, varying its coordinates smoothly to hide repetition. Neighbouring terrain types still blend by height,
  and the colour, lighting and glow maps move together (ADR-705). The level holds on the map, in battle
  and in the town scene. The "Atmosphere" switch keeps its meaning (the mood on or off) at every level.
- **Map resolution** (ADR-725, ADR-752). In F10 → Graphics, Auto starts at full resolution on
  integrated graphics and adapts to GPU load. It keeps the preset scale elsewhere. Fixed keeps the preset
  on any adapter. Dynamic lowers 3D resolution when the GPU falls behind. Dynamic (FSR 2) reconstructs the picture using previous frames. It can preserve finer
  detail and costs extra video memory. The HUD stays at full resolution. Cinematic views, towns and
  battles use the preset. On High and Medium, sustained GPU load also reduces weather and fireflies.
  Selection markers, routes and action effects keep their normal timing.
- **Scenery detail distance** (ADR-673, ADR-720, ADR-721). High retains finer shapes and surface detail farther away.
  Low switches sooner. This covers [map models](../../technical/geometry.md#map-pilot-levels) from ground cover
  and trees to guards, pickups, artifacts, mines, sites and town exteriors. The graphics preset determines
  which textures are loaded. Preserve the outlines of wings, rewards and entrances as the camera moves.
- **Editor hardware** (ADR-590, ADR-705). The map editor supports Medium and High only. Low-end hardware, including the
  Zen 4 integrated Radeon, is outside editor support. The editor shows the whole map. The Graphics budget
  preference selects High (default) or Medium. Both use 1024 px model textures, native rendering and full
  terrain shading. See [editor timing and memory targets](../../technical/performance.md#editor-timing).
  [Map detail](../../technical/geometry.md#map-pilot-levels) adapts independently.
- **Memory** (ADR-558): how much the game keeps loaded to spare a wait, a setting on this computer below "Graphics": **Auto** (default)
  keeps the town scenes of the factions the people at this screen hold (their towns', each person's in the town list's order, at most
  eight) while the computer's free memory leaves 2 GB over and the game's video memory leaves room under the [graphics preset limit](../../technical/performance.md#game-timing) for one
  more and for one to open after it; one goes when no room is left to open one; on the Low graphics level it keeps one. **Keep more** keeps one a faction whatever the computer reports; **Keep less** keeps one.
  A kept town scene opens at once. Local hot-seat games can prepare model files for starting areas of up to 128 remembered
  objects. With one town layout kept, only the next two local players are considered at a time. This does not reveal
  other players' maps or run in a LAN game (ADR-666).
- **No first-sight stutter** (ADR-494): as a game begins, every way the map draws something (the water, the glows, the effects, each
  kind of object) is drawn once out of sight, so the first time one comes into view does not stall a frame.
- **A living world** (ADR-489): trees, shrubs and ground plants sway in the wind (a vertex shader; stiff pieces such as pebbles, bones,
  leaf litter and logs not, and the nature models keep their normal and roughness maps and let light through their leaves);
  water laps on the beaches (bands of foam running up the shore and back); a few birds circle near the camera, on the surface;
  flags ripple on their poles and smoke drifts from the forge stacks in Haven, Academy, Inferno
  and Stronghold (ADR-529, ADR-804).
- **Adventure flags** (ADR-211, ADR-683). Cloth shows the last known owner's colour, grey for neutral sites.
  A town bears its own faction's figure, even after capture. Mines, dwellings and resource providers bear the
  starting faction of the owner the viewer last saw. Their flags stay plain when neutral or when the owner
  started without a town. The editor previews the first owned town by id and leaves a random faction unresolved.
  Light or dark stitching contrasts with the cloth and fades at overview distance so the colour remains clear.
- **Adventure towns** (ADR-858). The eight playable towns show Settlement, Fort, Citadel or Castle
  according to the last fort level seen by the viewer. A faction fence gives way to stronger defences
  around the entire town. Give each faction its own street plan, stair profile and roof palette.
  Keep the entry legible against the local terrain and place the tallest landmarks behind it.
  Two of six homes become faction buildings at each upgrade. These landmarks
  suggest the town's character and do not reveal its building list. Fly the owner's colours and the
  town's arms on the hall, both rear towers and two hangings beside the recessed, open entrance.
- **Adventure map reactions** (ADR-645). Single-model fallback towns gain courtyard details at
  4, 8 and 13 permanent building and dwelling levels. Only the last observed stage appears in fog.
  Weekly recruitment stock leaves dwellings unchanged. During a witnessed mine capture the old flag lowers, the yard changes hands and the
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
  In Refog, all three looks show [remembered land](../adventure-map.md#fog-of-war) in subdued slate blue.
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

### Mounted heroes

Use the [same rider and mount](../../content/art/mounted-heroes/README.md) for a hero on the
adventure map and [in battle](battle.md#battle-screen) (ADR-852). The figure reflects the hero's
faction, class and gender. Conflux fields Magic riders and Dragon Utopia fields Might riders.
Keep the spear or staff upright and the pennant flying back above the rider's head.

The cloth takes the player's colour. The emblem and the shape of the free edge identify
the hero's faction, even in a mixed army. Match the [town banners](towns.md#town-screen)
where the faction has a fort.

| Faction | Pennant | Faction | Pennant |
|---|---|---|---|
| Haven | Swallowtail | Dungeon | Hooked fork |
| Sylvan | Leaf | Stronghold | Axe blade |
| Academy | Stepped edge | Swamp Bestiary | Twin lobes |
| Necropolis | Torn edge | Conflux | Crystal points |
| Inferno | Trident | Dragon Utopia | Swept wing |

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
