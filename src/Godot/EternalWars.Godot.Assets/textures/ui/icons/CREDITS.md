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

Painted resource icons, 128 × 128 with transparency, supplied for this project by the owner, cut from an icon sheet (2026-11-16, replaced by a new sheet 2026-11-21; prompts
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

Painted skill icons, 128 × 128 with transparency, generated for this project by the owner (2026-11-16, sets 3–6 replaced 2026-11-21; the magic schools 2026-11-21, sets 9–14) as icon sheets and cut into one
file per skill (prompts in `docs/content/prompts/icon-prompts.md`). Each file is named by its skill id (`offense.melee.png`). Loaded through
`EternalWars.Godot.UI.HeroIcons`; a skill without a file shows its text alone.

| Files | Used for |
|---|---|
| offense.\*, defense.\*, estates.\*, pathfinding.\*, tactics.\*, machines.\*, rage.\* | the hero screen's skill rows, the level-up and witch hut choices |
| magic.&lt;town&gt;.spells / .attunement / .mastery | the magic schools' skills, in the same places |
| magic.&lt;town&gt;.png | the school's emblem (the skill group's id), before the school's row in the spell book |
| estates.treasury.png | also the treasury: the Kingdom (K) button and the player's gold on hand |

## War machine icons

Now in game/both/colour/machines/.

Painted war machine icons with transparency (160 × 160), generated for this project by the owner (2026-11-16, replaced 2026-11-24 in a three-quarter view, set 7) as an icon
sheet and cut into one file per machine (prompts in `docs/content/prompts/icon-prompts.md`). Loaded through `EternalWars.Godot.UI.HeroIcons`; a
machine without a file shows its name alone.

| File | Used for |
|---|---|
| ballista.png / catapult.png / healing_tent.png / ammo_cart.png | the hero screen's war machines; the blacksmith, the war machine factory and the hero exchange buttons |

Not drawn yet: `cannon.png`, `glaivethrower.png` (the offensive machines of the towns that field them).

## Spell icons

Now in common/colour/spells/.

