# Compact game UI review · 20 December 2026

The numbers match the visual review of the player-facing game. The [screen decisions from 14 December](game-ui-review-2026-12-14.md#screen-proposals)
still apply. Each new proposal below has its own decision.

## Accepted improvements

| Area | Decision | Delivery |
|---|---|---|
| End turn | Square, caption-free tile with a larger hourglass and seven day markers closer to the edges. | Implemented · [Adventure HUD](../design/presentation.md#camera-and-ui) |
| UI reviews | Prefer recognisable images and compact controls. Check the status bar before recommending captions. Keep information needed for reading and comparison. | Implemented in review guidance · [ADR-691](../../memory-bank/decisions/presentation.md#adr-691-compact-controls-in-ui-reviews-2026-12-20) |
| Nearby titles | Show a title, action name or shortcut once in a group. In particular, remove the repeated command from the Quick combat and Split descriptions. | Implemented · [Compact controls](../design/presentation.md#compact-controls) |
| 01 · Battle controls | Use an exit arrow for Retreat, a white flag with a coin for Surrender and a small upright hourglass for Wait. Retain the Defend shield. Check recognition of the Quick combat swords before deciding on replacement art. | Implemented · [Battle screen](../design/presentation.md#battle-screen) |
| 02 · Town recruitment | Keep one pennant for Recruitment. Give Recruit all layered pennants and a plus. Make Upgrade all and Recruit all the same size as the service buttons. Keep the purchase plan and total in the confirmation. | Implemented · [Town screen](../design/presentation.md#town-screen) |
| 04 · Army controls | Share the same stack symbols and order in hero, exchange and town. Reuse the two-column town grid where space is narrow. Leave room between groups without enclosing each row in another border. Use distinct stack and portrait silhouettes for dismissal and identify the loss in each confirmation. | Implemented · [Compact controls](../design/presentation.md#compact-controls) |
| 05 · Exclusive choices | Use pressed and raised icon buttons in place of radio buttons. Keep the chosen formation pressed during preview. Narrow the grid and share the army frame. | Implemented · [ADR-692](../../memory-bank/decisions/presentation.md#adr-692-pressed-icons-for-exclusive-game-choices-2026-12-20) |
| Selection and highlights | Use the known player's assigned colour and a common fallback when unknown. Unify rim thickness and glow intensity across the UI. | Implemented · [Compact controls](../design/presentation.md#compact-controls) |
| 06 · Marketplace | Keep stocks on the pictures and the quote, quantity, post-trade balances and Trade action in the centre. Give the resource name and side in the status bar. | Implemented · [Town screen](../design/presentation.md#town-screen) |
| 07 · Exchange | Separate transfers from swaps. Keep both names, direction, selection and predicted results visible. Identify the destination once and keep Transfer All explicit. | Implemented · [Hero and exchange](../design/presentation.md#hero-and-exchange-screens) |
| 08 · Quests | Use an open document with a seal. Keep the existing crown, shovel and End turn. | Implemented · [Adventure HUD](../design/presentation.md#camera-and-ui) |
| 09 · Replay | Group playback with speed. Use a pennant for Next turn, sunrise for Next day and a branch for Play from here. Keep the explicit label and the explanation that the new game preserves the replay, including for keyboard and controller users. | Implemented · [Replay controls](../design/presentation.md#camera-and-ui) |
| 10 · Save menu | Give Delete a bin and Resume a play arrow. Keep Delete named and confirmed. | Implemented |
| 10 · Record browser | Show clipped values and compatibility warnings on demand. Avoid repeating a complete row. Keep the full record details in confirmations. | Implemented |
| 11 · Decisions | Show each outcome in a selectable row with its effect. Keep the selection pressed and confirm separately. | Implemented |
| 12 · Reports | Fit the panel to short tables and scroll longer ones. Combine common date and source only when identical. Preserve units, sorting, detailed columns and fog of war. | Implemented |
| 13 · Hall | Replace initials with distinct building silhouettes. Keep names, level, state, costs and prerequisites. | Implemented · 27 building symbols and dwelling portraits |
| 14 · War machines | Keep restrictions such as Siege only visible. Use dashed missing slots, retaining Missing if they resemble disabled controls. Give name and availability in the status bar and keep names in inspection views. | Implemented |
| Text to retain | Keep hero, remaining movement and both explicit actions in End turn confirmation, plus spell descriptions, recruitment costs, campaign objectives, setup labels and report headings. | Accepted reference · [Compact controls](../design/presentation.md#compact-controls) |

## Exchange verification

The clipped header repeated the status instruction. The game now gives it once in the status bar, outlines
the receiving backpack and brightens the hovered slot. The 720p check sent a worn item, undid the transfer
and selected an item on the opposite side. A split of ten Footmen left five per hero. The 900p swap preview
and Shift-drag checks passed when scripted pointer events stopped moving the desktop cursor.

## Move reference

The boot was rejected. The [Heroes II tutorial](https://manualzilla.com/doc/5751894/i-pmn-490-001---handbookhmm.ru)
and the [Heroes III command diagram](https://steamcdn-a.akamaihd.net/steam/apps/297000/manuals/Heroes_of_Might_and_Magic_III_HDEdition_OnlineManual_EN.pdf#page=11)
use a horse for Move. The revised study shows a galloping horse in profile with a bronze saddlecloth.
Check it against the hero selector and replay buttons at play size.

## Icon finishes

The [owner's colour choice](../../memory-bank/decisions/presentation.md#adr-700-shared-beige-and-command-icon-finishes-2026-12-20)
is `#E0B060` for accents, titles and selection rims without a known player. Compare the same action and
building silhouettes in the two metal finishes under **Graphics → Icons**.

| Finish | Main surface | Small details |
|---|---|---|
| Aluminium | Satin aluminium grey | Beige |
| Beige | Beige | Satin aluminium grey |

![Command silhouettes in both finishes](game-ui-review-2026-12-20/icon-finishes.svg)

The sand in Wait, the quest seal and the coin in Surrender keep their positions in both sets.
The flag stays white. The original pressed-metal paintings use their brightest relief for the smaller accent.

The [current setting](../design/presentation.md#camera-and-ui) also preserves existing Coloured preferences.
Fixed artwork such as unit portraits and resource pictures retains its identifying colours. Cursors have
their own setting. Compare `game-town-shell` and `game-beige-icons` to see the Hall in each finish.

## Setup fix

**03 · New game and the category dropdown.** Fixed and verified. All maps has an explicit ID and starts
with the only tick. The player rows expand into the available space. The form can scroll while Details
and Start remain above the status bar. Checked random maps, arenas and tournaments at 1280 × 720 and
1920 × 1080. The browser check switches to Arenas and back. The 720p check enables the timer with
Details open and clicks Start to enter the game. See the [scenario browser](../design/random-maps.md#new-game-scenario-browser).

## Awaiting a decision

| Finding | Proposed change |
|---|---|
| 08 · Move and map level | Test the [horse study](#move-reference) for Move and layered terrain for the map level. Keep the current level visible. |
