# Memory bank

The project's memory for LLM agents: what the project is, where it stands, what was decided and why. Human-facing documents (the
game design, content catalogs, technical guides, papers) are in [docs/](../docs/README.md); this folder points into them and never
restates them.

## Read order
1. [project-brief.md](project-brief.md): what the game is, the code layout, the rules every change follows (one screen).
2. [active-context.md](active-context.md): what was done last, what is next, known problems.
3. Then only what the task needs:
   - [documentation index](../docs/README.md) for design, catalogs, art prompts and plans;
   - [architecture](../docs/technical/architecture.md) for dependencies and feature locations,
     [events](../docs/technical/event-system.md) for ordering, [choosing checks](../docs/technical/development.md#choosing-checks)
     for tests, simulation and app verification;
   - the design doc of the area (`docs/design/*.md`) for the rules as they are now;
   - [decisions/README.md](decisions/README.md) for an ADR by number or category, then that one entry, not the whole file;
   - [roadmap.md](roadmap.md) for an item's checkbox, [open-questions.md](open-questions.md) for an unanswered design point.

## Files

| File | Holds | Who updates it |
|---|---|---|
| [project-brief.md](project-brief.md) | Vision, stack, tiers, hard rules | Rarely: when the stack or a rule changes |
| [active-context.md](active-context.md) | Current focus, the last ADRs, next steps, known problems | At the end of every piece of work |
| [roadmap.md](roadmap.md) | Phases and their checkboxes (progress) | When code lands: tick or add the item with its ADR |
| [open-questions.md](open-questions.md) | Design questions with stable ids (`RMG-8`, `TOWN-4`, …) and a proposal each | When a question is asked or answered |
| [ideas.md](ideas.md) | The owner's raw notes | The owner adds; a note leaves once it is an ADR or a question |
| [decisions/](decisions/README.md) | Every ADR, split by category, with one index | A new ADR per significant decision |

## Rules for keeping it true
- **A substantial change**—a new game mechanic, a cohesive feature spanning systems, a game or art-direction change, or a project-wide
  architecture, build or agent-workflow change—must leave a durable memory record before it is called complete or handed off. Record
  the decision and rationale in an ADR; keep current rules in the relevant human doc; update the roadmap with progress and remaining
  work; and refresh the active-context handoff. Reuse an existing ADR when its decision is unchanged; add a later ADR to supersede a
  changed decision, never rewrite history. If the intent is undecided, record it as an open question instead of treating it as accepted.
  A routine fix or internal detail that changes no rule or direction needs no ADR. See [ADR-671](decisions/architecture.md#adr-671-durable-memory-for-significant-changes-2026-12-20).
- **A decision** gets the next free ADR number (in [decisions/README.md](decisions/README.md)), goes at the bottom of its category
  file with a row in that file's table and in the index, and the matching design doc states the new rule. Accepted ADRs are never
  rewritten; a later one supersedes them and the old one's status says so.
- **A finished piece of work** ticks its roadmap item (with the ADR number when applicable) and refreshes [active-context.md](active-context.md).
  Keep the handoff to about one screen. Replace old summaries with current work, actionable next steps and unresolved risks.
  Link to ADRs and the roadmap for details. Keep local paths, run logs and past measurements out of the handoff.
- **An answered question** leaves [open-questions.md](open-questions.md) with one line under its "Answered" list.
  Move its anchor with the answer so existing links from decisions and papers still resolve.
- Code refers to decisions by number only (`ADR-024`), never by file, so ADRs can move between files.
- No change history in the design docs or here outside the ADRs; git and the ADRs keep it.
