# Map composing

[Guide index](development.md)

## Map composer
`tools/EternalWars.Tools.Maps` puts the shipped map files together from recipes (ADR-759). A recipe is a page of C# that draws the land and names
its places. The composer finds each place the nearest tile where it fits, leads the roads and rivers, keeps a way open to everything, stocks the
land with finds and guards, dresses what is left with scenery, and checks the result. The same recipe always gives the same file.

The original shipped recipes use `FixedPlots` to preserve their authored roads, encounters and
landmarks. The composer retains their original wasteland crater weight and site dimensions, then fits current
sites, including their facing and guard approach. Only ordinary scatter may yield space. It is
replanted nearby on matching ground when possible. New recipes use current dimensions directly.

The result is an ordinary map file. The game embeds the files in `src/Core/data/maps`, not the recipes, and the editor opens them like any other map.
Composing a map again overwrites what was changed in its file by hand, so change the recipe, or stop composing that map.

`dotnet run --project tools/EternalWars.Tools.Maps -- <command>`:

| Command | Does |
|---|---|
| `compose <map key\|all> [--out <folder>] [--pictures <folder>]` | composes the maps and reports on each: size, density, kinds of scenery and finds, the fairness numbers and every problem. `--out` writes the map files, but none that has a problem; `--pictures` writes an overview of each as a PNG. Exits 1 when a map has a problem |
| `lots <map key\|all> [count]` | stocks the same land `count` different ways (24 by default) and names the five lots whose starts are most alike; 0 is even. Write the best one into `Maps/Atlas.cs` |
| `report <map file>... [--pictures <folder>]` | the same report and overview for map files, whoever made them |
| `views <folder> <out folder> <view>...` | copies of the maps without their opening messages, for `map-pictures.ps1` |

The shipped files are made with `compose all --out src/Core/data/maps`, in about half a minute. When only the composer changed, `git diff --stat` on
that folder shows which maps it changed.

### A recipe
Each map is a method in `Maps/<Name>.cs` that returns a `Composer`, with a line in `Maps/Atlas.cs`: the file's key, the method and the lot. Start from the
map nearest to the new one; [Harvest Vale](../../tools/EternalWars.Tools.Maps/Maps/HarvestVale.cs) is the shortest. The order matters:

1. **Land**: `Blob`, `Band` and `Patches` lay ground over ground, each only on the terrains named in `on`. `Border` closes the edge, `Rim` puts a shore
   around water, and `Tidy` takes off lone tiles last. For the underground set `Level = 1`.
2. **Regions**: `Start` for each player (its town, hero, first mines and an even share of finds) and `Region` for the land between, each with a `Kit`, a
   danger from 0 to 4, mines, the share of ground under scenery and the finds per 100 tiles. A kit (`Kits.cs`) says whose beasts, sites, dwellings and
   plants a country has. Every tile belongs to the region it is nearest to on foot, and `size` makes one reach farther.
3. **Places** the story needs: `Town`, `Site`, `Put`, `Mine`, `Guard`, `Link` (gates and portals), `Quest`, `Box`, `Sign`.
4. **Ways**: `River` first, then `Road`. A road joins older roads and runs into the object at its end; with a causeway terrain it fills in water.
5. **Scenes**: `Scene`, `Rows`, `Line` and `Landmark` with the lists of `Scenes.cs`: a village, an orchard, a graveyard, a wall.
6. **Story**: `Players` (teams and factions), `Story`, `News`, `Rumours`, `Prize`.

The composer moves ordinary places to the nearest tile where they fit and reports a place without room.

### Keeping a finished layout

For `Scenes.Village` and `Scenes.Farm`, lead with the main roof (ADR-813). Following pieces
favour the closest lane within five tiles of that roof, or the yard immediately in front. Leave
a tile around entrances. The oven and rick need a supporting building or plot within four tiles
in the same scene. Neither is used as generic filler. The Riverside village stamp groups the
rick and drying rack beside the windmill.

Use `Redress` for an exact scenery plot on a chosen lot (ADR-792, ADR-813). Each tuple gives the
origin on the current level and the scenery ID without `scenery.`. See
[The Red Canyons](../../tools/EternalWars.Tools.Maps/Maps/RedCanyons.cs) for the irrigation works.
The composer reserves free plots before ordinary scatter. On an existing scene it substitutes
an equal footprint at the same origin. It reports a missing origin, different occupied cells
or a replacement that cannot stand on every tile.
The dryland, forsaken, fell and [regional terrain](../papers/terrain-variety/README.md) sets are
reserved for named scenes in these recipes. Authors can use them in the editor.

