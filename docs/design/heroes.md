# Heroes

> Part of the [game design](overview.md). Everything here is built unless tagged *(planned)*; numbers are drafts. Full lists:
> [hero-roster.md](../content/hero-roster.md) (data: `src/Core/data/heroes.csv`) and [skills.md](../content/skills.md) (every skill and
> level). Open items ❓: [open-questions.md](../../memory-bank/open-questions.md).

## Roster
ADR-048. **16 heroes per playable town**: a **Magic** hero and a **Might** hero for each of its eight tier 1–4 creature lines.
- That line is the hero's **preferred creature**: +2 Attack, +2 Defense and +1 battlefield speed for its base and upgraded form; hired
  heroes start with a stack of it ([tavern](towns-and-economy.md#tavern)).
- **Specialty**: a skill (+5 % of the skill's effect per hero level, ADR-083, ADR-114), a spell (+3 % per level, [magic.md](magic.md#casting-in-battle))
  or a daily resource; resource specialties are rare, and Logistics and Necromancy have flat ones (ADR-093, ADR-107).
- **Hiring and the hero limit**: [towns-and-economy.md](towns-and-economy.md#tavern).

## Primary stats
ADR-055. Attack and Defense (added to every stack in battle), Spell Power and Knowledge ([magic.md](magic.md#mana)). Every level raises one
by 1, odds by class: Might heroes 35 / 45 / 10 / 10 % (A / D / SP / K) up to level 9, then 30 / 30 / 20 / 20; Magic heroes 10 / 10 / 40 / 40, then 20 /
20 / 30 / 30. The level-up prompt shows it with the skill choice. Roster heroes start with 5 points.

## Skills and levels
HoMM4-like (ADR-048, reworked ADR-069, built ADR-078).
- Groups of **three** skills; **10 points** learn a group (4 / 3 / 3; magic schools and war machines 4 / 4 / 2); at most **6 groups**.
  Levels Basic, Advanced, Expert, Master.
- **Groups**: Offense (Melee, Archery, Marksmanship), Defense (Armor, Spell resistance, Leadership), Estates (Treasury, Prospecting,
  Stewardship), Pathfinding (Pathfinding, Logistics, Scouting), Tactics (War Tempo, Tactics, Alertness), War machines (Ballistics, Healing,
  Ammo supply), the six magic schools (Magic, Attunement, Mastery) and Primal Fury (Blood Rage, Warcry, Interference; Stronghold and the
  Bestiary heroes only: their Magic heroes start with it, their Might heroes are offered it often).
- **Levels**: HoMM3 experience table; each level gives one skill point, spent on one of **three offered skills**. Magic heroes are offered their
  own school more often, Might heroes the general groups; the arch-rival's school (across the ring) only in **5 %** of level-ups (ADR-072).

## Army, machines and artifacts
- **Army** of up to 7 stacks. A hero without creatures cannot attack.
- **War machines**: [combat.md](combat.md#war-machines).
- **Artifacts** (ADR-061, catalog [artifacts.md](../content/artifacts.md)): head, neck, cloak, body, weapon, shield, two rings, boots, four
  misc slots and a backpack of 50. Found on the map, looted from defeated heroes (the most valuable kept when the backpack is full, the rest
  lost), handed over in an exchange.
- **Governing**: [towns-and-economy.md](towns-and-economy.md#governors).
- **The map's own heroes** (ADR-257): a map hero may have its own name, starting skills and a biography (on the hero screen and the hero's
  full information), and show the portrait of a roster hero. A placeholder that becomes a roster hero, or a map hero a campaign's carried hero takes over, drops the
  biography and portrait.
- **Hero screen** (H or the hero list; its look: [presentation.md](presentation.md#hero-screen)): everything above plus mana, the
  preferred creature, the specialty, the spell book and the army's formation, loose or tight (ADR-462,
  [combat.md](combat.md#battlefield)). Artifacts are clicked or dragged (ADR-162): a worn one into the backpack takes it
  off, a carried one onto any doll slot puts it on; a double click (or Enter) puts one on or takes it off.

## Dismissing a hero
ADR-407 (HXS-10). The owner dismisses an own hero, on the map or in a garrison, with the hero screen's Dismiss hero, after a
question that names what is lost.
- **What is lost**: the hero leaves the game with its army, war machines, spell book and every artifact, worn or carried. Nothing drops on
  the map; an assembled relic is gone for the rest of the game. A garrison hero leaves the garrison's troops in its town *(choice)*. The
  hero stops governing ([governors](towns-and-economy.md#governors)), and its place at a town's entrance or in its garrison is free.
- **The tavern**: the hero is not kept as it was, as a hero that retreats or surrenders is (ADR-081). A standard roster hero the map
  does not ban goes back into the taverns' pools as the roster defines it, and when hired again it is a new hire: level 1, base stats,
  starting skills and spells, a starter army. Any other (a campaign's own hero, a banned one, one the map made) is gone.
- **Refused** when:
  - it is the player's last hero and the player has no town, in a game where that loses it;
  - the game is a tournament, where a hero is replaced only once fallen (ADR-366);
  - the map's victory or defeat conditions or its events name the hero, or a condition names an artifact it carries *(choice)*;
  - a campaign carried the hero onto this map (ADR-241);
  - the hero carries the Grail *(choice)*;
  - a question or a battle of the hero waits.
- The computer players do not dismiss heroes.
