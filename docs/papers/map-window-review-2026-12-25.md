# Windows over the adventure map

**25 December 2026.** Which simple actions on the map still open a window, and which of those windows could go.
The owner chose 4 and 10, which are lines on the status bar now
([ADR-762](../../memory-bank/decisions/presentation-interface.md#adr-762-a-lookouts-view-and-a-towns-gift-are-lines-on-the-status-bar-owner-2026-12-26)).
The other windows stay. The [current rules](../design/presentation/camera-and-ui.md#camera-and-ui) list both kinds.

## Already without a window

These are a line on the status bar once the hero is there (ADR-754), and the hero can walk on at once:

- a resource pile, a campfire, supply crates and any other loot without an artifact
- what a windmill, a water wheel or a similar site gives
- a mine flagged
- a site with nothing left

## Could become a status line

**Done: 4 and 10.** The rest of this section is the review as it was written.

Nothing is asked in any of these. Apart from a refusal (9), each window names one thing that the map or another screen shows as well.

| # | Action | The window says | Where else it shows |
|---|---|---|---|
| 1 | Pick up an artifact | Its name | The hero's backpack |
| 2 | Open a chest or search a wagon, a corpse or a tomb that holds an artifact | The resources and the artifact | The resource bar and the backpack |
| 3 | Meet an artifact on the map with a full backpack | "Orrin has no room for …" | The artifact stays on the map |
| 4 | Look out from an observatory, through a Magi's window or from the Crypt | "… reveals the surrounding area" | The map |
| 5 | Drink from a well or another mana site | "Mana 30/30" | The hero's mana bar |
| 6 | Visit a site that helps for a day, a week or the next battle | Morale, luck or movement gained | The hero screen and the movement bar |
| 7 | Visit an obelisk | Obelisks visited and pieces revealed | The puzzle map (P) |
| 8 | Dig and find nothing | "Nothing here but earth and stones" | The hole on the map |
| 9 | Be turned away by a site | The reason: not enough gold, no spell book, no key, level too low | Nowhere, so the line should stay until the next order |
| 10 | Enter an own town with a unique building | What the building gives the hero | The hero screen |

The lookouts (4) opened more windows than a visit needs. They opened one on every visit, also when nothing new came into sight, and a Magi's
window opened one for each Eye of its colour, all with the same words.

## Keep, but worth a look

| Action | The window says | Why it could stay |
|---|---|---|
| Find an artifact in a chest, a wagon or a tomb with a full backpack | "Orrin has no room for …" | The artifact is lost for good, and nothing else says so |
| Get a key from a keymaster's tent | "Orrin receives the blue key" | No screen lists the keys a player has, so this is the only sign of it |
| Learn a spell at a shrine | The spell | The hero keeps it for good |
| Gain a primary stat or experience at a site | The gain | The hero keeps it for good |
| Win a creature bank | The resources and the artifact | It follows the battle's result window, which could carry the reward instead |
| Ask the astrologer | Next week's event | The answer is what the player came for |
| Start a week with an event | The event | It changes growth for everybody |

## Screens of their own

The player goes to these places to use them, so their screens stay: a creature dwelling, the marketplace, an own town, the Hill Fort, the War
Machine Factory, the artifact merchant, the refugee camp, the sacrificial altar, a tavern, an own garrison, a university or war academy and the
Den of Thieves. One is worth a look: a dwelling opens its screen even when it has nobody to hire.

## Keep

- **The text is the content**: a sign, a message or dialogue by the map's author, the prologue's hints (they can be turned off).
- **Rare news**: a freed hero, the Grail found or raised, a quest completed or lost, a player defeated, a tournament's last day.
- **What a box or a riddle held**: Pandora's Box and the sphinx, after the player's own answer.
- **A choice**: treasure chest, training site, tree of knowledge, deposit, cartographer, sphinx, Pandora's Box, witch hut, town gate,
  guards that join or flee, a new level's skill, creatures without room, two heroes meeting.
