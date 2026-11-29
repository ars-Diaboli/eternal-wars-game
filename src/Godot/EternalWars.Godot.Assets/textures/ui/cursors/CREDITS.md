# Cursors

Mouse cursors, 64 × 64 with transparency (shown at 43 × 43; the pointer, busy and blocked ones at 32 × 32), in two looks (ADR-421):
`colour/`, painted in their own colours, and `alu/`, pale satin aluminium (ADR-312). Both generated for this project by the owner
(2026-11-29) from the paired sheets CUR-1 … CUR-14 of [cursor-prompts.md](../../../../../../docs/content/prompts/cursor-prompts.md)
(ADR-423), each sheet holding two cursors in both looks, and cut one per file. Loaded by `EternalWars.Godot.UI.GameCursors` with the
hotspots from its `Definition` table, the Cursors setting choosing the folder (the other look stands in for a missing file); each image is
placed so its pointing part is on that hotspot (the arrow's, bow's and wand's tip in the top left corner, the hooves, boot and shovel at
7/8 down, the swords' points one eighth in from the edges they point at, the others centred). A missing file in both looks leaves the
system cursor in its place.

| File | Shown |
|---|---|
| cursor_ui_pointer.png (arrow) | over menus, screens, panels and controls; on the map with nothing to do |
| cursor_ui_busy.png (hourglass) | while the computer plays or a game loads |
| cursor_ui_blocked.png (barred ring) | where a click can do nothing on the map or the battlefield |
| cursor_adv_move.png (galloping horse) | a tile the hero can reach |
| cursor_adv_visit.png (rearing horse) | an object the hero can visit |
| cursor_adv_attack.png (horse head, crossed swords) | an enemy hero, town or guarded tile |
| cursor_adv_exchange.png (two horse heads, arrow) | an own hero the chosen one can reach |
| cursor_adv_enter-town.png (horse at a gate) | an own town the chosen hero can reach |
| cursor_adv_spell.png (swirl round a star) | an adventure spell's target |
| cursor_adv_select-hero.png (helmet) | an own hero to select |
| cursor_adv_select-town.png (keep) | an own town to select |
| cursor_adv_dig.png (shovel) | the tile under the hero when digging is offered |
| cursor_bat_melee_from-n/ne/e/se/s/sw/w/nw.png (sword) | an enemy to strike, from the side the file names |
| cursor_bat_shoot.png (bow and arrow) | an enemy to shoot |
| cursor_bat_shoot-weak.png (arrow without the bow) | a shot that deals half or less (range, walls, obstacles) |
| cursor_bat_spell.png (wand) | a battle spell's single target |
| cursor_bat_spell-area.png (target ring) | a battle spell's area |
| cursor_bat_siege.png (boulder and wall) | a fortification the controlled siege engine can fire at |
| cursor_bat_walk.png (armoured boot) | a hex a walking stack can reach |
| cursor_bat_fly.png (wing) | a hex a flying stack can reach |
| cursor_bat_teleport.png (glowing ring of sparks) | a hex a teleporting stack can reach |
