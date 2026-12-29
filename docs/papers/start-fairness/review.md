# Starting position review

[Compare ten locations at two zoom levels](index.html) · [AI outcomes for every starting seat](ai.csv)

The map analyzer flagged 13 differences across six shipped maps. All 16 files now pass with
zero warnings at the original 20% threshold and the existing one-day allowance for travel.
The changes affect new games on the six maps. Terrain, roads, scenery, starting towns,
quest text and victory conditions are unchanged.

## All 13 advisories

Treasure is estimated gold value within three days. Guards are total reachable army power
within that time. The scout calculation ignores fog and treats encounters as passable.
It estimates opportunities and exposure, including guards a player can avoid. It does not
predict how much a hero can collect in three days.

| Map | Start | Measure | Before | After |
|---|---|---|---:|---:|
| The Drowned Kingdom | Red | Treasure | 72,800 | 79,750 |
| The Drowned Kingdom | Red | Guards | 41,183 | 45,201 |
| The Long Road | Blue | Provider | 4 days | 1 day |
| The Long Road | Blue | Guards | 34,752 | 36,039 |
| Cinder Caldera | Red | Treasure relative to mean | +20.34% | +17.86% |
| Shattered Coast | Blue | Guards relative to mean | +20.34% | +17.32% |
| Shattered Coast | Green | Guards | 36,600 | 41,724 |
| The Crownlands | Blue | Mercury | 1 day | 2 days |
| The Crownlands | Orange | Sulfur | 4 days | 2 days |
| The Crownlands | Purple | Treasure | 68,950 | 77,350 |
| World’s Edge | Yellow | Provider | 3 days | 1 day |
| World’s Edge | Green | Provider | 3 days | 2 days |
| World’s Edge | Purple | Guards | 69,036 | 71,718 |

## Decisions on each map

- **The Drowned Kingdom.** Lockgate had both fewer valuables and lighter defenses. Upgraded
  three guarded artifacts from treasure to minor, replaced a gold pile with a chest and
  reinforced two bandit bands, the wolves and water spirits. Red gains 6,950 estimated value
  against 4,018 additional guard power. The bridge and river crossings remain clear.
- **The Long Road.** Added a windmill by the clay house near Sundial. Blue can reach it on
  day one. The other three players reach a provider by day two. The orcs at the western
  dwelling rise from 16 to 25, with two chests replacing small gold piles in the west.
  Those chests also fall within Red’s three-day reach.
- **Cinder Caldera.** Slagfort’s 68,700 stays intact. Two chests on the southern routes add
  2,400 to both Yellow’s and Green’s three-day totals. The mean rises from 57,087.5 to
  58,287.5. This avoids taking treasure from a start already prone to early losses.
- **Shattered Coast.** Blue’s 59,973 guard power stays intact. Reinforced the two griffin
  groups and the halflings near Saltspire, matching the larger prizes at the wrecks.
  Green’s treasure rises from 94,750 to 102,900. Mean guard power rises from 49,837 to
  51,118. Neither coastal routes nor inland chokepoints move.
- **The Crownlands.** Exchanged crystal and mercury at (13,5) and (18,30), then gold
  and sulfur at (55,98) and (28,89). All six players retain a day-one gold mine.
  The four mine entrances and their guards stay in place. Westgard gets three better
  artifacts and two chests with modest archer and satyr reinforcements.
- **World’s Edge.** Added a windmill by the field and barn at Redgrass and a mystical garden
  near the Saffron Gate oasis. Improved three guarded caches around Stiltwater, with larger
  groups of gnolls, shamans and serpent flies. Purple gains 6,000 treasure value and 2,682
  guard power.

## Verification and limits

A fresh map report covered all 16 shipped files. The simulator self-test passed. Random
generation used seeds 1–6, up to 14 days per map across 12 templates. All 72 runs passed,
and each template met its density target over 20 maps. Generator rules and version 46
remain unchanged.

The simulator played the six affected files before and after with identical settings and
seeds 1–20 for 28 days. No AI commands were refused. All 240 games were still underway
at the cutoff. The CSV records defeats by day 29, mean towns, median army power and
median gold. These are early-game observations with 20 runs per version. For example,
Purple on World’s Edge fell from five early defeats to two, while Red rose from two to
five. Pink still lost six times. Cinder Caldera’s Red lost seven times after the change,
up from six. Treat these as leads for longer playtests. Clearing the analyzer does not
establish equal win rates.

The images come from the Godot game camera on the actual layouts. Opening messages were
suppressed in capture copies. Each pair uses the same focus, zoom, light and seed with
the interface hidden. Artifact appearances can vary as rewards are rolled. One monster
model represents a stack, so count changes alone do not alter its silhouette. Capture
logs showed existing texture UID fallback warnings and no errors.
