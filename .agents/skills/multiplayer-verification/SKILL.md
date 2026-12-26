---
name: multiplayer-verification
description: Verify Eternal Wars LAN commands, view replication, hidden information, spectators, joining and save restoration. Diagnose host/client divergence and replay compatibility.
---
# Verify multiplayer behavior

Read [LAN views](../../../docs/technical/architecture.md#lan-views), [event ordering](../../../docs/technical/event-system.md) and the relevant multiplayer decision. Record both build revisions, schema, content digest, map, seed, seat ownership, fog and pending choice. Start with matching builds. Check compatibility expectations before testing mixed versions.

Use tests/EternalWars.Core.Tests/Network and the [focused test commands](../../../docs/technical/testing.md#choosing-checks). Choose cases for the affected boundary.

| Boundary | Fixture | Evidence |
|---|---|---|
| Visibility | FogInvarianceTests, PlayerViewFeedTests, LanGameTests.Quests.cs | same public state under two hidden worlds, including target lists, refusals and remembered data |
| Commands | LanClientCommandTests, LanRulesTests | authorized action once, wrong seat refused with unchanged state, pending decision ownership |
| Connection | LanGameTests, LanSeatsTests, NetworkAccessTests | refusal of another protocol, schema or content table, initial view, incremental changes, supported rejoin or documented refusal, seat reassignment |
| Persistence | LanSavesTests, ReplayTests | save/load, next command and digest on equivalent authoritative sessions |
| Battles | LanSimultaneousBattleTests, LanArenaTests | active player, opponent and spectator permissions, return to map |

For refog compare initial full sight with subsequent ordered sight changes. Inspect the first event handler after a batch and the final mirror. Test leaving sight, hidden mutation, rediscovery and a fresh connection. Compare each mirror with the projection allowed to that seat. Check spectator policy separately.

Run at least one affected path over local TCP for transport claims. For a divergence locate the first differing command, host event, projected update or applied view. Recheck timing failures alone and preserve the original failure. Record endpoints by role, sequence, expected and actual visibility, test evidence and remaining limits. Keep hidden state out of player-facing diagnostics.
