# Active context

**2026-12-14** · Replace this handoff when work lands. Start with the [project brief](project-brief.md).
The [roadmap](roadmap.md) tracks progress, the [decision index](decisions/README.md) records why,
and [open questions](open-questions.md) tracks owner decisions. No design question currently blocks work.

## Current work

- Phases 0–4 are closed in code. Phase 5 covers content and polish. Phase 6 has started with campaigns and
  story events (ADR-241, ADR-242). LAN, arena and tournament play are implemented.
- Recent work covers scenery through generator v33 (ADR-564), rendering budgets (ADR-563) and the
  [model pipeline](../docs/technical/development.md#nature-models) (ADR-565). For remaining art needs see
  [environment gaps](../docs/content/environment-gaps.md) and [mine prompts](../docs/content/prompts/mine-prompts.md).
- Parallel smoke checks now fail on timeouts and resource leaks (ADR-566). Clutter loads once on the calling thread.
  Check startup cost when changing model loading. See [Choosing checks](../docs/technical/development.md#choosing-checks)
  and the gameplay, playtesting, asset and release skills in `.agents/skills/`.

## Open work

- [Decided, to build](roadmap.md#decided-to-build) lists garrison visibility on capture (MAP-38, ADR-520).
  Check fog, compare simulator runs and inspect golden games.
- The [fourth code review](../docs/papers/code-health-plan-2026-12-11.md) has completed phases 0–5 (ADR-567).
  Keep dependency locks current and lower the source scan counts as code moves into shared components. Check the roadmap for unresolved frame-time spikes, editor performance and LAN routes.
- Balance needs measurements for tier 5 and ability upgrades (ADR-507, `sim worth`). On prologue seed 1 the
  main armies can stall at 1.2 to 1. Border Watch's story is provisional.
- Human checks remain for a full Ember March game, the prologue lessons and balance (ADR-474), and the
  [editor workspace](../docs/papers/editor-plan.md) including the 15-minute first-use test (ADR-279).
  Town screen questions TOWN-14 through TOWN-23 are answered (ADR-291, ADR-292). See the roadmap for unfinished UI work.
