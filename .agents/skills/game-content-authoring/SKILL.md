---
name: game-content-authoring
description: Add or revise Eternal Wars data-driven creatures, heroes, buildings, artifacts, spells and localized content. Trace dependencies through catalogs, gameplay, presentation and tests.
---
# Author game content

Start with [content tables](../../../docs/technical/content-authoring.md#content-tables) and the owning design and catalog entries in [docs](../../../docs/README.md). Find a shipped peer with the same mechanics. Search its stable ID in src, tests and docs. Trace table loader, validation, rule dispatch and UI before deciding whether a new effect needs code.

| Content under src/Core/data | Follow the reference through | Exercise |
|---|---|---|
| creatures.csv | tier, upgrade, growth, dwelling, cost, ability handlers, portrait and guard paint | recruit, upgrade, battle, AI worth |
| heroes.csv | faction, starting army, skills, specialty, portrait and availability | hire, level choice, army and exchange |
| buildings.csv | town, level, prerequisites, costs, layout and hit area | locked, affordable, built, upgraded and next week |
| artifacts.csv and artifact_sets.csv | slot, tier, effect, set membership and icon | equip, conflict, transfer, assemble and remove |
| spells.csv | school, rank, mana, targeting, AI and effects | invalid target, valid cast, duration and expiry |

Keep existing IDs stable across shipped maps and records. Follow the loader's quoting, ordering and empty-value rules. Check [text tables](../../../docs/technical/content-authoring.md#text-tables) for names, descriptions, placeholders and fallback. Keep numeric tuning in data. Rebuild before testing embedded tables.

Check a new row loads, references resolve, and an invalid relationship is refused. Drive rule tests through session commands. Use gameplay-balance for changed values, game-asset-pipeline for new art and godot-playtest to inspect the actual detail view and compact icon. Report IDs, dependency updates, tests, rendered evidence and any missing art or unresolved design choices.
