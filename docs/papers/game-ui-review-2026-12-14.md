# Game UI review and proposals · 14 December 2026

Scope covers the player-facing Game screens. The editor, development overlays, cheats and Harness2D are separate. The three visual directions and seven shared rules are accepted (ADR-575, ADR-576). The table below tracks individual screen approvals. See the [compact UI review](game-ui-review-2026-12-20.md) for individual control decisions and the [roadmap](../../memory-bank/roadmap.md) for delivery.

## What to keep

The illustrated menu backdrop, gold headings, warm spellbook pages, creature illustrations and framed portraits give the game its identity. The recruitment window places the creature, its abilities and the action in one place. The spellbook is immediately recognizable even at low resolution. Keep those strengths.

## Accepted visual directions

1. **Dark court — recommended.** Use charcoal panels, a thin brass border and warm ivory text. Reserve brighter gold for the selected item or primary action. Use one illustrated area for the current subject. Best fit for the existing portraits and gothic landscape. Keep ornament off small controls.
2. **Illuminated Manuscript.** Use worn parchment for information, quests, campaign text and books. Use ink labels and wax seals. Attractive for reading, but large light sheets over the dark map can distract during frequent exchanges.
3. **Compact Command.** Use flat dark slates, stronger separators and dense aligned tables with keyboard hints. Suits extended sessions and smaller displays. Risk of losing character if applied to menus, campaign stories or the spellbook.

Use Dark Court throughout, manuscript pages for narrative and magic, and compact rows inside tables. A separate density setting remains an open proposal.

## Accepted shared rules