Painted spell icons, 128 × 128, square tiles with their painted backdrop (the sheets' glow is part of each picture), generated for this
project by the owner (2026-11-21) from the sheets of [spell-icon-prompts.md](../../../../../../docs/content/prompts/spell-icon-prompts.md),
six spells a school, and cut one cell per file. Loaded through `EternalWars.Godot.UI.SpellIcons`; a spell without a file shows its name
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
| doll.png | the paper doll's figure behind the places, cropped to the figure (sheet 27) |

## Hero stat icons

Now in game/both/alu/hero/ (hero stats and condition), game/both/alu/stack/ (the stack panel).

Painted stat icons, 128 × 128 with transparency, generated for this project by the owner (2026-11-16, replaced by a new sheet 2026-11-21; sheets 2 and 8 regenerated in pale satin aluminium 2026-11-26; sheet 34, the battle stack panel's, 2026-11-26) as an icon sheet and cut into one
file per stat (prompts in `docs/content/prompts/icon-prompts.md`). Loaded through `EternalWars.Godot.UI.HeroIcons`; a missing file shows the
stat's name instead.

| File | Used for |
|---|---|
| attack.png / defense.png / spell_power.png / knowledge.png | the hero screen's stats; attack to knowledge also the training choices; attack and defense also the battle stack panel's |
| mana.png / experience.png | the hero screen's mana and experience; mana also the battle side plate's |
| morale.png (banner) / luck.png (clover) | the hero card's morale and luck badges (sheet 8), the battle stack panel's |
| movement.png (winged boot) / sleep.png (closed eye, crescent moon) | sheet 8 |
| damage.png (spiked mace) / health.png (heart with a cross) / speed.png (horseshoe, speed lines) / initiative.png (pocket watch, lightning) / shots.png (quiver) | the battle stack panel's numbers (sheet 34) |
| native_terrain.png (pine on a hill) | the battle stack panel's native-terrain mark (sheet 34) |

## Heraldry

Now in common/colour/crests/ (crests), game/both/colour/charges/ (charges).

Faction crests and charges, 128 × 128 with transparency, generated for this project by the owner (2026-11-18, all replaced by new sheets 2026-11-21) from the "Heraldry" sheets
of [icon-prompts.md](../../../../../../docs/content/prompts/icon-prompts.md) (sets 23–28) and cut one figure per file. Loaded through
`EternalWars.Godot.UI.Heraldry`, which scales them to the size needed; a missing file leaves the faction's name alone.

| File | What |
|---|---|
| crest_&lt;town&gt;.png | the town type's crest (haven, sylvan, academy, necropolis, inferno, dungeon, stronghold, swamp-bestiary, conflux, dragon-utopia) |
| crest_group_&lt;group&gt;.png | the group's crest (dawn-covenant, ashen-court, unbound, firstborn) |
| charge_&lt;id&gt;.png | the same figure without the shield, flat white on transparency, for one-colour use (banners, map markers) |

Used: the crests before a town's name (town list, town screen, kingdom overview), on the hero screen's title for a roster hero, on the
tavern's hero cards, in the new-game screen's faction column, the leaderboard's faction column and the map editor's faction choices. The
group crests and the charges are not used yet.

## UI icons

Now in common/…, game/…, editor/… by the table in `EternalWars.Godot.Shared.Art.IconPlaces`.

Button icons, 128 × 128 with transparency, generated for this project by the owner (2026-11-05, 2026-11-11, 2026-11-17; the action and battle icons of sets 15–18 and the buttons of sets 19–22 replaced 2026-11-21; sets 30–32 2026-11-24; every one of sets 15–22 and 29–32 redrawn in pale satin aluminium, ADR-312, 2026-11-25; sets 17, 18, 30, 32 and the new 33 regenerated 2026-11-26; sets 35–37 2026-11-29), cut from the
sheets of [icon-prompts.md](../../../../../../docs/content/prompts/icon-prompts.md) (sets 15–22, 29–33, 35–37). Loaded through
`EternalWars.Godot.UI.UiIcons`, which scales them to button size; a missing file leaves the button text-only.

| File | Used for |
|---|---|
| close.png | Close buttons, Delete (saves, map events) |
| confirm.png | OK, Accept, Start, Apply; Start battle and Return to the map in battle |
| hero.png (a hero's bust) | the map's "Hero screen (H)" action button |
| info.png (scroll) | not used |
| arrow_left.png / arrow_right.png | previous / next hero, Back |
| arrow_up.png / arrow_down.png | move a map event or event action up / down |
| plus.png / minus.png | add player; remove player, remove a condition |
| ban.png | the editor's Bans tab; Cancel in the map events form |
| settings.png (cogwheel) | the game menu's Settings tab |
| menu.png (three bars; sheet 33) | the game's Menu (F10) button |
| save.png (closed book) / load.png (open book) | Save and Load in the game menu and the map editor, the "Save and load" tab, the template editor's Save, "Save replay" |
| undo.png / redo.png | the map editor's Undo and Redo |
| zoom_in.png / zoom_out.png, lock.png / unlock.png | not used yet |
| hourglass.png (hourglass on its side; sheet 17) | Wait (W) in battle |
| end_turn.png (upright hourglass) | End turn |
| switch_level.png (cave mouth, up and down arrows) | Switch level (L); the map editor's Level (L) |
| spell_book.png (clasped book with a rune; sheet 33) | the map's "Spell book (C)" action button; the spell book's button beside the battle's side plate; the town's "Spell book (owned)" |
| spells.png (open) | the hero screen's spell list; in battle, a spell mark without an icon of its own |
| quests.png (tied scroll with a seal; sheet 33) | Quests (Q) |
| puzzle_map.png (map piece with a jigsaw tab; sheet 33) | Puzzle map (P) |
| dig.png (shovel in a mound; sheet 33) | Dig (G) |
| kingdom.png (crown; sheet 33) | Kingdom (K) |
| marketplace.png (balance scales, a coin in one pan; sheet 33) | Marketplace |
| thieves_guild.png (hooded mask, daggers) | Thieves' guild (town, tavern) |
| defend.png (round shield with a spark; sheet 17) | Defend (D) in battle |
| warcry.png (war horn; sheet 17) | the warcry buttons in battle |
| retreat.png (tattered flag on a broken spear; sheet 18) | Retreat (R) |
| surrender.png (sword offered on open hands) | Surrender |
| quick_combat.png (crossed swords, lightning) | Quick combat (Q) |
| auto_combat.png (crossed swords, cogwheel) | Auto combat (the offer before a battle) |
| move.png (double chevron; sheet 33) | Move in the action grid |
| cast.png (book over a hand; sheet 17) | the battle action grid's "The stack's own spell" while the spell has no icon of its own |
| next_hero.png (helmet, arrow), melee.png (sword with a slash), shoot.png (arrow in flight) | not used yet |
| difficulty_easy.png (pawn), difficulty_normal.png (knight), difficulty_hard.png (bishop), difficulty_expert.png (rook), difficulty_master.png (queen) | the difficulty levels (ADR-225): the new-game screen's difficulty row, the victory screen, the leaderboard; cut from sheet 29, the sheet's spare unused |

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
| town_can_build.png (mason's hammer on a stone), town_fully_built.png (keep with a laurel wreath on its gate) | the town list's mark after each town: the hammer lit while the town can build today, dimmed once it has; the keep when nothing is left to build; sheet 30 |
| level_surface.png (hill under a sun), level_underground.png (cave with a crystal) | the Switch level (L) button, showing the level it goes to; sheet 30 |
| pause.png, next_turn.png, next_day.png, skip_to_result.png (triangle to a flag), take_over.png (gauntlet gripping a pole) | the replay bar: Play/Pause (play.png while paused), Next turn, Next day, Skip to the result, Play from here; sheet 31, the spare gauntlet unused |
| route_attack.png (crossed swords), route_visit.png (open hand), route_pick_up.png (hand reaching for a coin), route_enter_town.png (town gate), route_meet_hero.png (handshake) | the mark over a route's end: what the hero does there; sheet 32, the spare pick-up unused |
| split.png, split_one.png, spread.png, singles.png, gather.png (piles of counters) | the action strip's Split, One, Spread, Singles and Gather (town, hero and exchange screens); sheet 35, the spare gather unused |
| send.png, send_all.png, swap.png, dismiss.png, dismiss_hero.png (a struck-through helm) | the strip's Send, Send all and Dismiss; the exchange spine's swaps and the town screen's Swap; Dismiss hero; sheet 36 |
| give_all.png (three piles over an arrow) | not used yet: the spine's give buttons keep the arrows, which show the way; sheet 36 |
| sort.png, take_off_all.png, join.png, take_apart.png, level_up_open.png (a star under a chevron) | the backpack's Sort, Take off all, a relic's Join and Take apart, the portrait card's Open (a waiting level-up); sheet 37, the spare join unused |

The resource icons are in `../resources/` (see its CREDITS.md).
