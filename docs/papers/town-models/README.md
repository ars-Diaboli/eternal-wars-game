# Town models and upgrades

[Open the offline gallery](index.html) to compare all eight playable towns with the
[reference paintings](../../content/faction-art.md). Each town has three in-game views.
**Base dwellings** keeps the chosen lines at level one. **Upgraded** raises all seven to
level two. **Alternate dwellings** swaps the choices at tiers two and four. The rest of
the town stays fully developed in all three views.

![The eight upgraded towns in play, in the same order as the table below](in-game.jpg)

Choose **All buildings** for the 324 models. Select a building to compare its levels at
the same scale. Dwelling labels name the creature you can recruit at each level.
**Skyline** isolates the Capitol inside its Castle next to the faction
landmark. Use the left and right arrows to turn this group. Use up and down to switch
towns. Open an image to inspect the full-size view.

[Inspect the Haven shoreline at Capitol level](haven-capitol.webp),
[compare the four settlement stages](haven-progression.jpg) or
[see the eight skylines together](overview.jpg).

## Streets and skyline

Each opening view follows a different route through town. In Haven the street climbs
from the docks to the keep on the right. Academy steps up to a temple on the left
with the observatory across the valley. In Sylvan the road forks beneath the giant
tree. Dungeon wraps around the Mana Spring. Switch between towns with the arrow
keys to compare the same trades. Look at the roofline, width, entrance and the way
each building turns towards its own stretch of road.

Zoom in on Sylvan’s spiral stairs and leaf-shaped balcony rails, Academy’s ribbed
domes and brass fittings, or the carved tracery around Necropolis’s rose windows.
Around a forge or a lit window, the colour of the light carries onto nearby stone
and timber.

The keep shows the fort level. The same stretches of landscape remain visible from a
village to a Capitol. Compare Haven’s wooded headland with Academy’s icefall, Sylvan’s
footbridge with Bestiary’s flooded ruins, the burial grounds of Necropolis with Dungeon’s
crystal seams, and Stronghold’s sandstone shelves with the lava channels of Inferno.
The [siege battlefield](../../design/combat.md) still uses the town's defensive structures.

## What to take from the references

The ten primary paintings set the architecture, light and terrain. For the other games the
comparison draws on published descriptions, indexed screenshot descriptions and developer material.
No reference game assets enter the models.