The composer applies [local variation](../design/random-maps.md#free-paths-and-obstacle-fill)
only to ordinary natural scenery from `Dress`. Earlier scenes, rows, lines, authored pieces and
explicit substitutions inform the nearby choices and keep their original definitions. Match an
automatic change to its placement index. A tree can occupy the open corner of a lake at the
same origin. The [composition review](../papers/scenery-composition/README.md) compares all
sixteen recipes with the generated maps. The [natural detail sets](../papers/wild-scenery/README.md)
can appear as exact substitutions and as alternatives to repeated, automatically filled
pieces. Keep them out of the weighted draw. Check the occupied cells when selecting an
origin for `Redress`, particularly on the open corner of a larger piece (ADR-796).

`lots` compares alternative stocks before these substitutions because the free ground varies.
After changing the lot, check the exact origins again. Compose all maps in a staging folder and
compare the files. For a scenery-only pass, only the chosen scenery definitions should differ.

### Optional routes and challenges

On a settled lot, use `ExactSite` for a free plot in the finished landscape (ADR-818).
Give the upper-left cell and, underground, `level: 1`. The composer appends these sites after
fitting buildings. Their IDs follow the highest used ID, so earlier references remain intact.
Like exact scenery, these sites stay out of alternative lot rankings. Check the plots again
if the stock or scenery changes. Keep the entrance open and use the reachability report
for every start. Compare the [shipped routes](../content/shipped-maps.md#optional-routes-and-finds)
with the game camera.

- Use `Border` for a keymaster and a matching gate. Keep a road to the tent and the opposing
  towns open while the gate is locked. A `QuestGate` checks a single requirement without taking a payment.
- A `Lookout` pairs one Eye with one or more matching Windows. `OneWay` takes the entrance
  first and the exit second. Leave a way back from the landing. Give a neutral `Outpost` troops.
- For a scenario duel, `Challenge` puts a modern combat marker immediately north of an empty,
  passable tile. That tile runs an enabled hero event whose question offers a battle and a
  way to decline. The marker stays blocked. Put the prize and cell removal after the battle
  in the acceptance branch so that declining preserves the offer and only a win pays out.
  The editor still warns about an unused marker. Arena rules are independent of this event.

### What to look out for
- **Shores.** The water takes its look from the ground around it: swamp makes it a bog, sand and beach a lagoon, wasteland acid. Give a clear lake a rim
  of dirt or grass.
- **Moods.** `mood` sets a region's light and mist. The composer thins the dark and misty ones so that the ground stays readable.
- **Even starts.** Every start draws as many finds at the same distances, from its own kit. What still differs comes from the land: the neighbours a hero reaches
  within three days. Search the lots first, and move or resize a region when none of them is even.
  Several lots of a two-player map are often equally even and still favour one seat. Let the computer play each of them on some 20 seeds, then the best
  one on 20 others.
- **Pace.** The report shows how strong the guards are against the treasure they stand before. Random maps come to 40 to 95 %, the shipped files to 40 to
  100 %. Above that, or without a gold mine close before the town, armies stand still for weeks. Check the computer's armies after four weeks, not only who wins.
- **Finds.** A region holds what its danger allows: rarer sites, stronger guards and better artifacts from 2 upwards. A start has weak guards only.

### Pictures
`tools/map-pictures.ps1` shows places on map files through the game's own camera, on low settings unless told otherwise:

```powershell
./tools/map-pictures.ps1 -Godot <console exe> -Views 'harvest-vale:24,20:4','deepdelve:32,34,1:3' -Sheet
```

A view is a file name, a tile with its level, and how many steps the wheel zooms out (negative steps zoom in). `-Maps` takes another folder than the
shipped one. The pictures and their sheet land in `.shots/maps`. Look at every start, the middle and one view from far out before a map ships.

### A new shipped map
1. Write the recipe, add its line to `Atlas.cs` and compose it until it has no problems.
2. Search its lots, then look at the overview and at the pictures.
3. Write the file into `src/Core/data/maps`. The new-game screen, the editor's sample maps, the ranking and the simulator (`game --map <key>`) find it there. Add it to the
   [list](../content/shipped-maps.md#map-files).
4. Let the computer play it: `game --map <key> --runs 20 --days 112` ([simulator](simulator.md#headless-simulator)).
5. Run `ShippedMapFilesTests`, which hold every shipped file to the validator, the current format, fair starts, open ways and a full landscape.

When the map format changes, compose the files again, so that they are written in the current version.
