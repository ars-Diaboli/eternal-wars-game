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
