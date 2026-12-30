# Controls and navigation

[Guide index](../presentation.md)

## Compact controls

Keep the interface compact (ADR-204, ADR-691). Prefer a single recognisable icon or image for a button, control
or visual label. Show the control name and any shortcut in the status bar on hover or focus, with a short explanation
where the name and the picture leave something open.
Keep the name available to assistive technology and scripted input. The map editor uses tooltips where it has no status bar.

- **Check recognition at play size.** Look at the control alongside its neighbours before hovering. Give each action
  a distinct silhouette and consistent meaning. If two icons look alike, improve the artwork, contrast, scale or spacing
  first. Keep click targets easy to hit. An absent caption alone is no reason to add text.
- **Keep useful information visible.** A creature portrait can carry its stack count and a resource icon its amount.
  Leave off captions that only name the picture. Detail pages, reports and other views designed for reading or
  comparison can use persistent names, column headings, units and explanations. Judge each part by its purpose.
  A report can have labelled columns and a compact toolbar.
- **Show one choice as pressed** (ADR-692). In the game, use a group of icon buttons for mutually exclusive
  controls. Keep the active button inset with a distinct rim while the other buttons stay raised. Hover and focus
  can preview another choice without changing the selection. Do not use radio buttons. Keep independent on/off
  settings as checkboxes and mark only the selected entry in a dropdown list.
- **Use a consistent selection highlight** (ADR-697, ADR-700). Use the player's assigned colour when the player is
  known. Otherwise use the same beige (`#E0B060`, `UiTheme.Accent`) as the titles, headings and small icon details.
  Keep the high-contrast palette available. Give selections and highlights the same rim thickness
  and glow intensity at the same UI scale across buttons, slots, lists and panels. Keep the saved choice inset
  when the pointer or focus moves. Preserve independent warning, ownership and availability cues. Check all
  player colours, the fallback and high contrast on both light and dark artwork.
- **Say it once** (ADR-694). Avoid repeating a title in adjacent headings, panels or controls. When a status
  bar already shows the command name and shortcut, start the neighbouring description with the effect or the
  reason it is unavailable. For example, pair “Quick combat [Q]” with “Finishes the battle immediately.
  You cannot resume manual control.” Keep warnings, prices and other consequences intact.
- **Add only what the screen does not show** (ADR-757). Leave out of a tooltip the number inside a bar, the caption
  on the button and the state that a tile already names. Do not explain a click. Name a gesture on the button that does
  the same, not on every item it works on. For a setting, tell the consequence instead of repeating the label. Let a name
  stand alone when nothing is left to add. Keep what a number is made of, limits and the reason for a refusal. Longer
  descriptions belong in the information window.
- **Separate groups with space** (ADR-696). Leave a clear gap between neighbouring edges. Avoid double borders,
  frames around rows of bevelled buttons and dividers pressed against controls. Reuse the town's two-column
  grid in narrow panels. Keep the same reading order, button size and status hints as a single row.
- **Show what the action affects** (ADR-696). A similar verb can have very different consequences. Use
  distinct silhouettes for the targets. Dismiss stack shows a stack with a removal mark and Dismiss hero
  shows a portrait with that mark. Before committing, identify the creature type and count or the named hero
  and affected belongings. Check the two actions side by side at play size, including disabled states.
- **Share army controls** (ADR-696). Across hero, exchange and town, show Split as a fork, One as a stack
  sending out a single unit marked “1”, Spread as equal columns, Singles as one unit in each of several slots
  and Gather as inward arrows. Retain the actual army count. Space the final action (Dismiss stack or Send kind)
  apart from the shared commands. Check One and Singles at the smallest town size before removing captions.
- **Check the exception.** Before proposing a permanent label, identify what the player needs to read while acting or
  comparing and why the status bar cannot serve that need. Keep explicit choices and consequences clear. For example,
  the End turn hourglass stands alone, while its confirmation names the affected heroes, shows their remaining
  movement and offers “Cancel” and “End the turn”. Keep spell descriptions, recruitment costs, campaign objectives,
  setup field labels and report headings visible where players need them (ADR-699).

## Moving a hero
ADR-761. The first click on a tile shows the route, the second sends the hero (as do Move and Space). The hero then walks step by step, and
the player can give the next order at any time. Hovering anywhere on an interactable object's footprint outlines its entrance
tile and shows the entrance cursor and travel time. Both clicks can land on any part of that footprint and use the same entrance.

- **A map click or Escape** stops the hero and keeps the remaining route. Resume with Space, Move or another click on the destination (ADR-770, ADR-771).
- **An arrow or numpad key** ends the route. Each press is one more step; a held key keeps the hero walking until it is let go.
- **Another hero** can be ordered meanwhile and sets off once the first has arrived.
- **End turn** waits until every hero has arrived and says so on the status bar. A new order or a window that opens on the way takes it back.
- **A window over the map** (a card, a screen, the spell book, the game menu, the LAN pause) lets the hero finish its step and wait. It walks on
  when the window closes, unless its turn has ended. A question or a battle that the hero's own step brings ends its route.

At instant speed a hero makes its whole route at once.

## Speed settings
ADR-088, ADR-090, ADR-095. Player settings (`settings.json` in the user data folder, not in saves; they change nothing in the game) for own
heroes (every human player's) and computer heroes (with "don't show") under F10 → Settings, and battle animations under F10 → Battle
and in the battlefield's combat settings window (ADR-684). Speeds are slow (half), normal, fast
(double), instant. Heroes walk eased (ADR-485): they set off and slow to a stop at the route's ends, step on without a pause between
tiles, lean into the walk and turn smoothly towards each next tile. A computer turn plays back hero by hero where the player can see, the camera following.
The next turn waits for it.

The [mount](art-direction.md#mounted-heroes) completes a stride every two metres of horizontal
ground travel (ADR-855). Sample the distance the hero has covered after easing, including diagonal
steps. Carry the stride through turns and [zoom changes](../../technical/geometry.md#mounted-heroes).
Rest the mount when stopped, in flight or teleporting.
