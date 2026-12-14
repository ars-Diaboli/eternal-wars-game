# Active context

**2026-12-14** · Replace this handoff when work lands. Start with the [project brief](project-brief.md).
The [roadmap](roadmap.md) tracks progress, the [decision index](decisions/README.md) records why,
and [open questions](open-questions.md) tracks owner decisions. No design question currently blocks work.

## Current work

- Terrain mesh and placement share `LandscapeSurface` (ADR-573). Preserve the waterline and partial redraws.
- Roads use world-space materials and shared bends. For map startup order see ADR-572.

- All apps use Godot 4.8 .NET (ADR-569). Import each app separately after upgrading. Check the logs even on exit 0.

- Phases 0–4 are closed in code. Phase 5 covers content and polish. Phase 6 has started with campaigns and
  story events (ADR-241, ADR-242). LAN, arena and tournament play are implemented.
- [Landscape variants](../src/Core/data/scenery-variants.csv), resource sites, obelisk, scatter and moss grass
  are in place (ADR-571). See [environment gaps](../docs/content/environment-gaps.md) for remaining needs and
  [the model pipeline](../docs/technical/development.md#nature-models) for rebuilding. Generator weights are unchanged.
- Parallel smoke checks now fail on timeouts and resource leaks (ADR-566). Clutter loads once on the calling thread.
  Check startup cost when changing model loading. See [Choosing checks](../docs/technical/development.md#choosing-checks)
  and the gameplay, playtesting, asset and release skills in `.agents/skills/`.

## Open work

- [Decided, to build](roadmap.md#decided-to-build) lists garrison visibility on capture (MAP-38, ADR-520).
  Check fog, compare simulator runs and inspect golden games.
- The [fourth code review](../docs/papers/code-health-plan-2026-12-11.md) has delivered phases 0–5 (ADR-567, ADR-568).
  Check its [remaining work](../docs/papers/code-health-plan-2026-12-11.md#remaining-work) before closing the review. Map format 50 tracks removed hero ids.
- Balance needs measurements for tier 5 and ability upgrades (ADR-507, `sim worth`). On prologue seed 1 the
  main armies can stall at 1.2 to 1. Border Watch's story is provisional.
- Human checks remain for a full Ember March game, the prologue lessons and balance (ADR-474), and the
  [editor workspace](../docs/papers/editor-plan.md) including the 15-minute first-use test (ADR-279).
  Town screen questions TOWN-14 through TOWN-23 are answered (ADR-291, ADR-292). See the roadmap for unfinished UI work.
