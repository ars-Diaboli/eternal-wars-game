# Information windows

[Guide index](../presentation.md)

## Spell book
ADR-493, ADR-675. The adventure map, the hero screen and the battle open the same book; the mage guild keeps its own screen.
- **The book**: a tooled oxblood leather cover with brass corners, open on two parchment pages, scaled to fit the screen. The left page has
  six spells in two columns: a picture in a gilded frame (its school's emblem on its colour while it has none), its plain name in ink, and a
  line under it with level, rank II or III and mana cost. An unavailable spell is dimmed and marked in red; its full reason appears on the
  right page. Hover, focus or right-click a spell to inspect it there; the bounded page scrolls long notes and effect details without covering
  either page. A left click still casts or arms an available spell; unavailable spells only select their explanation.
- **Rank**: ranks II and III show as a numeral on a gilded badge at the picture's lower right corner, in its line and in its tooltip,
  never in the name.
- **Filters**: category tabs across the top (All, World map, Offensive, Buffs, Debuffs, Summoning; the battle's book has no World map), the
  eight school and warcry bookmarks on the right, and an independent tier picker at the foot of the book. Each filter resets the visible
  page and its inspected spell without changing the others.
- **Categories**: what a spell is for comes
  from its effect: hurting (damage, a slaying, a zone that burns), helping own stacks (buffs, healing, reviving, moving, lifting the
  enemy's spells off them, a sacrifice for mana), hampering the enemy (curses, lifting its spells, a zone that only blocks or darkens) or
  bringing creatures (summons, copies, raising the dead). Rally is a buff, Intimidate and Terror debuffs.
- **Bookmarks** (right edge): eight silk ribbons, always in the same places: every spell, Light, Nature, Arcana, Death, Chaos, Shadow,
  Warcries. One with nothing under the open category is faded. The left page shows the open bookmark's lines under the selected filters; the book opens at
  every spell (a hero of Primal Fury at its warcries). The Ledger of Ages and Eavesdrop read again for the week stand beside their spells.
- **Turning and closing**: the lifted page corners, the arrow keys, Page Up and Down and the mouse wheel turn the pages, which fade across.
  The mana there is now is on a small brass plaque at the foot, by a crystal (outside battle its tooltip adds the most mana). The wax seal, Escape, C or a click beside the book closes it.
- **Art**: the painted pieces of [spellbook-prompts.md](../../content/prompts/spellbook-prompts.md); each missing one is drawn in code.

## Kingdom and scouting reports
Fit short reports to their rows, including Kingdom, Caravan and intelligence tables (ADR-699). Cap the height
at the available space and scroll longer reports. Move a shared date or source to the heading only when it
applies to every row. Preserve detailed columns, units and sorting. Distinguish similar entries by subject
only when the player knows that subject.

ADR-678. The kingdom overview, the Thieves' Guild and the adventure intelligence panel use the same scrollable table with visible, clickable
column headings. Clicking a heading sorts by text or number; clicking it again reverses the order. The kingdom names each income source and
detail, labels amounts as daily income or provider stock, and shows all six resources with zeroes explicit. Daily and stored totals remain at the
bottom, outside sorting. A source or total still opens its information sheet on a right click.

The Thieves' Guild names each category and its unit and keeps one player per column. It shows ranks and the existing best-hero or best-creature
names, not the underlying resource or army balances. A tavern still limits rows by the player's tavern count; the Den shows all rows, and a
tournament keeps the guild closed.

Intelligence tables name each fact and unit and include its source and report day when supplied. They show only data supplied by the spell or
Scouting report: hidden stack counts stay as ranges, range totals remain ranges, and fields not shown by Scouting stay Unknown rather than
becoming zero. A known empty count is shown as zero. Report dates are not historical per-object sighting dates; if a Scouting snapshot has no
date, show Unknown rather than the current day. A map button on an explored report location centres the reported tile on its
level. Town reports use the remembered entrance. Jumps never track a moving target or reveal fog (ADR-687).

## Information windows
ADR-118, ADR-154, ADR-178, ADR-190. A right click opens the window of what is under the pointer: on the map a hero, a stack, a town, an object or the ground;
in battle a stack; on the screens a stack, a skill, a spell, an artifact or a building; in the kingdom overview a row (what it pays,
then its town, mine, provider or hero) or the totals; in the tavern a hero for hire; on a decision prompt what it is about (the object
visited and what it offers, the stack, the hero) and each skill, town or stack to choose. It shows only what the player may know (Scouting,
ADR-125; objects under the fog as last seen).

Right-click a control to inspect beside it. World picks use the pointer. The window switches sides at the edge,
keeps the source visible when space allows and scrolls long details. The Menu key or controller X opens actions
for a focused stack or artifact. Information and controller Y use the same sheet (ADR-685).

Hold the right button to read until release. A quick click leaves details open until an outside click or key.
**Keep open** pins the snapshot while other controls remain usable. Right-click another item to replace it.
Escape, the close button or Y dismisses it. A hidden source or a change of viewer also closes the sheet. On a
touch screen (ADR-190) a finger held still for half a second opens it and it stays open when lifted; a tap is a click, a moved finger a drag. The
"Detailed tooltips" setting (off by default, the F10 menu's "Settings" tab, kept with the speed settings) adds the formulas and the raw numbers.
A line of numbers shows each stat (Attack, Defense, Spell Power, Knowledge, Damage, Health, Speed, Initiative, Shots, Morale, Luck) as its
icon before the value, as the creature card and the tavern's sheet do (ADR-435).
