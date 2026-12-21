# Reproduce and inspect a playtest

Search tools/smoke-godot.ps1 for the action, fixture map, scenario prefix and generated loops. Read the actual Input, Frames, resolution, Seed and expectations. Patterns use PowerShell wildcards separated by commas. Run from the root with GODOT set, for example

```powershell
$out = ".shots/pad-$(Get-Date -Format yyyyMMdd-HHmmss)"
./tools/smoke-godot.ps1 -Only 'game-battle-pad' -Out $out -Jobs 1 -Png
```

PNG sequences can be large. Keep captures local. Use tools/compare-shots.ps1 on Windows to compare paired capture folders. For a contact sheet select the last settled frame before each action, its first visible response and the settled result. Label scenario and frame, keep the same crop across variants and open original frames to judge text. Check the log for actual timing after waits.

| Question | Fixture | Inspect |
|---|---|---|
| Did controller dismissal restore combat input? | game-battle-pad | settings, D-pad focus, A, B and subsequent Wait outcome |
| Does equipment fit? | game-hero-formation-720p, game-exchange-preview-720p, game-hero-screen-controller | outer slots, selection, return focus |
| Terrain or siege regression? | game-field-*, game-fortress-* | field frame 24, gate before/after 59 and 98 |
| Crowding or effects? | game-roster-*, game-actor-*, game-engine-*, game-cast-* | footprint overlap, attack pose, persistent effects |
| Did the gate survive reload correctly? | game-siege-reload | broken gate before save and after load, field and log assertions |
| Resource regression? | game-battle-budget, game-battle-inferno-budget | matching 1440p counters, then live Entry and Return probes for cleanup |

## Add a regression

Read [Godot smoke tests](../../../../docs/technical/godot-playtesting.md#godot-smoke-tests) and AutoInput.cs. Reuse a nearby fixture and give the scenario a stable name and explicit seed when outcomes matter. Renaming changes the implicit seed. Use dump to discover targets, prefer click:@Close over coordinates, and pair the action with expect: or a checked log outcome. Leave room for waits. For focus, follow dismissal with an action only the intended control can accept.

Demonstrate the failure before fixing it when possible. Rerun with the original fixture seed. An explicit -Seed override skips ExpectedLog validation. Isolate timeouts with one worker, then repeat under the original concurrency. Report scenario count, failures, warnings, seed, frame paths, observed state transitions and anything still untested.
