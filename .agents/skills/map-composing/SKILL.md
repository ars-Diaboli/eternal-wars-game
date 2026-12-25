---
name: map-composing
description: Compose, change or restock Eternal Wars shipped map files from recipes, with overviews, even starts and pictures from the game camera. Use for new hand-made maps, themes, landscapes and scenes.
---
# Compose a shipped map

Follow the [map composer guide](../../../docs/technical/map-composing.md#map-composer). It lists the commands of `tools/EternalWars.Tools.Maps`, the parts of a recipe and the steps for a new shipped map.

1. Settle the map in a few lines before drawing: size, players and teams, the land in one sentence, what is in the middle, what each region is called, how players meet. Compare with the maps in `Maps/Atlas.cs`, so that a new one has a shape, climate and story of its own.
2. Copy the recipe of the nearest map and change the land first. Compose with `--pictures` and look at the overview until the coast, the ways and the regions read at a glance. Then add places, scenes and texts.
3. Read the whole report. Fix every `PROBLEM` line. Treat a fairness line as a question about the land around that start.
4. Rank the lots once the land is settled. A change to the land needs a new ranking, a new text does not.
5. Look at the map in the game with `tools/map-pictures.ps1`: each start, each region's middle, one view from far out. Apply [map readability](../../../docs/design/presentation/adventure-map.md#adventure-map-readability). Judge what a player sees, not the numbers.
6. Let the computer play it on at least 20 seeds, since a few seeds say nothing about the seats. Look at the armies and the income after four weeks, not only at the winner. Check the ends with map-design-review, and use gameplay-balance if one seat keeps winning.

Aim for the density of the shipped files: 50 to 60 % of the free ground under scenery, 3.5 to 5.5 finds per 100 tiles, a find within two tiles of any walk. Scenery belongs to a place: a village has fields, a wreck lies on a reef. Prefer one more scene to one more patch of forest.

A missing kind of country is a new `Kit`, a missing kind of place a new list in `Scenes.cs`, both from ids in the scenery and object tables. Change the composer itself only for what no recipe can say, then compose all maps and compare their overviews, since every file can change.