- **Window sizes.** Short questions fit their text. Standard services size to content with a maximum width. Two-party transactions use two columns. Reserve full screens for complex work such as equipment and town management. Scroll only the body. Keep title, close and actions visible.
- **Navigation.** In dialog footers keep Back or Cancel on the left and one explicit primary action on the right. Escape dismisses one layer. Restore focus, selection and scroll on return. A close icon cannot discard an unconfirmed transaction silently. Use the same controller hints and focus outline across screens.
- **Readability.** Start at 16 px body text and 14 px secondary text at 1080p, with 22–26 px titles. Test against the current UI scale. Aim for 4.5:1 text contrast and 36–40 px click targets. Use a display serif for titles and a readable face for names, values and explanations. Give text a solid backing over scenery.
- **Interaction.** Follow [Compact controls](../design/presentation.md#compact-controls). Check icon recognition at play size and verify names and shortcuts in the status bar on hover or focus. Distinguish selected, focused, unaffordable, locked and unavailable states by shape or symbol as well as color. Explain disabled actions with the exact missing requirement.
- **Economy.** Keep resource order, symbols, alignment and cost colors fixed. Show current → remaining totals before committing. Reuse quantity, Half, Max, increment and confirm controls for recruitment, transfers and trades.
- **Information.** Standardize hero identity, creature stack, artifact, spell and building cards. Use the same terms, stat order, modifiers and comparison signs in tooltips and detail windows. Keep tooltips clear of the target and usable with keyboard or controller. Never reveal hidden opponents or fogged map details.
- **Responsive layout.** Keep controls compact at every width. At narrow widths move secondary details into selectable tabs and preserve the information needed for comparisons. Respect mirrored HUDs, left-handed layouts, pseudolocalization and user scaling. Preserve the battlefield or selected destination while panels are open.

## Screen proposals

R means a representative frame was inspected. S means the recommendation comes from screen definitions or a related flow. Not every branch of an R screen was exercised.

| Screen or flow | Evidence | Decision | Proposed change |
|---|---|---|---|
| Main menu | R | **Accepted** / ADR-577 | Make Continue prominent when a valid save exists. Group New, Load and Multiplayer above secondary activities. Keep Quit separate and retain direct access to replays and records. |
| New game and scenario browser | R | **Accepted** | Use one map list with search and filter, a center preview and a right summary with size, objectives, players and special rules. Keep Start visible and explain invalid setup. |
| Random map and player setup | R | **Accepted** | Give each player a labeled row with color, control, faction, hero, team and bonus. Separate generation settings from player assignment. Put seed and advanced rules behind Details. Preserve settings after a failed roll. |
| Arena and tournament setup | R | **Accepted** | Share the player rows. Preview match length, win condition and allowed choices beside them. Group tournament-only restrictions separately. |
| Campaign, prologue and story choices | R | **Accepted** | Use an illustrated chapter header, objective summary, carried heroes and rewards. Distinguish Resume from Restart. Give long story text readable line lengths. |
| Multiplayer browser, LAN lobby, chat and pause | S | **Accepted** | Put connection status, host, seats and readiness together. Give the local seat a persistent marker. Show who is waiting and why. Preserve chat while joining. Keep Leave away from Ready. |
| Load, save and replay selection | R | **Accepted** | Replace the tall sparse file list with compact rows showing map, player, day, time and compatibility. Preview the selected entry. Confirm overwrite and deletion by name. |
| Replay controls and takeover | R | **Accepted** | Use a single scrub bar with day markers, play speed, previous and next event. Separate takeover from transport and explain the new branch. |
| Leaderboard, records, victory and defeat | R | **Accepted** | Lead with result, player and decisive metric. Put graphs, turns and statistics below. Use distinct line markers and player names. Offer replay, next scenario or return as appropriate. |
| Adventure HUD | R | **Accepted with revisions** | Keep the map central. Group hero portrait, movement, mana and army. Group minimap navigation controls. Keep the status bar for labels, short tooltips and the calendar. Place remaining actions and the End Turn hourglass beside the date. Remove the permanent shortcut sentences. |
| Hero and town lists, resource bar, turn timer | R | **Accepted with revisions** | Preserve the existing structure of the hero and town lists. Show income on resource focus. Keep the turn timer legible without covering selected units. |
| Route preview, turn start, handover and end-turn prompt | R | **Accepted** | Show travel days and movement remaining near the destination. List heroes with unused movement and jump directly to them. Conceal map and resource information during handover. |
| Hero details, equipment, skills and backpack | R | **Accepted** | Give name, level, class, attributes and current bars one hierarchy. Visually connect slots to the figure. Add an item comparison pane and inventory search. Keep army actions close to the selected stack. |
| Hero exchange and garrison transfer | R | **Accepted** | Keep mirrored inventories. Replace the column of similar arrows with a labeled direction and the selected item or stack. Preview both results. Keep transfer-all, split, undo and done distinct. Preserve drag and modifier shortcuts. |
| Hero formation, skills, war machines and dismissal | S | **Accepted** | Show a formation preview beside the army. Put skill names and levels on focus. Surface war machine availability beside gear. Separate Dismiss from inventory actions and name the hero and losses in confirmation. |
| Spellbook and spell details | R | **Accepted** | Keep the book. Separate school and tier filters, mark unavailable spells and show costs and reasons. Use the free page or an anchored card for details instead of covering both pages with a dark window. |
| Kingdom, intelligence and thieves’ guild | R/S | **Accepted** | Use sortable tables with row names, units, totals and visible column headers. Separate unknown values from zero. Give scouting reports a source and last-seen day where available. |
| Quest log, adventure intelligence and puzzle map | R/S | **Accepted** | Show active, completed and failed groups. Pair a selected objective with requirements, reward and a safe map jump. Show obelisk progress without revealing the solution. |
| Decisions, pickups, site visits and notices | R | **Accepted** | Reuse an illustrated card with one clear question and labeled consequences. Distinguish passive notifications from mandatory choices. Keep consequences visible before accepting. |
| Town view, town switching and loading | R | **Partially declined** | Show the town name while loading. Leave the town view and switching behavior unchanged. |
| Hall, build tree and upgrades | R | **Accepted** | Keep prerequisites visible when selecting a building. Show a short path to unlock it, cost, shortfall and effect in a side panel. Distinguish built, available, blocked and already built today. |
| Fort, defenses and unique buildings | R/S | **Accepted** | Replace the nearly empty wide slab with a fitted level comparison showing current and next benefits and an upgrade action. Use icons for walls, towers and growth. |
| Mage guild and tavern | R | **Accepted with revisions** | Use a compact spell shelf in the Mage Guild and explain why each locked tier is unavailable. Leave the tavern unchanged. |
| Marketplace and gifts | R | **Accepted** | Use Give → Receive with equal resource pickers (128 × 128 icons in two rows of three on each side), a central rate, amount and live before/after balances. Show recipient above gift controls. Collapse unused width. |
| Recruitment, external dwellings and caravans | R/S | **Accepted** | Preserve the recruitment illustration. Reuse its stack and quantity controls. Show available stock, next growth, destination, arrival time and total cost before hiring or dispatching. |
| Blacksmith, governor and undead transformer | S | **Accepted** | Show owned machines and prices consistently. Compare incumbent and candidate benefits before appointing. For transformation, preview input and output stacks, retain their owner labels and require confirmation for an irreversible conversion. |
| Town armies, splits and artifact services | R/S | **Accepted** | Put source and destination counts beside the slider. Preview last-stack constraints. Compare artifact effects before committing a purchase or sacrifice. |
| Battle deployment, field and siege | R | **Accepted** | Keep initiative, active stack and action group stable. Make reachable cells lighter so terrain remains readable. Distinguish attack, move, retaliation, gate and blocked cells with outlines and symbols. |
| Battle stack details, spells and combat controls | R/S | **Partially declined** | Only separate Retreat and Surrender from routine combat actions. Leave target previews, spellbook integration and Wait and Defend labels unchanged. |
| Auto-combat, battle report and combat settings | R/S | **Accepted** | Show both armies’ losses in aligned rows, rewards and next action. Clarify when control can be resumed. Separate battle speed and animations from strategic settings. |
| Game menu, preferences, sound and layout | R | **Accepted** | Replace the narrow, long form with category navigation and readable rows. Preview scale, mirroring and atmospheric effects. Keep Apply, Reset category and Resume stable. |
| Campaign rewards, level-up and encounter decisions | S | **Accepted** | Place the affected hero, actual stat changes and remaining choices together. Keep mutually exclusive options equally prominent until one is selected. Explain any permanent loss before confirmation. |
| Tooltips, context menus and information windows | R | **Accepted with revisions** | Show short tooltips in the status bar. Anchor larger information windows beside the control. Use one consistent inspection gesture and offer a way to keep details open. |

## Recommended order and acceptance

1. Prototype the common window, type scale, button states and tooltip behavior on Marketplace, Exchange and Settings. Compare at the same resolution before changing other screens.
2. Apply the chosen style to setup, the adventure HUD, hero and town management. Check the sequence New game → move → exchange → recruit → build → End turn.
3. Apply it to combat, reports, books, multiplayer and remaining dialogs. Test keyboard-only, controller, mouse, mirrored HUD, a long translation and 1280 × 720 through 2560 × 1440 at supported scales. Verify no hidden confirmation, no overlapping cost, no clipped primary action and no lost focus after closing a child screen.

The visual evidence is in the local setup, HUD, town and combat contact sheets generated from the Godot smoke frames. These are review artifacts outside source control.
