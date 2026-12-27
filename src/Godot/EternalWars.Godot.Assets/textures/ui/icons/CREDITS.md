# UI icons

Every UI icon of both apps, in one tree (ADR-421): `<scope>/<look>/<area>/<name>.png`.

- **Scope**: `common` (used by the game and the map editor), `game`, `editor` (the map editor only).
- **Look**: `colour` (always painted in colour), `alu` (always aluminium), or `both/colour` and `both/alu`: an icon drawn both ways, shown in
  the look the player picks under Settings > Icons (aluminium by default). Where one of the two takes is still missing, the other is shown.
  The editor's icons have no look level.
- **Area**: what the icons are for (`resources`, `hero`, `battle`, `buttons`, …).

File names are unique across the tree; `EternalWars.Godot.Shared.Art.IconPlaces` maps each name to its folder and
`EternalWars.Godot.Shared.Art.IconLibrary` resolves the look. Cursors are not here: `../cursors/<look>/` with their own setting.

The sections below are the credits of the folders the icons came from, as they were written.

## Resource icons

Now in common/colour/resources/.

Painted resource icons, 128 × 128 with transparency, supplied for this project by the owner, cut from an icon sheet (2026-11-16, replaced by a new sheet 2026-11-21, and again from RES-1 and RES-2 of ADR-423 on 2026-11-29, mercury the second
take and sulfur the first; prompts
in `docs/content/prompts/icon-prompts.md`). Loaded through
`EternalWars.Godot.UI.ResourceIcons`, which scales them to the size wanted; a missing file shows the resource's name instead.

| File | Used for |
|---|---|
| gold.png | Gold: the kingdom overview, the marketplace (and its buttons), every cost and price on a button or in a line (town, tavern, map dwellings and services, adventure choices, surrender) |
| lumber.png / ore.png / crystal.png / mercury.png / sulfur.png | the other resources, in the same places and the resource bar |

The treasury (the Kingdom (K) button, the player's gold on hand in the resource bar and the tavern window's header) uses the
Treasury skill's chest, `game/colour/skills/estates.treasury.png`.

## Skill icons

Now in game/colour/skills/, game/colour/schools/ (magic.*).

Painted skill icons, 128 × 128 with transparency, generated for this project by the owner (2026-11-16, sets 3–6 replaced 2026-11-21; the magic schools 2026-11-21, sets 9–14; offense, defense, estates' treasury and
prospecting, tactics and Blood Rage regenerated from SKL-1, SKL-2 and SKL-4, the magic schools from SCH-1 … SCH-6, ADR-423, 2026-11-29) as icon sheets and cut into one
file per skill (prompts in `docs/content/prompts/icon-prompts.md`). Each file is named by its skill id (`offense.melee.png`). Loaded through
`EternalWars.Godot.UI.HeroIcons`; a skill without a file shows its text alone.

| Files | Used for |
|---|---|
| offense.\*, defense.\*, estates.\*, pathfinding.\*, tactics.\*, machines.\*, rage.\* | the hero screen's skill rows, the level-up and witch hut choices |
| magic.&lt;town&gt;.spells / .attunement / .mastery | the magic schools' skills, in the same places |
| magic.&lt;town&gt;.png | the school's emblem (the skill group's id), before the school's row in the spell book |
| estates.treasury.png | also the treasury: the Kingdom (K) button and the player's gold on hand |

## War machine icons

Now in game/both/{colour,alu}/machines/.

Painted war machine icons with transparency (160 × 160), generated for this project by the owner (2026-11-16, replaced 2026-11-24 in a three-quarter view, set 7; regenerated in both looks, colour and aluminium, from the paired sheets
MAC-1 and MAC-2, ADR-423, 2026-11-29) as icon
sheets and cut into one file per machine (prompts in `docs/content/prompts/icon-prompts.md`). Loaded through `EternalWars.Godot.UI.HeroIcons`; a
machine without a file shows its name alone.

| File | Used for |
|---|---|
| ballista.png / cannon.png / catapult.png / glaivethrower.png / healing_tent.png / ammo_cart.png | the hero screen's war machines, the blacksmith, the war machine factory and the hero exchange buttons |

