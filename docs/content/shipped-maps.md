# Shipped maps

The hand-made maps on the new-game screen, small to large. The editor opens each of them but Demo Valley from Help > Sample maps.
Random maps come from [templates](../design/random-maps.md).

## Map files

These sixteen are map files in `src/Core/data/maps`, composed from recipes with the [map composer](../technical/map-composing.md) (ADR-759). Every start has
a town, a hero, a sawmill, an ore pit, a gold mine and as many finds around it as the others, from its own country's list. Players pick their factions, except where the setting names them. Every map
opens with its story, has rumours of its own in the taverns, and quests at the Seers' Huts.

| Map | Size | Players | Setting |
|---|---|---|---|
| Harvest Vale | 48 × 48 | 2 | Two farm towns on one river, with mills and orchards between wooded hills |
| Barrowlands | 64 × 64 | 2 | A moor of burial mounds, standing stones and graveyards, where a dead king's hall holds the best finds |
| Deepdelve | 64 × 64, with an underground | 2 | Two mining companies on one mountain; their shafts meet in the caverns below |
| Saltfen Causeway | 72 × 48 | 2 | One road through a salt marsh, the dead in the west and the reed folk in the east |
| The Dragon's Graveyard | 80 × 64 | 2 | Hills grown over the bones of a giant dragon, with the richest land between its ribs |
| The Old Wood | 72 × 72 | 3 | A forest whose trails all lead to one tree, with a witch's mere and fairy glades on the way |
| Glacier Crown | 80 × 80 | 3 | Three snowbound valleys outside a ring of peaks, a frozen lake and a dead college inside it |
| The Red Canyons | 96 × 64 | 3 | A desert maze of red rock around the only oasis |
| The Drowned Kingdom | 96 × 72 | 3 | Causeways between lakes, with the ruins of a flooded realm on every shore |
| Cinder Caldera | 72 × 72 | 4 | Four forts on the slopes of a waking volcano |
| Shattered Coast | 96 × 96 | 4 | Four islands around a lighthouse, joined by sandbars to wade and portals across the map |
| The Long Road | 144 × 40 | 4, two against two | One road from the dunes to the snow, a new country every few days |
| Riverlands | 112 × 112 | 4, two against two | A great river with an island, a delta and few fords between the allied banks |
| The Singing Stones | 96 × 96 | 5 | Five clans on the tundra around a stone circle |
| The Crownlands | 128 × 128 | 6, two against two against two | Six duchies around the walled capital of a king without an heir |
| World's Edge | 144 × 144, with an underground | 8 | Eight realms from the ice to the dunes on the last continent, with a dark country below |

## Shrines and warcry sites

The 16 maps have 120 spell shrines. Each has a school and level, with the spell drawn at
game start. Look for Nature shrines in the Old Wood, Chaos in the Red Canyons and Arcana
around Glacier Crown. World's Edge has all six schools at each of the three levels.

The 20 warcry sites share a horn as their emblem. The drums add Intimidate and the fire
court adds Terror. These are the **visit cells** in the editor's zero-based grid.

| Warcry | Map and entrance |
|---|---|
| Rally | Harvest Vale (10,16), Barrowlands (29,35), Deepdelve (11,18), Saltfen Causeway (39,35), The Old Wood (36,41) |
| Rally | Cinder Caldera (40,40), Shattered Coast (40,49), The Long Road (77,6), The Singing Stones (51,52), World's Edge (79,68) |
| Intimidate | Deepdelve (53,50) underground, Glacier Crown (43,41), The Red Canyons (58,30), The Drowned Kingdom (50,13) |
| Intimidate | Riverlands (56,60), The Singing Stones (43,52), World's Edge (85,84) |
| Terror | The Dragon's Graveyard (45,29), The Crownlands (44,55), World's Edge (68,68) underground |

## Optional routes and finds

The tavern rumours point to these sites. Coordinates use the map editor's zero-based grid
and give the **entrance**. For the duel they give the tile that offers the challenge.

| Map | What to look for |
|---|---|
| Harvest Vale | Develop the lumber deposit at (5,25) on the west road. |
| Barrowlands | Black windows at (35,19) and (32,57) overlook the barrows at (31,35). |
| Deepdelve | Below ground, work the ore at (26,32) or clear the abandoned sulfur dune at (50,15). |
| Saltfen Causeway | The mercury deposit lies west of the abbey at (29,25). |
| The Dragon's Graveyard | A level 3 hero can cross the gate south of Marrow at (37,37). |
| The Old Wood | The green key at (48,31) opens the gate at (38,30). The abandoned sawmill stands at (25,54). |
| Glacier Crown | Find the blue key at (43,44) and crystal at (47,44) near the college. The western gate stands at (9,25). |
| The Red Canyons | Take the red key at (52,21) to the gate at (45,37). A gold vein lies at (56,28). |
| The Drowned Kingdom | Three blue windows overlook Old Caer at (50,34). Clear the abandoned alchemist's lab at (42,32). |
| Cinder Caldera | Each slope has a red window overlooking the crater at (36,40), beside the sulfur deposit at (34,41). |
| Shattered Coast | Island portals lead from (41,45) to (47,16) and from (52,51) to (46,81). Return by another route. |
| The Long Road | The gate at (79,13) offers a way back to one of your own towns. |
| Riverlands | Green windows at (55,29) and (63,83) reveal the island at (60,54). A garrison guards the east road at (61,59). |
| The Singing Stones | Visit the astrologer at (64,40). Step onto (47,54) south of the marker to fight twelve wolf riders for 2,000 gold or walk away. |
| The Crownlands | A neutral garrison holds the eastern road to Kingsholm at (82,53). |
| World's Edge | The black key at (57,84) opens the pass at (60,69). Clear the abandoned crystal cavern at (97,42) underground. |

## Maps in code

The last three are [arenas](../design/victory-and-modes.md).

| Map | Size | Players | Setting |
|---|---|---|---|
| Demo Valley | 24 × 18, with an underground | 2 | A first look at the map, without towns |
| Two Towns | 32 × 22 | 2 | Haven and Inferno on one road, with a dead town between them |
| Ember March | 36 × 30 | 2 | Haven's green west against Inferno's burning east |
| Proving Grounds | 35 × 18 | 2 | A mirrored arena with random towns |
| Frostfang Pass | 24 × 31 | 2 | An arena of two mages without towns |
| Four Banners | 41 × 24 | 4, two against two | An arena of allied halves |