- **Heroes V**. The [Sylvan view](https://steamcommunity.com/sharedfiles/filedetails/?id=526298176)
  suggests a settlement that depends on its tree. Decks, warm windows and a cool distance make
  the depth easy to read. Compare the [Haven](https://h5.heroes.net.pl/miasta/przystan) and
  [Sylvan](https://h5.heroes.net.pl/miasta/sylwan) building sets. Give each place a different way
  to travel between buildings. Let the player turn to see how a bridge meets a landing. Keep
  the opening shot still so a returning player can go straight to a familiar door.
- **Olden Era**. Compare the [six town screens](https://heroes3wog.net/homm-olden-era-all-6-factions-town-screens/)
  with the [developers' art discussion](https://steamcommunity.com/games/3105440/announcements/detail/510737555678822927).
  Read the skyline at thumbnail scale first. Separate a few strong landmarks with strips of sky,
  group the quieter buildings around them and keep the bottom of the view calm above recruitment.
- **Heroes III**. The 3D reference here is the [announced remake](https://news.ubisoft.com/en-us/article/54MdgBHzrGnGT0mwKtT9aq/heroes-of-might-and-magic-iii-remake-return-to-erathia-in-2027).
  Treat the [Castle reveal](https://www.notebookcheck.com/Legendaeres-Heroes-of-Might-and-Magic-3-bekommt-vollwertiges-3D-Remake.1378413.0.html)
  as work in progress. A road, low market roofs and a distant keep suggest how to give a
  grand view human scale. Carry wear from the threshold down to the road. Place small signs
  of work where a traveller would stop.

## The eight playable towns

The triangle column takes the most expensive level on each plot, including mutually
exclusive dwellings. Each town keeps two 5 × 5 m sites with 6 m of clearance and
40,000 source triangles between them. The coordinates are local X, Z in metres.
**Reserved sites** projects both volumes through the foreground. Check the ground,
sightlines and picking again when a new building takes a site.

| In game | All buildings | Plots | Models | Triangles | Site A | Site B |
|---|---|---:|---:|---:|---|---|
| [Haven](haven-game.webp) | [Catalogue](haven-catalogue.webp) | 22 | 41 | 373,400 | −8, 14 | 17, 13 |
| [Sylvan](sylvan-game.webp) | [Catalogue](sylvan-catalogue.webp) | 22 | 41 | 355,820 | −14, 12 | 15, 12 |
| [Academy](academy-game.webp) | [Catalogue](academy-catalogue.webp) | 23 | 42 | 379,576 | −11, 11 | 22, 9 |
| [Necropolis](necropolis-game.webp) | [Catalogue](necropolis-catalogue.webp) | 23 | 42 | 399,037 | −12, 10 | 13, 12 |
| [Inferno](inferno-game.webp) | [Catalogue](inferno-catalogue.webp) | 22 | 41 | 368,028 | −11, 13 | 13, 12 |
| [Dungeon](dungeon-game.webp) | [Catalogue](dungeon-catalogue.webp) | 22 | 41 | 375,820 | −18, 10 | 5, 13 |
| [Stronghold](stronghold-game.webp) | [Catalogue](stronghold-catalogue.webp) | 20 | 38 | 338,481 | −12, 10 | 10, 14 |
| [Bestiary](swamp-bestiary-game.webp) | [Catalogue](swamp-bestiary-catalogue.webp) | 20 | 38 | 350,339 | −15, 12 | 14, 10 |

[Conflux](conflux-left.webp) and [Dragon Utopia](dragon-utopia-left.webp) show enlarged adventure
exteriors. Their town screens remain proposals. At Conflux, vary the height of the elemental
shrines around the orb and keep a plinth and a grass shelf open. At Dragon Utopia, follow a
diagonal fault above the rib gate and allow for ledges by the watchtower and spring.

## Checking the models

The 174 plots have 150 additional levels, including an upgrade for each of the 72
dwelling lines. Each model has 8,066–19,759 triangles. The average share below 2 px²
at the three 2560 × 1440 camera angles ranges from 18.28% to 66.59% per model. Keep
fine details that help the close view. Check whether a change to the roof, silhouette
or entrance would read better at normal zoom before spending more of the two million
source triangles available per town. The size limits on individual buildings allow
388,000–442,000 triangles across the existing plots, depending on the town.

Follow [town authoring](../../technical/content-authoring.md#town-layouts) to regenerate the meshes
and [geometry](../../technical/geometry.md#town-screen-models) for source and frame limits.
To reproduce the studio renders and game checks after importing, run from the project root.

```powershell
& $env:GODOT --path src/Apps/EternalWars.Game --audio-driver Dummy --resolution 256x144 --script "$PWD/tools/town-studies.gd" -- "$PWD/.shots/town-plates"
./tools/smoke-godot.ps1 -Only 'game-town-layouts,game-town-upgrades,game-town-alternates,game-town-states' -RenderingDriver d3d12 -Jobs 1 -Png -Out .shots/town-review
./tools/smoke-godot.ps1 -Only 'game-town-build,game-town-pick,game-town-scene,game-town-camera,game-town-shell,game-town-budget,game-town-budget-kept' -RenderingDriver d3d12 -Jobs 1 -Out .shots/town-checks
```

The game previews use frames 23, 33, 43, 53, 63, 73, 83 and 94 of the three matching
town runs. The Haven settlement comparison takes the first four from `game-town-states`.
For the full-size upgraded views, set `Resolution = '2560x1440'` on the
`game-town-upgrades` scenario in a local copy of the script. The other views use 1600 × 900.
The frame probe counts the whole scene including the ground, houses, trees, outcrops,
depth and shadow passes. It has a separate limit of 1.5 million submitted triangles.

On a Radeon RX 7900 XT at High with Direct3D 12, both 1440p runs passed the count
and memory checks. Across the 56 samples, including transitions, the separate peaks
were 1,445,267 submitted triangles, 656 draws and 2,097 MB. One switch to
Necropolis took 1,026.6 ms, exceeding the one-second target.
GPU time reached 5.6 ms. During recording, 40 of the 56 CPU frames exceeded
16.7 ms. Measure frame pacing outside movie capture before drawing conclusions
about 60 fps.