OpenAI image generation produced the colour and aluminium cannon and glaivethrower icons using the project's ballista icons as style references.

## Spell icons

Now in common/colour/spells/.

Painted spell icons, 128 × 128, square tiles with their painted backdrop (the sheets' glow is part of each picture), generated for this
project by the owner (2026-11-21, six spells a school; 2026-12-06 the Shadow school whole, SPL-11 and SPL-12 redrawn with SPL-28 … SPL-30,
and Chaos's other eleven, SPL-25 … SPL-27; Light, Nature, Arcana and Death whole, SPL-1 … SPL-8 redrawn with SPL-13 … SPL-24; the better
of each second take kept) from the sheets of
[spell-icon-prompts.md](../../../../../../docs/content/prompts/spell-icon-prompts.md), and cut one cell per file (1.5 % trimmed off each
edge of a cell against seams). Loaded through `EternalWars.Godot.UI.SpellIcons`; a spell without a file shows its name
alone.

| File | Used for |
|---|---|
| &lt;spell id&gt;.png (`light.bless.png` … `shadow.dimension-door.png`) | the spell buttons of the spell book, the hero screen and the battle, and the map editor's spell pickers |

## Artifact icons

Now in game/colour/artifacts/, game/alu/gear/ (slot glyphs, doll).

Painted artifact icons with transparency (512 × 512, the item centred and filling about nine tenths of the square), generated for this
project by the owner (2026-11-29) as sheets of six or four and cut into one file per artifact (prompts in
`docs/content/prompts/artifact-icon-prompts.md`). The faint haze the background removal left on the Angelic Alliance's sheet was
cleared when cut. Where a sheet had a spare cell (a second take of its hardest item), the first take was kept.

| File | Used for |
|---|---|
| icon_artifact_<artifact id>.png | the 117 artifacts of `artifacts.csv` (sheets 1 to 24); a written spell scroll shows its blank scroll's icon |
| slot_<slot>.png | the empty places' glyphs on the paper doll, one for each of the nine slots (sheets 25 and 26) |
| doll.png | neutral fallback if a costume file is missing (sheet 27) |
| doll_might_male.png, doll_might_female.png | overlapping plate and winged plate |
| doll_magic_male.png, doll_magic_female.png | diamond-trimmed riding coat and curved crescent robe, both with painted leather boots |

The four 1024 × 1536 costume cutouts were generated for Eternal Wars with OpenAI's built-in image
generation on 2026-12-20 under the applicable OpenAI terms. The companion designs use the project's
own paired figures as references. See `docs/content/prompts/artifact-icon-prompts.md`, section 27.

## Hero stat icons

Now in game/both/{colour,alu}/hero/ (hero stats and condition), game/both/{colour,alu}/stack/ (the stack panel).

Painted stat icons, 128 × 128 with transparency, generated for this project by the owner (2026-11-16, replaced by a new sheet 2026-11-21; sheets 2 and 8 regenerated in pale satin aluminium 2026-11-26; sheet 34, the battle stack panel's, 2026-11-26; all regenerated in both looks, colour and aluminium, from the paired sheets STA-1 …
STA-8, ADR-423, 2026-11-29) as icon sheets and cut into one
file per stat (prompts in `docs/content/prompts/icon-prompts.md`). Loaded through `EternalWars.Godot.UI.HeroIcons`; a missing file shows the
stat's name instead.

| File | Used for |
|---|---|
| attack.png (double-headed axe) / defense.png (shield) / spell_power.png (wand) / knowledge.png (open book) | the hero screen's stats; attack to knowledge also the training choices; attack and defense also the battle stack panel's |
| mana.png (drop) / experience.png (star) | the hero screen's mana and experience; mana also the battle side plate's |
| morale.png (banner) / luck.png (clover) | the hero card's morale and luck badges, the battle stack panel's |
| movement.png (winged boot) / sleep.png (crescent moon) | the hero's condition |
| scouting.png (spyglass, generated with OpenAI ImageGen in aluminium and bronze using the project's Scouting skill as reference) | the hero card's scouting radius |
| damage.png (crossed swords) / health.png (heart) / speed.png (horseshoe) / initiative.png (pocket watch) / shots.png (quiver) | the battle stack panel's numbers |
| native_terrain.png (pine on a mound) | the battle stack panel's native-terrain mark |

## Heraldry

Now in common/colour/crests/ (crests), game/both/colour/charges/ (charges, the white masks) and game/both/alu/charges/ (their aluminium takes).

Faction crests and charges, 128 × 128 with transparency, generated for this project by the owner (2026-11-18, all replaced by new sheets 2026-11-21; the crests regenerated from CRS-1 … CRS-4, the charges of CHG-1 … CHG-4 in both
looks and the other six in aluminium, ADR-423, 2026-11-29; the white masks' faint background haze dropped when cut) from the "Heraldry" sheets
of [icon-prompts.md](../../../../../../docs/content/prompts/icon-prompts.md) (sets 23–28) and cut one figure per file. Loaded through
`EternalWars.Godot.UI.Heraldry`, which scales them to the size needed; a missing file leaves the faction's name alone.

| File | What |
|---|---|
| crest_&lt;town&gt;.png | the town type's crest (haven, sylvan, academy, necropolis, inferno, dungeon, stronghold, swamp-bestiary, conflux, dragon-utopia) |
| crest_group_&lt;group&gt;.png | the group's crest (dawn-covenant, ashen-court, unbound, firstborn) |
| charge_&lt;id&gt;.png | the same figure without the shield: in `colour/` flat white on transparency, for one-colour use (banners, map markers); in `alu/` cast in aluminium |

Used: the crests before a town's name (town list, town screen, kingdom overview), on the hero screen's title for a roster hero, on the
tavern's hero cards, in the new-game screen's faction column, the leaderboard's faction column and the map editor's faction choices. The
group crests and the charges are not used yet.

## UI icons

Now in common/…, game/…, editor/… by the table in `EternalWars.Godot.Shared.Art.IconPlaces`.

Button icons, 128 × 128 with transparency, generated for this project by the owner (2026-11-05, 2026-11-11, 2026-11-17; the action and battle icons of sets 15–18 and the buttons of sets 19–22 replaced 2026-11-21; sets 30–32 2026-11-24; every one of sets 15–22 and 29–32 redrawn in pale satin aluminium, ADR-312, 2026-11-25; sets 17, 18, 30, 32 and the new 33 regenerated 2026-11-26; sets 35–37 2026-11-29; the action buttons regenerated in both looks, colour and aluminium, from the paired sheets ACT-1 … ACT-11, ADR-423,
2026-11-29; the marks and the spells mark likewise from MRK-1 … MRK-5; the plain buttons and the replay bar from BTN-1 … BTN-6, cut with one frame for
the set so the symbols keep one stroke weight; the army and artifact buttons likewise from ARM-1 … ARM-4, the formations from ARM-5 on 2026-12-05), cut from the sheets of
[icon-prompts.md](../../../../../../docs/content/prompts/icon-prompts.md) (sets 15–22, 29–33, 35–37; ACT-1 … ACT-11, MRK-1 … MRK-5, BTN-1 … BTN-6, ARM-1 … ARM-4). Loaded through
`EternalWars.Godot.UI.UiIcons`, which scales them to button size; a missing file leaves the button text-only.

| File | Used for |
|---|---|
| close.png | Close buttons, Delete (saves, map events) |
| confirm.png | OK, Accept, Start, Apply; Start battle and Return to the map in battle |
| hero.png (closed helm with a crest) | the map's "Hero screen (H)" action button |
| info.png (scroll) | not used |
| arrow_left.png / arrow_right.png | previous / next hero, Back |
| arrow_up.png / arrow_down.png | move a map event or event action up / down |
| plus.png / minus.png | add player; remove player, remove a condition |
| ban.png | the editor's Bans tab; Cancel in the map events form |
| settings.png (cogwheel) | the game menu's Settings tab |
| menu.png (three bars) | the game's Menu (F10) button |
| save.png (closed book) / load.png (open book) | Save and Load in the game menu and the map editor, the "Save and load" tab, the template editor's Save, "Save replay" |
| undo.png / redo.png | the map editor's Undo and Redo |
| zoom_in.png / zoom_out.png, lock.png / unlock.png | not used yet |
| hourglass.png (hourglass on its side) | Wait (W) in battle |
| end_turn.png (upright hourglass) | End turn |
| switch_level.png (double-headed arrow, up and down) | Switch level (L); the map editor's Level (L) |
| spell_book.png (clasped book with a rune) | the map's "Spell book (C)" action button; the spell book's button beside the battle's side plate; the town's "Spell book (owned)" |
| spells.png (a large spark and two small ones) | the hero screen's spell list; in battle, a spell mark without an icon of its own |
| quests.png (tied scroll with a seal) | Quests (Q) |
| puzzle_map.png (map piece with a jigsaw tab) | Puzzle map (P) |
| dig.png (upright shovel) | Dig (G) |
| kingdom.png (crown) | Kingdom (K) |
| marketplace.png (balance scales, a coin in one pan) | Marketplace |
| thieves_guild.png (hooded mask, a dagger's hilt) | Thieves' guild (town, tavern) |
| defend.png (round shield with a boss) | Defend (D) in battle |
| warcry.png (war horn) | the warcry buttons in battle |
| retreat.png (tattered flag on a broken spear) | Retreat (R) |
| surrender.png (sword pointing down, a cloth tied on) | Surrender |
| quick_combat.png (crossed swords, lightning) | Quick combat (Q) |
| auto_combat.png (crossed swords, cogwheel) | Auto combat (the offer before a battle) |
| move.png (double chevron) | Move in the action grid |
| cast.png (spark over an open hand) | the battle action grid's "The stack's own spell" while the spell has no icon of its own |
| next_hero.png (helmet, arrow), melee.png (sword), shoot.png (arrow in flight) | not used yet |
| difficulty_easy.png (pawn), difficulty_normal.png (knight), difficulty_hard.png (bishop), difficulty_expert.png (rook), difficulty_master.png (queen) | the difficulty levels (ADR-225): the new-game screen's difficulty row and the victory screen at a hero portrait's size (48 px), the leaderboard; both looks, cut from DIF-1 … DIF-3 (ADR-423), the second queen unused |

## Map and template editor

Generated for this project by the owner (2026-11-21; sheets C4, C7, C12 and C13 2026-11-22), cut from the sheets of
[editor-icon-prompts.md](../../../../../../docs/content/prompts/editor-icon-prompts.md) (E1–E6, C1–C13; one cell each, the E6 spare
unused).

| File | Used for |
|---|---|
| tool_terrain, tool_road, tool_river, tool_height, tool_start_zone, tool_scatter | the brush tools (palette, Tools menu) |
| tool_object, tool_monster, tool_grail, tool_link_gates, tool_stamp | Object, Monster (also the template's Monsters guard), Grail, Link gates, Paste and Save selection as stamp |
| tool_measure | the Measure tool |
| tool_select, tool_move, tool_erase | Select, Move, Erase |
| tool_fill | the Terrain tool's Fill option |
| zone_start, zone_ai_start, zone_treasure, zone_junction | the template editor's Add buttons and zone Type list |
| connection_normal, connection_wide, connection_gate, connection_portal | the template connection's Kind list |
| guard_garrison, guard_border, guard_border_gate | the template's guard lists |
| cut, copy, paste, duplicate, delete, select_all, deselect, rotate, mirror | the Edit menu's commands |
| crop, resize | Crop to selection, Resize map |
| link | the inspector's New and Edit event links |
| new, save_as, quit, play, help, command_palette | New map (and the template's New), Save as, Quit, Test the map, Help, Command palette |
| panel_left, panel_bottom, panel_right, panels_hide | the View menu's panel switches |
| eye, eye_off | a layer shown or hidden (Layers) |
| inspector, layers, events, history, output | the panel tabs and the View menu |
| filter | not used yet |
| error, warning | the Problems tab, its filters and list, the status bar's problem counts, the template's issues |
| favourite, favourite_off | the object browser's favourite button |
| height_raise, height_lower, height_level, height_smooth | the Height tool's actions |
| brush_round, brush_square | the brush's Round option |
| generate, new_seed, arrange | Generate (the panel and the template editor), New seed, Arrange |
| mirror_vertical, mirror_horizontal, mirror_diagonal | the template's Symmetry list |
| strength_none, strength_weak, strength_average, strength_strong | the template zone's Monsters list |
| grid, top_down, focus, whole_map, go_to, bookmark | the View menu's Grid, Top-down view, Focus, Whole map, Go to and bookmarks |
| map, players, conditions, week_events, rumours, texts | Map settings and its window's tabs |
| tool_panel, overlays, fairness, minimap | the side bars' Tools, Overlays and Fairness panels, the minimap's heading |
| find, sample_maps | Find on the map; the sample maps on the empty map's card |
| export_report, export_picture | Export report, Export map picture |
| map_tab, template_tab | the Map and Template tabs |
| town_can_build.png (mason's hammer), town_fully_built.png (laurel wreath) | the town list's mark after each town: the hammer lit while the town can build today, dimmed once it has; the wreath when nothing is left to build |
| level_surface.png (sun), level_underground.png (cave arch with stalactites) | the Switch level (L) button, showing the level it goes to |
| pause.png, next_turn.png, next_day.png, skip_to_result.png (triangle to a flag), take_over.png (play triangle under a start marker) | the replay bar: Play/Pause (play.png while paused), Next turn, Next day, Skip to the result, Play from here |
| route_attack.png (crossed swords), route_visit.png (open hand), route_pick_up.png (hand closing on a coin), route_enter_town.png (town gate), route_meet_hero.png (handshake) | the mark over a route's end: what the hero does there |
| split.png, split_one.png, spread.png, singles.png, gather.png (piles of counters) | the action strip's Split, One, Spread, Singles and Gather (town, hero and exchange screens); sheet 35, the spare gather unused |
| send.png, send_all.png, swap.png, dismiss.png, dismiss_hero.png (a struck-through helm) | the strip's Send, Send all and Dismiss; the exchange spine's swaps and the town screen's Swap; Dismiss hero; sheet 36 |
| give_all.png (three piles over an arrow) | not used yet: the spine's give buttons keep the arrows, which show the way; sheet 36 |
| sort.png, take_off_all.png, join.png, take_apart.png, level_up_open.png (a star under a chevron) | the backpack's Sort, Take off all, a relic's Join and Take apart, the portrait card's Open (a waiting level-up); sheet 37, the spare join unused |
| formation_loose.png (three piles apart, arrows outward), formation_tight.png (the piles together, arrows inward) | the hero screen's Loose and Tight formation buttons (ADR-462); ARM-5, the second takes kept |
| town_hall.png (a gabled hall), recruit.png (a pike with a pennant), mage_guild.png (a slender rune-banded tower), tavern.png (a lidded tankard), blacksmith.png (an anvil and hammer), town_fort.png (a crenellated tower), caravan.png (a covered wagon) | the town screen's quick buttons: Hall, Recruitment, Mage guild (or War lodge), Tavern, Blacksmith, Fort, Caravan (the Marketplace takes marketplace.png); both looks, TWN-1 … TWN-4 |
| transformer.png (a cauldron with a skull), building_info.png (a dressed stone block with a mason's mark) | the town's window grid: the Undead Transformer, and each built building that only shows its information; TWN-4, TWN-5 |
| upgrade_all.png (a shield with an up chevron), exchange.png (clasped gauntlets), governor.png (a chain of office), garrison_enter.png / garrison_leave.png (a gate, the arrow in or out) | the town's heroes grid: Upgrade all, Exchange, the governor, the visitor into the garrison and the garrison hero led out; TWN-5 … TWN-7 |

The resource icons are in `../resources/` (see its CREDITS.md).
