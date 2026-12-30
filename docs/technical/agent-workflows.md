# Agent workflows

[Guide index](development.md)

## Working with agents

Choose a [project skill](../../.agents/skills/) by the question the change needs to answer (ADR-745).

| Task | Skill |
|---|---|
| Verify rules, replay AI decisions or compare seeded experiments | `gameplay-balance` |
| Trace a new catalog row through rules, localization and art | `game-content-authoring` |
| Assess starts, routes, pacing and map readability | `map-design-review` |
| Compose a new shipped map, or change or restock one | `map-composing` |
| Check LAN projections, commands, visibility and restoration | `multiplayer-verification` |
| Reuse, generate, fit and inspect assets | `game-asset-pipeline` |
| Script and inspect a rendered interaction | `godot-playtest` |
| Judge screen layout, controls and navigation | `game-ui-review` |
| Diagnose a slow phase or benchmark a rendering change | `rendering-performance` |
| Reconcile decisions, current rules and the handoff | `project-memory` |
| Export and verify a Windows package | `release-build` |

Codex reads the skills in `.agents/skills/`. Claude Code only finds those in `.claude/skills/`, where each has a short entry with
the same name and description that points at the shared text (ADR-753). Edit the shared skill. For a new skill or a changed
description update the entry too. A rule in `AGENTS.md` also goes in `CLAUDE.md`: their Rules sections are the same.

Use the [task map](../../memory-bank/context-map.md) and [targeted lookup](../../memory-bank/README.md#targeted-lookup).
After decision edits run `./tools/adr.ps1 check` with Python 3.10 or later. It checks generated tables,
local Markdown links and fragments, question anchors, skill references, the Claude Code entries, the shared rules
and the research directory.
The original `python .agents/skills/project-memory/scripts/check_memory.py` entry runs the same checks.
Review the decision, its rationale and compatibility with current code manually.

Give the [Codex reviewer](../../.codex/agents/invariant-reviewer.toml) the intended diff and current check results.
It follows the [shared checklist](../../.claude/agents/invariant-reviewer.md) in read-only mode.
The parent runs checks requiring writes and resolves outstanding findings before committing.

## Parallel work and handoffs

When parallel work is authorized, designate one integrator. Agree on file ownership, shared interfaces,
baseline revision, check responsibilities and separate scratch directories. Record pre-existing edits.
Workers own domain changes and send decision drafts to the integrator. Use descriptive references
until the integrator allocates numbers in the integration checkout. A local ADR lock cannot coordinate
separate worktrees. If a number is needed in advance, the integrator creates its proposed entry first.

Use this short handoff in the task conversation or an ignored scratch file.

| Field | Include |
|---|---|
| Outcome | Delivered behavior and remaining scope |
| Files | Owned paths, base revision, overlapping edits |
| Decisions | Existing ADRs or proposed rationale and constraints |
| Verification | Commands, revision tested, results and skipped checks |
| Evidence | Seed, fixture, frame or report paths |
| Risks | Reproduction steps and unresolved questions |
| Integration | Dependencies, merge order and follow-up checks |

Integrate only scoped changes. Review conflicts with both authors' intent in view. Merge durable
procedures into their guides, move completed checkboxes to the matching [history](../../memory-bank/completed/README.md)
and update the live handoff once. Keep referenced anchors stable. Reindex and validate on the combined tree.
Run the combined verification plan and supply its evidence to the invariant reviewer before committing.

## Temporary files and deliverables

Use a unique task directory for captures in `.shots/` and benchmarks in `.perf/`. Record what you create,
including temporary worktrees. Reuse an output path only within your own task. During a long run, inspect
each batch and keep only the comparisons needed for the next pass. Remove disposable outputs as you go.

Before handoff or after a failed run, stop your own writers and check the following.

1. Keep final deliverables in `artifacts/` with the files they need to open. Preserve requested versions,
   baselines, original inputs, unresolved failure cases and evidence linked from a report or conversation.
   Open the retained result before removing its staging copy.
2. Remove your superseded galleries and archives, raw frames, movies, test saves, baked model copies,
   isolated Godot caches, benchmark checkouts and temporary exports. Preserve shared app caches.
3. Check resolved paths against your task directory and skip links and junctions. Check `git worktree list`
   for nested checkouts. Remove your temporary worktree with `git worktree remove` only after integration,
   checking for uncommitted files, unique commits and ignored deliverables. Leave uncertain ownership intact.
4. Measure what remains in your task directories. Verify retained evidence still opens and mention any
   large remaining files and their purpose in the handoff. If interrupted, do this when resuming.

## Claude Code notes
- **Fan-out agents** (an audit, parallel reviewers) run with `model: opus`: larger models use up the session's limit before the
  agents finish. Keep the count and the briefs tight.
- **Agents' worktrees** leave their changes uncommitted; bring each in as a patch: in the worktree `git add -A` and
  `git diff --cached HEAD --binary > agent.patch`; in the main tree `git add -A`, then `git apply --3way --whitespace=nowarn agent.patch`
  (unmerged files: `git diff --name-only --diff-filter=U`; `git reset -q` after if nothing is to be committed). Give each agent its ADR
  number in advance; use `git -C <worktree>` rather than `cd` into one; give each agent a scratch folder of its own. Under the parallel
  load three or four network timing tests (`LobbyTests`, `NetLimitsTests`, `LanGameTests`) can fail; they pass alone.
- **Long runs**: the whole smoke suite takes about 40 minutes at `-Jobs 8`, prints nothing until the end and wants no Godot build while
  it runs (count the new `.shots/*/godot.log` for progress); about 25 scenarios take 5–6 minutes. Scripts run Godot silent
  ([Godot smoke tests](godot-playtesting.md#godot-smoke-tests)).
- **A LAN check in Godot** is two Movie Maker processes (`-- --host=<port>` and `-- --join=127.0.0.1:<port>`, each its own
  `--settings=`, `--saves=`, `--autoinput=`, the same `--seed=`). Movie Maker runs about twice real time and ignores `--max-fps`, so the
  two drift: start the client about 300 ms after the host and press the host's Start late (about frame 300); repeat each step a few
  times 40 frames apart; the client trails by about 65 frames, more after battles. Never send a bare Enter on a LAN map (it focuses the
  chat line): answer End turn's question with `press:End the turn`. Q (quick combat) works only against the computer; a guard offering
  to join wants `press:Fight`. A "forcibly closed" on the client is usually the host having quit.
- **Flat bright grass** in shots is the painted grass texture (ADR-473: `textures/terrain/grass.png` is nearly one green), not a
  rendering fault; compare with shots made after it.
