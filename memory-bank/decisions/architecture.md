# Decisions: Architecture and code

**Covers**: The engine, the three tiers, events, commands and replays, the map and save formats, code structure, localisation, code reviews and refactors.

**Current rules**: [docs/technical/architecture.md](../../docs/technical/architecture.md), [docs/technical/event-system.md](../../docs/technical/event-system.md), [docs/technical/development.md](../../docs/technical/development.md). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [001](#adr-001-godot-472-net--c-on-net-10) | Godot 4.7.2 (.NET) + C# on .NET 10 | version superseded by ADR-569 |
| [002](#adr-002-three-tiers-engine-free-core) | Three tiers, engine-free core | accepted |
| [003](#adr-003-custom-synchronous-pubsub-instead-of-a-library-mediatr-rx-godot-signals) | Custom synchronous pub/sub instead of a library (MediatR, Rx, Godot signals) | accepted |
| [004](#adr-004-separate-godot-projects-per-app-assets-shared-via-links) | Separate Godot projects per app, assets shared via links | accepted |
| [006](#adr-006-text-friendly-map-format) | Text-friendly map format | accepted |
| [007](#adr-007-code-first-godot-nodes-in-libraries) | Code-first Godot nodes in libraries | accepted |
| [014](#adr-014-choices-are-pending-decisions-not-callbacks) | Choices are pending decisions, not callbacks | accepted |
| [036](#adr-036-commands-only-seeded-rng-replays) | Commands only, seeded RNG, replays | accepted |
| [041](#adr-041-map-format-v4) | Map format v4 | accepted |
| [165](#adr-165-refusals-content-tables-and-running-events-after-the-code-review-adr-036-adr-042-adr-115-2026-11-10) | Refusals, content tables and running events after the code review (ADR-036, ADR-042, ADR-115, 2026-11-10) | implemented |
| [166](#adr-166-map-object-kinds-in-registries-not-type-switches-adr-013-adr-065-2026-11-10) | Map object kinds in registries, not type switches (ADR-013, ADR-065, 2026-11-10) | implemented; the AI part superseded by ADR-449 |
| [167](#adr-167-the-large-classes-split-along-their-seams-adr-036-adr-166-2026-11-10) | The large classes split along their seams (ADR-036, ADR-166, 2026-11-10) | implemented |
| [168](#adr-168-a-handler-per-spell-effect-kind-adr-099-adr-123-adr-167-2026-11-10) | A handler per spell effect kind (ADR-099, ADR-123, ADR-167, 2026-11-10) | implemented |
| [169](#adr-169-commands-by-handler-and-marker-turn-phases-as-one-ordered-list-adr-036-adr-167-2026-11-10) | Commands by handler and marker, turn phases as one ordered list (ADR-036, ADR-167, 2026-11-10) | implemented |
| [170](#adr-170-rules-classes-are-pure-queries-their-changes-are-services-adr-167-2026-11-10) | `*Rules` classes are pure queries; their changes are services' (ADR-167, 2026-11-10) | implemented |
| [171](#adr-171-one-contentcatalogs-record-from-the-apps-to-the-generator-adr-165-2026-11-10) | One `ContentCatalogs` record from the apps to the generator (ADR-165, 2026-11-10) | implemented |
| [172](#adr-172-one-copy-of-each-shared-step-code-review-section-3-2026-11-10) | One copy of each shared step (code review section 3, 2026-11-10) | implemented |
| [173](#adr-173-caches-beside-what-they-cache-code-review-section-4-2026-11-10) | Caches beside what they cache (code review section 4, 2026-11-10) | implemented |
| [174](#adr-174-map-format-upgrades-and-testing-safety-nets-code-review-section-5-2026-11-11) | Map format upgrades and testing safety nets (code review section 5, 2026-11-11) | implemented |
| [202](#adr-202-every-event-declares-who-may-learn-of-it-adr-193-mp-3-2026-11-17) | Every event declares who may learn of it (ADR-193, MP-3, 2026-11-17) | implemented |
| [213](#adr-213-the-scenario-rules-memory-is-game-state-and-the-digest-has-versions-adr-036-adr-057-adr-058-2026-11-18) | The scenario rules' memory is game state, and the digest has versions (ADR-036, ADR-057, ADR-058, 2026-11-18) | implemented |
| [214](#adr-214-events-tell-what-happened-never-ask-for-it-the-turns-end-is-recorded-before-turnended-adr-016-adr-197-2026-11-18) | Events tell what happened, never ask for it; the turn's end is recorded before `TurnEnded` (ADR-016, ADR-197, 2026-11-18) | implemented |
| [215](#adr-215-one-set-of-decision-steps-taken-in-one-order-adr-016-adr-214-2026-11-18) | One set of decision steps, taken in one order (ADR-016, ADR-214, 2026-11-18) | implemented |
| [216](#adr-216-a-battle-guard-describes-its-outcome-a-service-applies-it-adr-068-adr-215-2026-11-18) | A battle guard describes its outcome; a service applies it (ADR-068, ADR-215, 2026-11-18) | implemented |
| [219](#adr-219-per-kind-rules-are-handler-classes-in-registries-adr-120-2026-11-19) | Per-kind rules are handler classes in registries (ADR-120, 2026-11-19) | implemented |
| [222](#adr-222-the-game-apps-policy-lives-in-a-gamedirector-a-replaycontroller-and-gamescreens-adr-059-adr-091-adr-164-2026-11-19) | The game app's policy lives in a `GameDirector`, a `ReplayController` and `GameScreens` (ADR-059, ADR-091, ADR-164, 2026-11-19) | implemented |
| [223](#adr-223-the-town-and-hero-screens-are-sections-the-inspector-has-one-section-per-object-type-adr-046-adr-191-2026-11-19) | The town and hero screens are sections; the inspector has one section per object type (ADR-046, ADR-191, 2026-11-19) | implemented |
| [224](#adr-224-the-sim-tools-commands-are-classes-with-strict-options-saves-stream-to-disk-and-list-from-their-label-adr-034-adr-058-2026-11-19) | The sim tool's commands are classes with strict options; saves stream to disk and list from their label (ADR-034, ADR-058, 2026-11-19) | implemented |
| [231](#adr-231-the-game-apps-remaining-policy-moves-to-core-autosave-rematch-a-saves-seats-lan-rules-replay-recovery-the-maps-focus-adr-222-adr-226-2026-11-19) | The game app's remaining policy moves to core: autosave, rematch, a save's seats, LAN rules, replay recovery, the map's focus (ADR-222, ADR-226, 2026-11-19) | implemented |
| [232](#adr-232-code-health-continue-falls-back-to-a-save-that-loads-the-events-panel-refreshes-once-and-while-shown-every-ai-tuning-number-is-a-weight-leftover-cleanups-adr-220-adr-224-adr-226-2026-11-19) | Code health: Continue falls back to a save that loads, the events panel refreshes once and while shown, every AI tuning number is a weight, leftover cleanups (ADR-220, ADR-224, ADR-226, 2026-11-19) | implemented |
| [236](#adr-236-a-lan-clients-view-writes-move-the-change-stamp-a-players-sight-is-handed-out-as-a-copy-adr-205-adr-218-adr-226-2026-11-19) | A LAN client's view writes move the change stamp; a player's sight is handed out as a copy (ADR-205, ADR-218, ADR-226, 2026-11-19) | implemented |
| [237](#adr-237-a-map-event-actions-handler-tells-what-the-action-holds-its-editor-line-and-its-worth-to-the-ai-adr-219-adr-226-2026-11-19) | A map event action's handler tells what the action holds, its editor line and its worth to the AI (ADR-219, ADR-226, 2026-11-19) | implemented |
| [238](#adr-238-map-event-answers-take-their-decision-through-the-decision-steps-a-pandoras-box-queues-its-hero-event-itself-adr-215-adr-226-2026-11-19) | Map-event answers take their decision through the decision steps; a Pandora's Box queues its hero event itself (ADR-215, ADR-226, 2026-11-19) | implemented |
| [239](#adr-239-code-health-every-smoke-scenario-has-a-seed-of-its-own-the-refusal-check-is-a-runtime-switch-map-objects-hand-out-read-only-collections-adr-165-adr-226-adr-235-2026-11-19) | Code health: every smoke scenario has a seed of its own, the refusal check is a runtime switch, map objects hand out read-only collections (ADR-165, ADR-226, ADR-235, 2026-11-19) | implemented |
| [243](#adr-243-code-health-creature-spell-artifact-and-building-ids-are-types-of-their-own-adr-226-adr-239-2026-11-19) | Code health: creature, spell, artifact and building ids are types of their own (ADR-226, ADR-239, 2026-11-19) | implemented |
| [431](#adr-431-code-health-a-defeated-players-garrison-heroes-leave-undoing-a-hero-type-keeps-its-spells-the-ais-return-blow-estimate-is-the-engines-user-files-are-written-whole-adr-226-2026-11-29) | Code health: a defeated player's garrison heroes leave, undoing a hero type keeps its spells, the AI's return-blow estimate is the engine's, user files are written whole (ADR-226, 2026-11-29) | implemented |
| [432](#adr-432-code-health-the-lan-host-checks-what-a-client-sends-the-reviews-reported-faults-confirmed-and-fixed-work-counters-for-the-baseline-adr-226-adr-431-2026-11-29) | Code health: the LAN host checks what a client sends, the review's reported faults confirmed and fixed, work counters for the baseline (ADR-226, ADR-431, 2026-11-29) | implemented; partly superseded by ADR-446 |
| [436](#adr-436-code-health-phase-1-cheap-wins-that-change-no-result-adr-226-adr-431-2026-11-30) | Code health Phase 1: cheap wins that change no result (ADR-226, ADR-431, 2026-11-30) | implemented |
| [438](#adr-438-code-health-phase-1-ui-and-editor-views-refresh-once-a-frame-and-not-while-hidden-the-editors-selection-by-id-adr-223-adr-436-2026-11-30) | Code health Phase 1, UI and editor: views refresh once a frame and not while hidden, the editor's selection by id (ADR-223, ADR-436, 2026-11-30) | implemented |
| [439](#adr-439-code-health-phase-1-godot-overlays-on-kept-multimeshes-replaced-meshes-freed-the-pick-range-kept-hidden-levels-wait-map-view-events-while-in-the-tree-adr-308-adr-438-2026-11-30) | Code health Phase 1, Godot: overlays on kept MultiMeshes, replaced meshes freed, the pick range kept, hidden levels wait, map view events while in the tree (ADR-308, ADR-438, 2026-11-30) | implemented |
| [440](#adr-440-code-health-phase-2-algorithms-memory-by-object-searches-kept-by-what-they-read-the-generators-flags-grid-the-lan-feed-by-dirty-pieces-views-by-parts-nothing-blocking-the-frame-adr-031-adr-223-adr-436-2026-11-30) | Code health Phase 2, algorithms: memory by object, searches kept by what they read, the generator's flags grid, the LAN feed by dirty pieces, views by parts, nothing blocking the frame (ADR-031, ADR-223, ADR-436, 2026-11-30) | implemented |
| [442](#adr-442-code-health-phase-3-owner-changes-as-one-step-and-one-event-adr-432-2026-11-30) | Code health Phase 3: owner changes as one step and one event (ADR-432, 2026-11-30) | implemented |
| [446](#adr-446-code-health-phase-3-the-event-bus-dispatches-on-past-a-failing-handler-the-undo-history-moves-only-on-success-adr-432-2026-11-30) | Code health Phase 3: the event bus dispatches on past a failing handler; the undo history moves only on success (ADR-432, 2026-11-30) | implemented; amended by ADR-524 |
| [448](#adr-448-code-health-phase-3-one-spend-one-guard-one-army-event-one-fit-check-one-flood-pandoras-box-on-the-reward-helpers-2026-11-30) | Code health Phase 3: one spend, one guard, one army event, one fit check, one flood, Pandora's box on the reward helpers (2026-11-30) | implemented |
| [451](#adr-451-code-health-phase-4-gamestate-in-parts-turn-slots-map-index-scenario-setup-and-an-explicit-acting-turn-adr-197-adr-366-2026-11-30) | Code health Phase 4: `GameState` in parts (turn slots, map index, scenario setup) and an explicit acting turn (ADR-197, ADR-366, 2026-11-30) | implemented |
| [452](#adr-452-code-health-phase-4-the-game-apps-composers-over-gameparts-the-battles-seats-in-core-adr-195-adr-222-adr-288-2026-11-30) | Code health Phase 4: the game app's composers over `GameParts`; the battle's seats in Core (ADR-195, ADR-222, ADR-288, 2026-11-30) | implemented |
| [457](#adr-457-code-health-phase-4-towns-commands-armies-and-calendar-apart-map-events-on-the-object-context-quest-sites-through-the-visit-rules-the-editors-selection-hears-removals-adr-115-adr-166-adr-262-2026-11-30) | Code health Phase 4: towns' commands, armies and calendar apart; map events on the object context; quest sites through the visit rules; the editor's selection hears removals (ADR-115, ADR-166, ADR-262, 2026-11-30) | implemented |
| [467](#adr-467-code-health-phase-5-a-hero-and-a-game-built-from-setup-records-a-ground-problem-a-stretch-the-undo-history-capped-by-bytes-the-sims-usage-from-its-commands-adr-226-adr-250-2026-12-03) | Code health Phase 5: a hero and a game built from setup records, a ground problem a stretch, the undo history capped by bytes, the sim's usage from its commands (ADR-226, ADR-250, 2026-12-03) | implemented |
| [468](#adr-468-code-health-skills-roster-heroes-and-town-types-are-ids-of-their-own-adr-243-adr-226-2026-12-03) | Code health: skills, roster heroes and town types are ids of their own (ADR-243, ADR-226, 2026-12-03) | implemented |
| [469](#adr-469-code-health-guardrails-against-regrowth-ca1502-at-40-as-an-error-kind-switches-only-in-registered-tables-a-view-refreshes-on-a-heros-step-through-a-scheduler-adr-226-adr-438-adr-449-2026-12-03) | Code health: guardrails against regrowth: CA1502 at 40 as an error, kind switches only in registered tables, a view refreshes on a hero's step through a scheduler (ADR-226, ADR-438, ADR-449, 2026-12-03) | implemented |
| [471](#adr-471-localisation-after-10-keys-and-an-english-table-in-core-cldr-plurals-the-information-windows-first-meanwhile-nothing-new-that-blocks-it-owner-loc-1-adr-239-2026-12-03) | Localisation after 1.0: keys and an English table in Core, CLDR plurals, the information windows first; meanwhile nothing new that blocks it (owner, LOC-1, ADR-239, 2026-12-03) | accepted; partly superseded by ADR-496 |
| [472](#adr-472-code-health-plan-closed-the-games-timing-on-a-large-hot-seat-map-save-and-hot-seat-smoke-scenarios-lan-in-godot-the-complexity-ratchet-at-30-adr-226-adr-278-adr-469-2026-12-03) | Code health plan closed: the game's timing on a large hot-seat map, save and hot-seat smoke scenarios, LAN in Godot, the complexity ratchet at 30 (ADR-226, ADR-278, ADR-469, 2026-12-03) | implemented |
| [496](#adr-496-localisation-now-keyed-text-tables-in-core-godots-translationserver-fed-from-them-a-language-setting-and-a-pseudo-language-the-menus-the-end-screen-and-the-leaderboard-moved-first-owner-adr-471-2026-12-05) | Localisation now: keyed text tables in Core, Godot's TranslationServer fed from them, a language setting and a pseudo-language; the menus, the end screen and the leaderboard moved first (owner, ADR-471, 2026-12-05) | implemented |
| [521](#adr-521-instruments-and-guardrails-of-the-fourth-code-review-render-loads-with-budgets-in-the-timing-probes-pinned-work-counters-generation-timed-by-stage-the-size-ratchet-banned-apis-in-the-core-the-guard-script-and-its-hook-the-views-handler-times-a-reviewer-agent-adr-036-adr-469-adr-472-2026-12-11) | Instruments and guardrails of the fourth code review: render loads with budgets in the timing probes, pinned work counters, generation timed by stage, the size ratchet, banned APIs in the core, the guard script and its hook, the views' handler times, a reviewer agent (ADR-036, ADR-469, ADR-472, 2026-12-11) | implemented |
| [522](#adr-522-an-object-id-is-given-once-in-a-scenario-a-high-water-mark-in-the-state-and-in-the-map-file-format-v49-adr-006-adr-174-2026-12-12) | An object id is given once in a scenario: a high-water mark in the state and in the map file, format v49 (ADR-006, ADR-174, 2026-12-12) | implemented |
| [523](#adr-523-digest-version-4-a-pending-decision-is-written-whole-adr-213-adr-036-2026-12-12) | Digest version 4: a pending decision is written whole (ADR-213, ADR-036, 2026-12-12) | implemented |
| [524](#adr-524-a-views-failure-no-longer-stops-the-rules-execute-logs-and-settles-then-throws-it-adr-036-adr-446-2026-12-12) | A view's failure no longer stops the rules: `Execute` logs and settles, then throws it (ADR-036, ADR-446, 2026-12-12) | implemented; amends ADR-446 |
| [526](#adr-526-files-a-player-did-not-write-a-path-from-a-file-is-followed-only-inside-its-folder-every-format-read-strictly-a-damaged-file-left-out-of-its-list-adr-006-adr-174-2026-12-12) | Files a player did not write: a path from a file is followed only inside its folder, every format read strictly, a damaged file left out of its list (ADR-006, ADR-174, 2026-12-12) | implemented |
| [528](#adr-528-phase-1-of-the-fourth-code-review-the-bugs-and-security-findings-fixed-what-was-not-a-fault-what-stays-open-adr-521-2026-12-12) | Phase 1 of the fourth code review: the bugs and security findings fixed, what was not a fault, what stays open (ADR-521, 2026-12-12) | implemented |
| [531](#adr-531-the-hot-seat-switch-reads-nothing-it-could-have-read-before-and-its-budget-is-400-ms-adr-521-2026-12-12) | The hot-seat switch reads nothing it could have read before, and its budget is 400 ms (ADR-521, 2026-12-12) | implemented |
| [532](#adr-532-the-autosave-is-a-snapshot-taken-on-the-games-thread-serialized-and-written-on-a-task-adr-058-adr-521-2026-12-12) | The autosave is a snapshot taken on the game's thread, serialized and written on a task (ADR-058, ADR-521, 2026-12-12) | implemented |
| [535](#adr-535-scheduled-probes-the-timing-scripts-run-on-a-timer-each-run-kept-and-compared-with-the-last-adr-521-2026-12-12) | Scheduled probes: the timing scripts run on a timer, each run kept and compared with the last (ADR-521, 2026-12-12) | implemented |
| [536](#adr-536-the-state-digest-is-written-straight-into-its-hash-adr-213-adr-532-2026-12-12) | The state digest is written straight into its hash (ADR-213, ADR-532, 2026-12-12) | implemented |
| [546](#adr-546-the-ui-tiers-written-rules-as-source-scans-with-allow-lists-that-only-shrink-adr-438-adr-496-adr-521-adr-540-adr-543-adr-544-2026-12-12) | The UI tier's written rules as source scans, with allow-lists that only shrink (ADR-438, ADR-496, ADR-521, ADR-540, ADR-543, ADR-544, 2026-12-12) | implemented |
| [566](#adr-566-game-loading-and-shutdown-in-parallel-smoke-runs-2026-12-14) | Game loading and shutdown in parallel smoke runs (2026-12-14) | implemented |
| [567](#adr-567-phase-5-structure-and-build-checks-2026-12-14) | Phase 5 structure and build checks (2026-12-14) | implemented |
| [568](#adr-568-hero-ids-and-fourth-review-follow-ups-2026-12-14) | Hero ids and fourth review follow-ups (2026-12-14) | implemented |
| [569](#adr-569-godot-48-and-the-net-sdk-2026-12-14) | Godot 4.8 and the .NET SDK (2026-12-14) | implemented |
| [570](#adr-570-treasury-limits-dwelling-stock-and-remote-commands-2026-12-14) | Treasury limits, dwelling stock and remote commands (2026-12-14) | implemented |
| [640](#adr-640-review-boundaries-for-rules-and-views-2026-12-18) | Review boundaries for rules and views (2026-12-18) | implemented |
| [652](#adr-652-rendered-ci-and-deterministic-checks-2026-12-19) | Rendered CI and deterministic checks (2026-12-19) | implemented |
| [655](#adr-655-bounded-searches-and-frame-work-2026-12-19) | Bounded searches and frame work (2026-12-19) | implemented |
| [660](#adr-660-map-resource-lifetime-and-buffer-ownership-2026-12-19) | Map resource lifetime and buffer ownership (2026-12-19) | implemented |
| [666](#adr-666-explicit-lan-views-and-hot-seat-resource-lifetime-2026-12-19) | Explicit LAN views and hot-seat resource lifetime (2026-12-19) | implemented |
| [671](#adr-671-durable-memory-for-significant-changes-2026-12-20) | Durable memory for significant changes (2026-12-20) | implemented |
| [745](#adr-745-project-skills-and-invariant-review-2026-12-21) | Project skills and invariant review (2026-12-21) | implemented |
| [746](#adr-746-focused-project-context-and-verification-2026-12-21) | Focused project context and verification (2026-12-21) | implemented |
| [753](#adr-753-claude-code-uses-the-same-project-skills-through-entries-that-point-at-them-adr-745-2026-12-24) | Claude Code uses the same project skills, through entries that point at them (ADR-745) (2026-12-24) | implemented |
| [756](#adr-756-the-screens-own-lines-are-all-in-the-text-tables-and-a-rule-gives-its-reason-as-a-key-adr-496-2026-12-24) | The screens' own lines are all in the text tables, and a rule gives its reason as a key (ADR-496) (2026-12-24) | implemented |
| [773](#adr-773-five-more-languages-the-contents-english-wording-is-what-its-translation-is-looked-up-by-owner-adr-496-adr-756-2026-12-26) | Five more languages: the content's English wording is what its translation is looked up by (owner, ADR-496, ADR-756, 2026-12-26) | implemented |


### ADR-001: Godot 4.7.2 (.NET) + C# on .NET 10
**Status**: accepted (2026-10-15), engine version superseded by ADR-569
Latest stable Godot with C# support. `Godot.NET.Sdk` 4.7.2 builds against `net10.0`, so one runtime
is used across core, tests and apps. Upgrade to 4.8 once it ships stable.

### ADR-002: Three tiers, engine-free core
**Status**: accepted
Core (no Godot) → Godot libraries → apps. Core rules are testable in milliseconds and reusable for
AI simulation, servers and tools. Enforced in `Directory.Build.targets`.

### ADR-003: Custom synchronous pub/sub instead of a library (MediatR, Rx, Godot signals)
**Status**: accepted
Requirements are narrow (deterministic order, breadth-first re-entrancy, lifetime-scoped
subscriptions) and must be engine-agnostic. Godot signals would leak the engine into core; MediatR/Rx add
async/threading semantics we don't want. ~100 lines, fully tested. See [event-system.md](../../docs/technical/event-system.md).

### ADR-004: Separate Godot projects per app, assets shared via links
**Status**: accepted; confirmed by the Phase 0 spike (ADR-043)
User-facing apps stay independent (own settings, renderer, export presets). Shared assets live once in
`EternalWars.Godot.Assets` and are linked as `res://shared`.
*Alternative considered*: a single Godot project with three main scenes (simpler asset sharing, one
import cache) that splits apps with export feature tags. Still viable if links prove painful.

### ADR-006: Text-friendly map format
**Status**: accepted
`*.ewmap.json` with terrain stored as one string per row so maps can be reviewed and merged in git.
Versioned via `formatVersion`.

### ADR-007: Code-first Godot nodes in libraries
**Status**: accepted; confirmed by the Phase 0 spike (ADR-043)
Library node classes are instantiated from code and configured through `Bind(...)`. Avoids Godot's
`res://` script-path requirement for scripts in referenced assemblies.

### ADR-014: Choices are pending decisions, not callbacks
**Status**: accepted (2026-10-15); decisions are answered by commands (ADR-036)
When a rule needs player input, it stores a `PendingDecision` in `GameState` and publishes
`DecisionRequested`. Movement and End Turn are refused until it is resolved. The core never
blocks or calls back into the UI; AI, UI and future network/replay resolve decisions the same way.
They will become commands in Phase 2.

### ADR-036: Commands only, seeded RNG, replays
**Status**: accepted (2026-10-15)
- Every player intent is a serializable `GameCommand` record (`Core.Domain/Commands`) executed by
  `GameSession.Execute`. The services' mutating methods are `internal`: front-ends, AI, tests and the
  simulator all go through commands, so nothing can bypass the log (user decision).
- `Execute` authorizes the command (the player whose turn it is on the map, or the commander of the active
  battle side), dispatches it, and appends it to `GameSession.CommandLog` only when accepted. A refusal returns
  `CommandResult.Rejected(reason)` and changes nothing; rule outcomes that are not refusals (a step into
  water) come back as `CommandResult.Outcome` (`MoveResult`, `MovementOutcome`). Services validate before
  they mutate, so a refusal never leaves half-applied state.
- `session.Start()` is not a command: every game has it.
- Randomness: `GameRandom` (SplitMix64; its whole state is one `ulong`) seeded from `GameOptions.Seed`, owned
  by `GameState` and drawn only by Domain services, in command order. Each battle forks its own generator from
  it. `System.Random` is banned from rules.
- Replays: `GameRecordDocument` (`*.ewreplay.json`, `Core.Data/Records`) = initial map + options + commands +
  final `GameStateDigest`. `GameReplay.Replay` re-executes the commands and throws if one is refused or the
  digest differs. The command hierarchy is registered for JSON in `Core.Data` (a resolver modifier), so
  Domain stays free of serialization attributes.

### ADR-041: Map format v4
**Status**: accepted (2026-10-15)
Adds hero `attack`/`defense`/`tactics`/`army` (slot, creature, count), `guardMode`, `monster` objects, a mine
`guard`, and makes chest `gold`/`experience` optional (both omitted = rolled). v1–v3 still load: their chests
keep their values as fixed values, and their heroes start without an army.

### ADR-165: Refusals, content tables and running events after the code review (ADR-036, ADR-042, ADR-115, 2026-11-10)
**Status**: implemented (2026-11-10); tested. Fixes from the code quality review.

- **Refusals** (ADR-036): a rule refuses a command with `CommandRefusedException` (Core.Domain `Commands`), thrown before anything changes;
  `GameSession.Execute` catches only that. Before, it took every `InvalidOperationException` for a refusal, so a bug (a `First()` on nothing)
  passed as a quiet refusal. `GameState.GetHero` / `GetObject` / `GetPlayer` refuse an unknown id with it. The answers to a chest, a deposit, a
  cartographer, a Pandora's Box, a witch hut and an event's army choice now find everything they need before they spend, take or clear
  anything (a deposit's price was paid before the deposit was looked up). `GameSession.CheckRefusals` (internal) compares the digest text
  before and after every refused command and fails loudly when it changed; the test assembly turns it on for every game (since ADR-239 a runtime switch),
  about 10 s on the whole run *(choice: every test game, not one dedicated test)*.
- **Content tables**: `ContentCatalogs` (creatures, heroes, buildings, artifacts; the spells are the artifact table's) is what the
  scenarios and `MapConverter.ToGameState(document, content, options)` take; the apps pass `GameContent.All`. An edited artifact table
  (`--artifacts=`) was lost for Demo Valley, Two Towns, the editor's blank maps and the 2D harness. `MapConverter` checks shrine and
  guild spells against the game's spell table, not the built-in one.
- **Creature casters** (ADR-042, ADR-120): `Caster` in `creatures.csv` names the spell table id (`Caster chaos.fireball 1`); the code's
  name table (`BattleMagic.CasterSpells`) is gone, and a caster's spell comes from the battle's spell table (`BattleState.Spells`, the
  game's), not the built-in one. `rebirth` stays the Phoenix's own ability.
- **Running map events** (ADR-115): the queue of events to run, the one running and the battle record for "defeated by" are kept in
  `MapEventState` (`Runs`, `Current`, `Fight`), not in the service; the running ones are in the digest while there are any *(a save made
  while an event waited for an answer no longer matches its old digest)*.
- **Map files without a version** are version 1 (`MapDocument.UnversionedFormatVersion`), so every older version's handling applies; a
  document made in code is still current.
- **Smaller fixes**: the AI's battle estimate cache key uses the hero's total attack and defence (with artifacts), as the fight does;
  `EconomyService.Grant` / `TrySpend` are internal; `SubscribeWhileInTree` subscribes while the node is in the tree (again if it comes
  back), and the map editor subscribes its undo line on the session's UI instead of the root, which kept every old session alive.
- **Not done**: the tests still call `session.Interactions.Visit`, `Progression.GrantStatus` / `OfferNext`, `Artifacts.Draw` / `Loot` /
  `Grant` and `Interactions.TryCollect` / `StartWeek` directly (about 55 calls in 20 files) instead of going through `Execute`.

### ADR-166: Map object kinds in registries, not type switches (ADR-013, ADR-065, 2026-11-10)
**Status**: implemented (2026-11-10); tested. From the code quality review (R5). The AI's switch is superseded by ADR-449.

- **Problem**: a new map object kind touched 9–12 places, several of which fell through silently: the digest's `_ =>` left a new kind's
  state out, `Visit` did nothing for an unknown type, and the map format needed a `[JsonDerivedType]` plus a `case` in both directions.
- **Domain**: `MapObjectKinds` registers each `MapObjectKind` with its instance type and a factory (`MapObject.Create` uses it). Each
  subclass states its own digest text (`MapObject.DigestState`, abstract, so the compiler asks for it; "" for none) and whether it is a
  pickup (`IsPickup`) or defended against a visitor (`IsDefendedAgainst`), which the move reads instead of a type list. The digest text is
  unchanged (checked against the old switch on the built-in and generated maps, and fresh instances of every kind).
- **Visits**: `MapObjectInteractionService` keeps one rule per instance type (a table, `Nothing` for objects used from a panel); visiting a
  type without a rule throws instead of doing nothing.
- **Map format**: `MapConverter.ObjectCodecs` (Core.Data) holds each type's `kind` name, document type, save and load; the JSON
  discriminators are added from it by a resolver modifier (`AddObjectTypes`, in `JsonDefaults` and the replay options) instead of 45
  attributes on `MapObjectDocument`. The names and the JSON are the same, so the format version stays 38.
- **Held together by tests** (`MapObjectKindsTests`): every kind is registered and makes its type; every type has a visit rule and exactly
  one codec under a unique name; a fresh object of every kind comes back from a map file with the same digest text.
- **Not done** *(choice)*: the AI's targets, the validator, the info sheets and the editor's inspector still switch on the type. Each has a
  safe default for a kind it does not know (no target, no check, a plain sheet, no fields), so a new kind is playable before they learn it.

### ADR-167: The large classes split along their seams (ADR-036, ADR-166, 2026-11-10)
**Status**: implemented (2026-11-10); tested. From the code quality review (R6).

- **Problem**: six classes of 1100–2000 lines each mixed several jobs, and some held copies of the same rule (five ways to heal the top
  creature of a stack, seven-way type switches over guard kinds). One change meant reading the whole file.
- **Rule**: a pure refactor of the game rules. Events, their order, refusals, `GameState.Random` draws and the digest text are unchanged;
  AI-played games on the built-in scenarios and every built-in template (two seeds each) give the same per-turn digest and event log as
  before. The map format is unchanged.
- **Map editor**: `MapEditorSession` is a facade over per-area editors (`Terrain`, `Objects`, `Contents`, `Monsters`, `Towns`, `Heroes`,
  `MapEvents`, `Players`, `Map`) sharing an internal `EditorContext` (scenario, catalog, bus, undo history, open stroke). One-value edits are a
  `PropertyEdit<T>`, which records and publishes nothing when the value is already there; the three paint tools share `PaintLayer<T>`. Edits
  that are not one value (hero type, town type, gate links, adding or removing events and players) stay their own undoable commands.
- **Map objects**: `MapObjectInteractionService` keeps the visit rules; shops, decisions (`Resolve*`), the week and map preparation, and the
  Grail are `ObjectShopService`, `ObjectDecisionService`, `ObjectLifecycleService` and `GrailService`, with rewarding visits in
  `MapObjectRewardVisits` and shared helpers in `ObjectInteractionContext`.
- **Battles**: `BattleService` is a facade over `BattleStarter`, `BattleCommandHandler`, `BattleFlow` (deployment and the AI loop both need)
  and `BattleAftermath`. The objects that guard a battle implement `IBattleGuard` (what defeat and survivors do to them) instead of two type
  switches. `BattleEngine` keeps actions and turn flow; spells are `BattleSpellResolver`, rounds and the end `BattleRounds`, and damage,
  deaths and healing `BattleWounds`, which holds the one `HealTop`, `KillCreatures` and `RollDamage`. `BattleState.NextUnitId()` makes new
  stack ids.
- **Presentation**: the combat log text is `BattleNarrator` in Core (tested). `BattleView3D` coordinates `BattleAnimationQueue`,
  `BattleFieldBuilder` (one material per colour per battle), `BattleStage` and `BattleAnimations`. The game app's `Main` keeps composition;
  status text moved to Core (`MoveOutcomeText`, `AdventureSpellPrompt`, `SaveSlotText`, `RankingText`, `TemplateFolder`), and the HUD,
  map and battle input, deployment drag and setup screens to Godot.UI (`AdventureHud`, `AdventureInputController`,
  `BattleInputController`, `DeploymentDragController`, `SetupScreenHost`). The input controllers are made per game, so an armed spell or a
  drag in progress does not carry into a loaded game.
- **Not done** *(choice)*: the map editor app keeps its own template-folder loading; `Main.Saves.cs` stays a partial of `Main` because it
  needs most of its state.

### ADR-168: A handler per spell effect kind (ADR-099, ADR-123, ADR-167, 2026-11-10)
**Status**: implemented (2026-11-10); tested. From the code quality review (R7).

- **Problem**: what one effect kind does was spread over the target checks, the resolver and the AI's valuation, each switching on
  `SpellEffectKind`; a new mechanic meant five or six edits, and the AI's value of a spell could drift from what the spell does.
- **Rule**: each `SpellEffectKind` has one internal sealed handler in `Battles/Spells/` (`ISpellEffectHandler`, found through
  `SpellEffectHandlers.For(kind)`). It holds the kind's own refusals (at three fixed points: before the aim checks, before and after
  `Affects`), which extra stacks `targets N` reaches, how the cast resolves, the AI's value of a cast (`Value(CastContext)`) and the aims the
  AI tries. Buff and Curse share `EnchantHandler`, which the damage handler also uses for damage that leaves an effect.
- **Shared**: aiming, reach and area cells, filters, immunity and resistance, and the damage plan (used by the rule and the AI) stay in
  `BattleMagic`, as do small formulas both a rule and its value read (`Missing`, `Dispelled`, `Slain`, `SacrificeYield`, …).
- **A new effect kind** is its parse in `SpellEffect.Parse` plus one handler class; a test fails while a kind has no handler or two.
- **Behaviour**: events, their order and the random draws are unchanged (AI games with 89 casts replay the same). The kind's refusal
  checks run at their fixed points, which gives the same answer for every effect the spell table can express.
- **Not done** *(choice)*: the spell table parser and `SpellEffect.IsHostile`/`TwoClicks` stay on the effect (they describe the format);
  the battle HUD keeps its two checks of `Move` for the two-click prompt, as the registry is internal to Core.

### ADR-169: Commands by handler and marker, turn phases as one ordered list (ADR-036, ADR-167, 2026-11-10)
**Status**: implemented (2026-11-10); tested. From the code quality review (R8).

- **Commands**: `GameSession` dispatches through `CommandHandlers`, one registration per command type, grouped by area
  (`AdventureCommandHandlers`, `ObjectCommandHandlers`, `TownCommandHandlers`, `ArtifactCommandHandlers`, `BattleCommandHandlers`). A second
  registration for a type throws, and a test fails while a command has no handler. A new command is its record plus one registration line.
- **Authorization**: `IBattleCommand` marks the commands that need a running battle and are checked against the side to act;
  `IHeroCommand` (`HeroId Hero`) marks those whose hero the session checks is on the map and the player's. Equip, Unequip, Assemble, Take
  Relic Apart and Appoint Governor carry a hero but are checked by their own services, with their own refusals, and are not marked;
  `MoveStackCommand` names its `FromHero` as the hero; `SetAutoCombatCommand` is allowed at any time. The markers add nothing to the
  commands' JSON.
- **Turns**: `TurnService` calls an ordered list of `ITurnPhaseParticipant`s built in `GameSession` (map events, progression, movement, mana,
  towns, caravans, economy, guards, map objects), each hook a no-op by default (`SetUpGame`, `StockFirstWeek`, `StartDay`, `StartWeek`,
  `ApplyWeekEvent`, `StockWeek`, `OpenDay`, `PrepareTurn`, `OpenTurn`). The list's order is the order of the turn. The arena stays a direct
  dependency, as its battle day replaces the whole day.
- **Subscriptions**: visibility, map events and adventure magic subscribe themselves (`SubscribeTo(bus)`), in that order.
- **Behaviour**: unchanged (events, refusals, random draws, digests; AI games replay the same).

### ADR-170: `*Rules` classes are pure queries; their changes are services' (ADR-167, 2026-11-10)
**Status**: implemented (2026-11-10); tested. From the code quality review (R9).

- **Rule**: a static `*Rules` class holds constants and queries (checks, costs, odds, offers) only. Whatever changes the state or publishes
  lives in a service that the session builds and hands to its callers. `RulesPurityTests` fails on a `*Rules` method that takes an
  `IEventPublisher` or returns nothing.
- **`TownVisitService`** (new): a hero's arrival in a town (`Enter` = governor by Stewardship, then `Visit`: the Grail building, the unique
  buildings' bonuses, the war lodge's warcries, the guild's spells and their ranks, mana after a night), `VisitBy` after a build, governors
  (`AutoAppoint`, `SetGovernor`) and `Capture`. Movement, object decisions, Town Portal, map events, `TownService` and the battle aftermath use
  it; the guard kinds reach it through `BattleGuardOutcome.Towns`. It replaces `MagicRules.Visit`/`VisitBy`, `GrailRules.RaiseBuilding`,
  `UniqueBuildings.Visit` and the static `TownService.Capture`/`AutoAppoint`.
- **Others**: `GrailService.Bury` and `VisitObelisk` (were `GrailRules.Bury`/`Visit`), `ObjectLifecycleService.PreparePrisons`
  (was `PrisonRules.Prepare`), `PandorasBoxService.Open` (was `PandorasBoxRules.Open` with 7 parameters; a won guard battle reaches it through
  `BattleGuardOutcome.Boxes`), `PlaceholderService.Resolve` (was `PlaceholderRules.Resolve`), `TownService.DrawGuilds` (was
  `MagicRules.DrawGuilds`). `CreatureBankRules.Roll` returns the rolled tier and `GuardService` fills the bank with it (was
  `CreatureBankRules.Fill`). The unique buildings' bonuses use the session's `ProgressionService` instead of a new one per visit.
- **Behaviour**: unchanged (events, refusals, random draws, digests; AI games replay the same). The game-start order is the same: placeholders,
  Grail, surplus heroes, begin, unset pickups, prisoners, object rolls, guild spells.

### ADR-171: One `ContentCatalogs` record from the apps to the generator (ADR-165, 2026-11-10)
**Status**: implemented (2026-11-10); tested. From the code quality review (R10).

- **Record**: `ContentCatalogs` holds every content table a game reads (creatures, spells, artifacts, buildings, hero roster, and also the map
  objects and terrains); `ContentCatalogs.Default` is the built-in content. `GameState` takes its object and terrain tables from it like the
  others.
- **Entry points**: `MapConverter.ToGameState(document, content?, options?, checkEvents)`, `GameSaves.Load(path, content?)`,
  `GameReplay.Replay` / `ReplayPlayer.Open(record, content?)`, and the generator's `MapGenerator.Build` / `Generate` / `GenerateBest` and
  `EditorMapGenerator.Generate` take one optional `ContentCatalogs` instead of one optional parameter per table; omitted means the built-in
  content. The apps build their record once (`GameContent.All`; the Sim tool from `--creatures`) and pass it everywhere.
- **Generator**: `GeneratedMap.Content` carries the record through every stage; no stage reads a built-in table itself
  (`ZoneLayouter`, `TerrainPainter` and `TemplateValidator` take the record too). The template editor still validates against the built-in
  tables, as it has no game content.
- **Behaviour**: unchanged with the built-in content (digests and AI games replay the same).

### ADR-172: One copy of each shared step (code review section 3, 2026-11-10)
**Status**: implemented (2026-11-10); tested. From the code quality review (section 3, duplication).

- **Joining heroes**: `HeroRecruitment.Join` (a roster hero with its experience levelled up at once, a hired one's starter stack, moving
  today or next turn) and `Return` (a retired hero hired again) replace the four copies in `TownService.HireHero`, the map tavern, prisons
  and map events. The callers still check and publish.
- **Building**: `TownConstruction.Raise` / `RaiseDwelling` are the day's build and a map event's free build alike; the rule that a guild,
  war lodge, school or unique building lets the town's heroes take it at once is written once.
- **Taking an artifact away**: `ArtifactService.Remove(hero, artifact, wornFirst)` for the Grail building, the altar and map events (a map
  event takes a worn one first, the others a carried one).
- **Battle end**: `BattleOutcome.Of` reads the outcome once; `BattleAftermath.Finish` applies it and auto combat's preview shows it, and
  the preview raises undead into the army the hero fought with (`BattleAftermath.PreviewRaised`). This fixes two disagreements: the
  preview promised experience for the arena battle, and it raised a garrison hero's undead into the hero's own (empty) army rather than the
  garrison. `BattleOutcome.KeepSurvivors` is the one survivors-into-slots step (hero, town or map garrison).
- **Battle input**: `BattleTargeting.CommandFor` / `CommandAt` turn an action into its command for the game and the 2D harness. The keys
  stay each app's input mapping (the harness keeps S for surrender; the game has the HUD's button).
- **UI**: `FormBuilder` (Godot.Shared/Controls) replaces the panels' own `Row` / `Spin` / `Options` helpers (inspector, events, conditions,
  template editor, new game, game menu); `node.ClearChildren(detach)` replaces 35 free-all-children loops.
- **Sim**: its decision answers are `TurnTimer.Default` except where it deliberately differs (witch huts and training take the first
  option, riddles and level-ups the first answer, boxes stay shut, guards are always fought). The connectivity check moved to
  `MapConnectivity` in Core.Domain (`Editing/`), next to `MapValidator` so the validator can use it; not in Core.Generation, which the
  validator cannot reference.
- **Behaviour**: unchanged apart from the preview fixes (events, random draws, digests; AI games replay the same; the Sim's self-test digest
  is the same).

### ADR-173: Caches beside what they cache (code review section 4, 2026-11-10)
**Status**: implemented (2026-11-10); tested. From the code quality review (section 4, performance).

- **Spell sums**: a stack's spells are an `ActiveSpellList` that keeps their sum (`BattleUnit.SpellModifiers`, under every `Has(status)`,
  damage roll and AI estimate) until the list changes.
- **Ids**: `GameState` keeps hero and object dictionaries by id beside its lists (and the cell index); `GetHero`, `GetObject` and
  `FindObject` no longer scan. Garrison heroes are still found through their towns.
- **AI threats**: `AdventureAi` keeps each player's visible enemy threats until the next command (only commands change the game, so the
  session's command count is the key); every candidate target and every flooded explore tile used to scout every enemy hero again.
  The 10-candidate cap still counts only safe candidates: counting every fight simulation would change what the AI picks, which is
  tuning, not a cache.
- **Views**: `TownPanel` and `HeroPanel` (29 and 24 event kinds) and the minimap refresh through a `RefreshScheduler`, once at the end of
  the frame. The minimap's tiles are an image, one pixel each, of which only the changed pixels are written again; heroes are drawn over
  it.
- **Behaviour**: unchanged (events, random draws, digests; AI games replay the same).

### ADR-174: Map format upgrades and testing safety nets (code review section 5, 2026-11-11)
**Status**: implemented (2026-11-11); tested. From the code quality review (section 5).

- **Upgrades**: an older map file's JSON is upgraded before it is read (`MapMigrations` in Core.Data `Maps`, `IMapMigration` steps, oldest
  first; each runs on files older than its `Version`), so `MapDocument` and `MapConverter` know only the current format. The steps: v5
  `tactics` → the hero's `skills`; v13 the map-wide `guardMode` → each monster's `mode`; v23 `bank.ruins` → `bank.crypt`. A file without
  `formatVersion` is v1. `MapSerializer.Deserialize` and `GameRecordSerializer.Deserialize` (a save's or replay's `map`) upgrade; a file of
  the current version is read as it is. Gone: `MapDocument.GuardMode`, `HeroPlacementDocument.Tactics`, `PerMonsterGuardModeVersion`,
  `RenamedDefinitions`. A change: the three old forms now count only in files older than their version (before, a current file with
  `tactics` or `bank.ruins` was read the old way). A version that only adds fields needs no step. Upgrading through `JsonNode` reads
  property names without case, as the serializer does.
- **Pins** (`Pinned`: a file next to the test; `EW_UPDATE_PINNED=1` rewrites it): a sample map per format version that has an upgrade step
  (the version before it, and v1) and for the current version (`Data/FormatSamples`, with every object kind), each read and saved again to a
  pinned result; the JSON shape of maps and saves (`Data/FormatShape.txt`: property names, required fields, object and command kinds, enum
  names), so a rename shows; the maps the shipped templates generate (`Generation/GeneratedMaps.txt`), whose re-pin is refused unless
  `MapGenerator.Version` changed. A new map format version needs its sample.
- **Editor undo**: `EditorUndoTests` runs every editor operation (73 cases, a reflection check that none is missing) and compares the
  map file and digest after undo and redo. It found that undoing a removal put the object or hero back at the end of its list, and a
  town's type change moved the town to the end: `GameState.RemoveObject` / `RemoveHero` return the index and the editor puts it back there.
- **Battle copy**: `BattleCopyTests` compares a busy siege battle and its `Copy()` field by field, checks that nothing changed in place is
  shared, and lists the fields of the copied types, so a new field fails until `Copy()` is checked.
- **Architecture**: `ArchitectureTests` checks every project's references against the dependency table (architecture.md).
- **Refusals**: already covered by ADR-165 (`GameSession.CheckRefusals` in every test game).
- **Test cleanup**: `TestFormat` (`Save`, `Load`, `RoundTrip`) and `TestEditor` (`Blank`, `World`) replace the inline round trips and
  editor factories; the milestone-named catalogue tests are split by object (`CartographerAndMerchantTests`, `SphinxAndWitchHutTests`,
  `RefugeeCampAndAltarTests`, `MapGarrisonTests`, `DepositTests`, `MagiWindowAndBorderPostTests`, `MapTavernTests`, …).
- **Behaviour**: unchanged for play (AI games replay the same); the editor's undo of a removal and a town's type change keep the order.

### ADR-202: Every event declares who may learn of it (ADR-193, MP-3, 2026-11-17)
**Status**: implemented. No rule, save or map format changes; the network protocol is unchanged.

- **Why**: a LAN host chose the events it passes to a client by reading their properties (`PlayerViewFeed.Shows`): an owner, heroes,
  objects, a name starting with "Battle", a hand-kept list of public events. An event naming none of them went to **every** client, so a
  new private event, or one carrying its player under another name, leaked to the other players without a test noticing. Map-script
  internals did (`MapVariableChanged`, `MapEventEnabledChanged`, `MapEventCellRemoved`, `MapEventRan` without a player).
- **Rule**: each event type carries `[SeenBy(Audience.…)]` (Core.Domain `Events/SeenByAttribute.cs`): `Everyone`, `Owner` (the player
  its `Player` / `Owner` property names), `Witnesses` (the players who see a hero it names; naming no hero, an object it names),
  `BattleSides`, `Special` (commands, questions, hero moves: `PlayerViewFeed.ShowsSpecial`) or `Nobody` (map-script internals and the
  editors' events). The host reads only the attribute; **an event without one reaches no client**, and a `Witnesses` event that names no
  hero or object at the time is not shown either.
- **Checked** by `EventAudienceTests`: every event declares an audience, an `Owner` event has its `PlayerId` property, a `Witnesses`
  event has a hero or object property, the `Special` events are the ones the host decides.
- **Classified as before**, except: the calendar and the game's end (`GameStarted`, `DayStarted`, `WeekStarted`, `WeekEventAnnounced`,
  `GameEnded`) and `SimultaneousDayConflicted` are declared `Everyone` (they already went to everyone); the map-script events above go
  to `Nobody` (no client view uses them).

### ADR-213: The scenario rules' memory is game state, and the digest has versions (ADR-036, ADR-057, ADR-058, 2026-11-18)
**Status**: implemented. No rule or map format change; saves and replays gain a field (record format 4).

- **Why**: `GameFlowService` kept what the scenario rules remember from the start (the teams that took part, the heroes there were, who sits
  in each prison a "release hero" condition names) in private fields. It was not in `GameState`, so not in the digest, a copied state or
  anything else that reads the state.
- **State**: `GameState.Tracking` (`ScenarioTracking`: `TeamsAtStart`, `Heroes` as `TrackedHero(Owner, Name)` by hero id, `Prisoners` by
  prison id; immutable, sorted by id). `GameFlowService.Begin` sets it when the game starts, `Evaluate` adds prisoners as before; the rules
  read it from the state. `ScenarioTracking.None` before the game starts.
- **Digest versions** (`GameStateDigest.FirstVersion` = 1, `CurrentVersion` = 2): `Compute` and `Describe` take a version, the current one
  when left out. Version 2 adds a `tracking` line once the game has started (a scenario not started tracks nothing, so the generator's and
  the editor's pinned texts hold); version 1 is the text as it was. A new digest field from now on goes in a new version instead of being
  written "only when present".
- **Records**: `GameRecordDocument.DigestVersion` says which version `FinalDigest` was computed with; a file without it was made before
  (version 1), so older replays and saves still check. `GameReplay.Record` writes the current version; `CheckFinalDigest` (used by
  `GameReplay.Replay` and `ReplayPlayer.Open`) checks with the record's version and refuses an unknown one like other content.
  `GameRecordDocument.CurrentFormatVersion` is 4.
- **Checked**: `ScenarioTrackingTests`. The sim's duel baseline (`--template duel --size 72 --days 40 --seed 2`) still gives
  `02E607C4B08FDC80` in version 1 (`A0F1FADCC6D8DEE4` in version 2): the rules play the same.

### ADR-214: Events tell what happened, never ask for it; the turn's end is recorded before `TurnEnded` (ADR-016, ADR-197, 2026-11-18)
**Status**: implemented. No rule, save, map or protocol format change; the order of a few events changes.

- **Why**: View Terrain and map events published `AreaRevealed`, and observatories, Magi windows, the Ruins and cartographers
  `SurroundingsRevealed`, so that `VisibilityService` would reveal the area: the events were requests, and they worked only because
  visibility subscribes first. `TurnService.EndTurn` published `TurnEnded` before it took the turn out of a simultaneous day's open turns.
- **Reveals**: `IFogRevealer.RevealArea(player, center, radius)` (Visibility; `VisibilityService` implements it: explore, refresh memory,
  publish `TilesRevealed` / `KnownObjectsChanged`). `AdventureMagicService` and `MapEventService` call it and then publish `AreaRevealed`;
  the object services call `ObjectInteractionContext.RevealSurroundings`, which reveals and then publishes `SurroundingsRevealed`.
  `VisibilityService` no longer handles either event. A LAN client's session holds the service but never reveals: it runs no rules.
- **Order**: `TilesRevealed` and `KnownObjectsChanged` now come before the reveal event instead of after it; when a view gets the reveal
  event, the fog already shows the area.
- **End of turn**: on a simultaneous day the turn leaves the open turns, joins `DoneToday` and the current player points at the next open
  turn before `TurnEnded`; the next turn (`PassTurn`, with its own events) follows it. Turn by turn, `TurnEnded` comes with the ending
  player still current, as before.
- **Rule**: an event tells of a change already made. A rule that needs another service to change state calls it through a narrow interface,
  then publishes its own event (`event-system.md`).
- **Checked**: `RevealOrderTests`, `SimultaneousDayTests.TurnEnded_ComesOnceTheTurnIsOut_OfTodaysOpenTurns`. The digests are unchanged
  (duel baseline `A0F1FADCC6D8DEE4`, sim self-test `82AE941CD62212E2`).

### ADR-215: One set of decision steps, taken in one order (ADR-016, ADR-214, 2026-11-18)
**Status**: implemented. No rule, save, map or protocol format change; the order of a few events changes.

- **Why**: asking (`PendingDecision` + `DecisionRequested`) was written by hand in five services and resolving in fifteen places, each
  in its own order: some resolvers published `DecisionResolved` before the answer's effects, some after, so a level-up the answer
  brought could be requested before the old decision was resolved.
- **Helper**: `DecisionSteps` (Decisions) with `Ask`, `TakeDecision<T>` (the pending decision of that type, else a refusal),
  `Resolve` (cleared, then `DecisionResolved`) and `RemoveObject` (removed, then `MapObjectRemoved`). The object services use it
  through `ObjectInteractionContext.Steps`; `GuardService`, `ProgressionService`, `BattleStarter`, `BattleAftermath`,
  `MapEventService` and `GameFlowService` hold one each.
- **Order**: take the decision; check the answer, a price that can be refused among the checks; a refusal changes nothing and leaves
  the decision pending. Then resolve, then apply the answer: a decision its effects open (a level-up, a battle) is requested after
  this one's `DecisionResolved`. A battle's decision lasts the battle and is resolved after its consequences, as before.
- **Changes**: `DecisionResolved` now precedes the answer's effects for the treasure chest, the town gate, training, the sphinx, the
  level-up choice and a map event's army choice. The witch hut checks that the skill can be raised before it resolves. A joining or
  fleeing guard leaves the map before `GuardJoined` / `GuardFled` ("object gone" order). A meeting publishes `HeroesMet` before its
  exchange decision is pending. A defeated player's hero with a decision pending now gets its `DecisionResolved`, so a LAN client
  drops it too.
- **Not moved**: an object replaced in place under its id (a bought deposit, a cleared abandoned mine, a retyped town) is not removed;
  a beaten monster leaves from `IBattleGuard.Defeated`, reworked by the battle guard outcome item; the editor removes through its own
  undoable steps.
- **Checked**: `DecisionStepsTests`. The digests are unchanged (duel baseline `A0F1FADCC6D8DEE4`, sim self-test `82AE941CD62212E2`).

### ADR-216: A battle guard describes its outcome; a service applies it (ADR-068, ADR-215, 2026-11-18)
**Status**: implemented. No rule, save, map or protocol format change; no event order change.

- **Why**: `IBattleGuard.KeepSurvivors` / `Defeated` ran the rules inside the map objects: a monster removed itself, a mine replaced itself
  in `GameState`, a creature bank paid its reward through the economy and drew artifacts, each through a `BattleGuardOutcome` that handed
  them the state, the publisher and five services. Entities changed state and published, against "only Domain services mutate".
- **Description**: `IBattleGuard.Survived()` (the guard won, or its attacker fled or surrendered) and `Defeated()` return a `GuardOutcome`
  record naming the object: `GuardUnchanged`, `MonsterSurvives`, `SiteGuardSurvives` (a mine's or a dwelling's stack), `TroopsSurvive`
  (a town's or a map garrison's troops); `MonsterBeaten`, `MineGuardBeaten`, `DwellingGuardBeaten`, `BankPlundered`, `BoxWon`, `TownWon`,
  `GarrisonWon`. Asking changes nothing.
- **Applying**: `BattleGuardService` (Battles; `BattleAftermath` owns it) switches on the record and mutates, then publishes, in the order
  the entities used; the winner is passed in, and outcomes that need one do nothing without it, as before. A won guard that is not an
  `IBattleGuard` gets `GuardUnchanged`. A beaten monster leaves through `DecisionSteps.RemoveObject`. `BattleGuardOutcome` is removed;
  its `KeepTroops` is the service's.
- **Checked**: `BattleGuardOutcomeTests`, and the existing battle and object tests for what each outcome does. The digests are unchanged
  (duel baseline `A0F1FADCC6D8DEE4`, sim self-test `82AE941CD62212E2`).

### ADR-219: Per-kind rules are handler classes in registries (ADR-120, 2026-11-19)
**Status**: implemented. No rule, save, map format or protocol change.

- **Why**: rules that differ by kind lived in long switches: `SpellEffect.Parse` (one method, 58 cases), the `MapEventService` action
  switch (about 25 types, plus the message-reward and place switches), `AdventureMagic.Cast`, `ScenarioCondition.Kind` (switched on in
  six places) and `MapValidator`. A new kind meant finding every switch.
- **Pattern** (as `SpellEffectHandlers`): one small class per kind behind an interface, a base class with the defaults, a static registry
  (`All`, `For`) that throws on a kind it does not know, and a test per registry that fails while any kind is missing or doubled.
  - Battle effect grammar: `Magic/Parsing/SpellEffectHeads` (per `SpellEffectKind`) and `SpellEffectWords` (the keyword table; a
    kind-bound word comes before the general one); `SpellEffectReader` keeps the cross-word checks.
  - Map event actions: `MapEvents/Actions/MapEventActionHandlers`, keyed by action type (`Apply`, `Fix`, `Describe`, `Place`; more in ADR-237).
    `AdvanceQuestAction` stays nested in `MapEventService` so its saved type name does not change.
  - Adventure spells: `Magic/AdventureSpells/AdventureSpellHandlers`, keyed by spell id; `AdventureCast` carries the cast.
  - Scenario conditions: `Game/Conditions/ScenarioConditionHandlers`, one class per kind with what it means for the game's end, its
    sentences and the validator's issue. A kind the enum does not define (from a map file) keeps the old fallbacks.
  - Map checks: `Editing/Checks/MapChecks.All`, run in a fixed order; `MapValidator.Validate` runs them.
- **Stays a switch**: `MapConverter.ToDocument` (Core.Data cannot see the handlers; it picks the stored fields) and the editor's
  `ConditionsPanel` (Godot UI).
- **Checked**: `SpellEffectParsersTests`, `MapEventActionHandlersTests`, `AdventureSpellHandlersTests`, `ScenarioConditionHandlersTests`,
  `MapChecksTests`; messages, issue order, event order and the sim digests are unchanged.

### ADR-222: The game app's policy lives in a `GameDirector`, a `ReplayController` and `GameScreens` (ADR-059, ADR-091, ADR-164, 2026-11-19)
**Status**: implemented; extended by ADR-231 (the policy `Main` still held). No save, map or protocol change.

- **Why**: the game app's `Main` held when the computer players play, when the turn timer runs and ends a turn, which colours are played on
  this computer, what a LAN host announces, the replay viewer's stepping and which screen is open. Apps hold composition and input mapping
  only.
- **Parts**:
  - `GameDirector` (Core.Domain, Game): built per shown game from the session, a `LocalSeats` and whether it is watched. It owns the
    `AdventureAi` and the `TurnTimer` (neither in the replay viewer, nor for a session following a LAN host) and answers once a frame:
    `RunClock` (the clock stands still while computer moves are shown or the game is paused; a time that is up ends the turn unless a
    screen here holds a timed colour played here; a clock shown from elsewhere gives its warnings), `TakeTurnToShow` and `PlayComputer`
    (not while a screen holds the game, while paused, or, where battles are played elsewhere, during a battle). `PlaysHere`,
    `PlaysElsewhere` and `Viewer` say whose game this screen shows.
  - `LocalSeats` (Core.Domain, Game): the colours played elsewhere, the pause, how the timer's commands run, where its clock goes, a clock
    shown from elsewhere, and whether the computer waits for battles. `LanSeats.Of(GameHost)` and `LanSeats.Of(GameClient)` (Core.Network)
    make a host's and a client's. `LanAnnouncer.Describe` is what a host announces.
  - `ReplayController` (Core.Data, Records): over a `ReplayPlayer`, playing or paused (the end pauses it), the speed, the viewer's eyes,
    the moments at a turn's start and on a battle's result, seeking, skipping a battle and playing one on; `Advance` says what a frame did.
  - `GameScreens` (Godot.UI): the setup layer and its Escape, the F10 menu and the placing of its button, and the swap between the map and
    the battle scene (the chat of a LAN game moving with it).
- `Main` builds the views, passes them on and maps input. The AI's construction, the timer's ticks and the commands they give come in the
  same order as before.
- **Checked**: `GameDirectorTests`, `LanSeatsTests` and `ReplayControllerTests`; the duel baseline still gives `A0F1FADCC6D8DEE4` and the
  sim self-test `82AE941CD62212E2`; the game's smoke frames compared before and after.

### ADR-223: The town and hero screens are sections; the inspector has one section per object type (ADR-046, ADR-191, 2026-11-19)
**Status**: implemented. No rule or map format change; the screens look and read as before.

- **Why**: `TownPanel` (about 800 lines) rebuilt the whole screen on any of 28 events, `HeroPanel` on any of 25, and `InspectorPanel`
  (about 800 lines) was one switch over the object types that rebuilt at once after every edit. The same owner drop-down was written five
  times, and colours and widths were literals in each panel.
- **Parts** (Godot.UI):
  - `ScreenSection<TSubject>` (Hud): a part of a screen with its own `RefreshScheduler` on one of its controls and its own events; it
    rebuilds alone, once a frame, and only while the screen shows its subject. The screen lays the sections' controls out and rebuilds them
    all when it opens and on the events that change what it shows at all.
  - Town screen (`Hud/TownScreen`): `TownHeaderSection`, `BuildingTreeSection`, `DwellingsSection`, `GovernorSection`, `TownArmiesSection`,
    `CaravanSection`, `TransformerSection`, `BlacksmithSection`, `TavernSection`. The whole screen: owner, decision asked or answered, turn,
    building raised or downgraded, governor (every price). The picked stack and the ticks stay the screen's; the transformer keeps its own
    choices.
  - Hero screen (`Hud/HeroScreen`): `HeroHeaderSection`, `HeroStatsSection`, `HeroSkillsSection`, `HeroArmySection`,
    `HeroArtifactsSection`, `WarMachinesSection`, `SpellBookSection`, `AdventureSpellsSection`. The whole screen: turn, hero defeated.
  - Inspector (`Editor/Inspector`): one `InspectorSection<T>` per map object type in the `InspectorSections` registry (a second section
    for a type throws when it is built; a type without one shows only its caption, as fields stay optional for a kind), `HeroInspector`
    for heroes, and `InspectorForm` for what they share (the edits, a garrison's rows, an event link). It fills again once a frame after
    `UndoHistoryChanged`.
- **Helpers**: `FormBuilder.AddOwnerChoice` (no owner first, then the players); `UiTheme` tokens for text tints (`TextCaution`,
  `TextQuiet`, `TextDone`, the building states, `TextRefusal`, `IssueError` / `IssueWarning`) and the screens' and inspector's widths and
  slot sizes. Drawing colours (the battle board, the template graph, the puzzle) stay with their drawing code.
- **Checked**: build and tests; the smoke scenarios that show the town screen, the hero screen and the inspector, frame by frame before and after (PNG): the same pixels wherever the new game's random seed, the pointer and the computer's turn are the same.

### ADR-224: The sim tool's commands are classes with strict options; saves stream to disk and list from their label (ADR-034, ADR-058, 2026-11-19)
**Status**: implemented. No rule, save or map format change; the sim's output and exit codes for valid command lines are unchanged.

- **Why**: the sim's `Program.cs` held every command in 1,100 lines, and its option reading ignored a typo (`--day 5`), a missing value and a
  bad one (`--runs x` ran with the default). Saves were built as one string before being written, and the save menu deserialized every
  save in the folder, map and commands included, to show its label.
- **Parts**:
  - Sim commands (`tools/EternalWars.Tools.Sim/Commands`): one `SimCommand` class per command (`BattleCommand`, `RecordCommand`,
    `ReplayCommand`, `PlayGameCommand` for `game`, `MapsCommand`, `TownsCommand`, `AiCommand`, `CreaturesCommand`, `LinesCommand`,
    `LayoutCommand`, `GenerateCommand`, `ExportCommand`, `FairnessCommand`, `SelfTestCommand`) naming its positionals and options;
    `SimContext` carries the content and the AI weights; `SimGames`, `DemoGame`, `Fights`, `FightLog`, `TurnProfile` are shared.
  - `CommandLine` parses strictly: an unknown option, a missing value, a bad value (not a number, below the option's minimum, not one of
    its choices), an option given twice, a missing or extra positional or a missing required option is `error: ...` naming the option and
    listing what the command takes, exit code 2. `--creatures` and `--weight` are taken from anywhere; `--weight` only for `game`, `maps`
    and `selftest`; `game` refuses `--map` with `--template` and `--size`/`--players` without it.
  - `GameRecordSerializer.Save` writes through a `FileStream` as it serializes (`Write(record, stream)`): the same bytes as before
    (UTF-8, no byte order mark), still to a `.tmp` file moved into place.
  - `GameRecordLabel.Read`: a `Utf8JsonReader` pass over the file a buffer at a time that takes the map's name on the way, steps over the
    map and the commands without building them and stops after the `save` object. The format keeps the label after the commands (no
    format change: every file reads as before); a save whose commands no longer load still lists, and loading it reports the error.
    `GameSaves.List`/`ListReplays` use it; a file whose JSON breaks before the label is listed as unreadable.
- **Checked**: `SimCommandLineTests` (the tests reference the sim project), `SaveFileStreamTests` (same bytes as the text, a 100,000-command
  save, labels cut at any buffer size, damaged commands, a file cut after its label, unreadable files, a version 1 save with a byte
  order mark); the sim digests and the output of every command compared before and after (times aside).

### ADR-231: The game app's remaining policy moves to core: autosave, rematch, a save's seats, LAN rules, replay recovery, the map's focus (ADR-222, ADR-226, 2026-11-19)
**Status**: implemented (2026-11-19), the roadmap's "Code health" item; extends ADR-222. No rule, save, map or protocol change.

- **Why** (the refactoring close-out, ADR-226): after ADR-222 the game app's `Main` still decided when to autosave, built the rematch,
  set a loaded save's colours going, held the LAN lobby's and the game list's rules, recovered a replay that diverged and chose where the
  camera goes. Apps hold composition and input mapping only, and none of it was tested.
- **Parts** (engine-free, each with its tests):
  - `AutosaveSchedule` (Core.Domain, Game): once a game has started, then after the command that began each turn; never in the replay
    viewer nor on a session following a LAN host (`AutosaveScheduleTests`).
  - `MapFocus` (Core.Domain, Game): the computer hero followed when it starts walking in sight (once, until another walks or a turn
    starts; the replay viewer follows every hero on either level), a map event's place, the selected hero teleported to another level,
    the hero selected when a turn is shown and when the selected one is defeated (`MapFocusTests`).
  - `GameRematch` (Core.Data, Records): the start map with the finished game's options and a new seed; a LAN host's keeps who plays each
    colour. The front-end draws the seed as the new-game screen does: a new game's seed is not a rule's randomness.
  - `SavedGameStart` (Core.Data, Records): whether a save asks who plays (more than one person still in it), the colours handed to the
    computer by command, and a simultaneous day loaded on one computer going on turn by turn (`SavedGameStartTests`, also the rematch).
  - `LanAddress`, `LanListing`, `LanAccept` (Core.Network): an address typed to join, a found game's line and whether it can be joined, who
    plays a lobby's colour and whether it can be taken (`LobbyState.Open` uses the same rule), and where a hosting computer's new connection
    goes (`LanRulesTests`).
  - `ReplayController`: `Advance` takes `ReplayViews` (the menu, heroes' steps and a battle's animations hold it; a result stays its
    moment); a diverged game is put back where it was on a new session, paused, before `Diverged` is returned; `CanPlayFromHere`
    (`ReplayControllerTests`).
- `Main` asks these and moves the views; what it shows and the order of commands are unchanged. The 37 game smoke scenarios pass after it.

### ADR-232: Code health: Continue falls back to a save that loads, the events panel refreshes once and while shown, every AI tuning number is a weight, leftover cleanups (ADR-220, ADR-224, ADR-226, 2026-11-19)
**Status**: implemented (2026-11-19), four of the roadmap's "Code health" items; extends ADR-220. No rule, save, map or protocol change;
the AI plays as before.

- **Continue** (ADR-224 lists saves from their labels alone, so a save whose commands no longer load still offered Continue):
  `GameSaves.LoadNewest` loads the newest save that loads, passing over newer ones whose label reads but whose game does not, and names
  them (`SkippedSave`, `SaveSlotText.Skipped`) on the status line or the saved-game screen; when none loads, the save menu opens and says
  why. Files whose label cannot be read never offer Continue. `GameSaves.TryLoad` is the one place that turns a load's exceptions into a
  reason (`ContinueSaveTests`).
- **The editor's events panel** rebuilt itself whole for every `UndoHistoryChanged`, one deferred call each, also while another tab was
  shown, and ran the validator twice a rebuild. It refreshes through a `RefreshScheduler` (once for a burst of edits), and
  `RefreshScheduler.OnlyWhileShown` holds a refresh while the view is hidden, running it once when it shows again; the validator runs once a
  rebuild.
- **AI weights**: the tuning numbers left inline in `TargetValuer`, `TownManager`, `DecisionResponder` and `AiContext` are `AiWeights`:
  `PlausiblePercent` (70), `ArtifactValue` (800), `ArtifactScoreValue` (80), `BankArtifactValue` (1500), `ChestValue` (1500),
  `BoxCreatureShare` (0.85), `TroopsTripPercent` (60), `TroopsTripShare` (0.3), `TroopsTripFloor` (1000), `TrainingCushion` (3000),
  `KeptGoldPart` (3: a third of the gold kept), `CartographerGoldTimes` (3), `BuildGoldDays` (3), `BuildResourceDays` (7), `MostHeroes` (4).
  Comparisons that were on integers stay on integers (a percent), so the defaults decide exactly as the literals did. The expected values of
  objects' rules (a training site's, a buff's, a loot site's worth in gold) stay in `TargetValuer`: they translate a rule, they are not
  tuned. `AiWeights.With` refuses a negative value.
- **Cleanups**: a "release hero" condition's prison is tracked by its handler (`IScenarioConditionHandler.Track`), not by a kind test in
  `GameFlowService`; the handler interface's comment names the validator's rules check. The game app's views and handlers hold the game's
  `GameDirector` itself, so a callback after `LeaveGame` no longer dereferences the cleared field. The map chat's place and ground are
  `UiTheme` tokens, set by `ChatPanel.OverTheMap`.

### ADR-236: A LAN client's view writes move the change stamp; a player's sight is handed out as a copy (ADR-205, ADR-218, ADR-226, 2026-11-19)
**Status**: implemented

- **Change stamp**: `GameSession.ChangeStamp` (ADR-205) counted commands, events and hero moves, but a LAN client's state changes through
  its `IViewSink` (ADR-218), which does none of these. A route cached by `HeroMovementService.FindPath` could then outlive the host's write
  that changed the map (the hover preview showing a route through a hero that just arrived). The sink now counts its writes, and the stamp
  adds them.
- **Sight**: `FogOfWar.SightOf` returns a copy of the player's tiles in sight, not the live set, so no reader can see it change under it
  or cast it back and change the fog. Its one hot reader, `PlayerViewFeed`, reads it once a send.
- Tests: `ViewWritesTests`.

### ADR-237: A map event action's handler tells what the action holds, its editor line and its worth to the AI (ADR-219, ADR-226, 2026-11-19)
**Status**: implemented. No rule, save, map format or protocol change.

- Domain switched on the map event action type outside its handlers (ADR-219) in three places: `MapEventTree` (the lists, conditions and
  expressions an action holds), `MapEventText` (the editor's line) and the AI's event worth (`TargetValuer`). A new action had to be added
  to each, and nothing failed when one was missed. They are now members of `IMapEventActionHandler`:
  - `Lists`, `ListNames`, `WithLists`: the action lists an action holds, their names in the editor, and the action with them replaced
    (`MapEventTree.Actions` and `MapEventTreeEdit` use them).
  - `Conditions`, `Expressions`: the action's own conditions and expressions (the tree walks flatten them).
  - `Line`: the editor's line (`MapEventText.Describe(action)`), abstract, so every handler has one.
  - `Worth`: the action's worth to the AI in gold and whether it ends the event. The handler prices it through `IMapEventValuer` (the
    event's hero, town and player, expressions at their averages, conditions, the worth of nested actions, a battle's estimate and an
    artifact's value), which the target valuer implements. The numbers are as before.
  - `IsReward`: whether the action gives or takes something (else it steers the event); the arena's preparation-day look at a quest lists only rewards.
- `MapEventActionHandlersTests` checks every handler against its action's fields: a reward with an amount draws it in `Fix` (a
  message's line would otherwise show the formula); a handler overrides `Expressions`, `Conditions` and the list members exactly when its
  action holds an expression, a condition or action lists.
- The checks that look for particular actions (`MapEventChecks`, `MapEventRules.Problem`, the editor's event rename) stay where they are:
  they ask about a few actions, not every type.

### ADR-238: Map-event answers take their decision through the decision steps; a Pandora's Box queues its hero event itself (ADR-215, ADR-226, 2026-11-19)
**Status**: implemented. No rule, save or map format change. `PandorasBoxOpened` loses a field, so the LAN schema hash (ADR-229) changes.

- **Answers**: `MapEventService.Answer` and `ChooseArmy` take their decision with `DecisionSteps.TakeDecision<T>`, then the run waiting for
  it. Either missing is refused with the same words as before, and the decision stays pending. These were the last two answers that
  checked the decision by hand.
- **The box's event**: `PandorasBoxService.Open` queues the box's hero event itself, through `MapEventState.QueueHeroEvent`, right after
  `PandorasBoxOpened` and before the box's experience. A hero stepping onto an event cell queues its event the same way.
  `PandorasBoxOpened` reports only what the hero got: it no longer carries the event's name, and `MapEventService` no longer subscribes
  to it. The event still runs once the experience and its level-ups are dealt with.
- **Checked** (`MapEventLoopTests`): a map-event answer or army choice sent while a box's question is pending is refused and leaves the
  question pending; a box's event runs after the level-up its experience brings.

### ADR-239: Code health: every smoke scenario has a seed of its own, the refusal check is a runtime switch, map objects hand out read-only collections (ADR-165, ADR-226, ADR-235, 2026-11-19)
**Status**: implemented. No rule, save or map format change. Field names in three map objects change, so the LAN schema hash (ADR-229)
changes.

- **Smoke seeds** (extends ADR-235): `tools/smoke-godot.ps1` passes `--seed=<n>` to every scenario: the entry's `Seed`, else a 32-bit
  FNV-1a hash of the scenario's name. So every new game, random map and battle in the suite is the same on every run. Renaming a scenario
  changes its seed. `-Seed <n>` plays every scenario with that seed instead, to look for a failure under other battles. A failed
  scenario's line names its seed.
- **`game-battle-control`**: no longer fails. Its own seed, seeds 1 to 6, and two full runs (54 scenarios, 8 side by side) all reach
  Surrender at frame 184, and two runs of its seed wrote the same battle log. The failure was a battle a drawn seed happened to give;
  with fixed seeds it cannot come and go between runs.
- **Refusal check** (amends ADR-165): `GameSession.CheckRefusals` was a static that tests set; now it is read once from the runtime switch
  `EternalWars.CheckRefusals`, which the test project sets in its runtime config (`RuntimeHostConfigurationOption`). Nothing can turn it on
  or off while games run, and the module initializer `TestSetup` and ten `CheckRefusals = true` lines in tests are gone.
  *(Choice: it stays one value for the process rather than a setting per session. Sessions are also made inside core, by a replay or
  a LAN host playing a day again, and each would have to pass it on.)*
- **Read-only collections**: `Cartographer.Buyers` (`IReadOnlySet`, changed by `Sell`), `ArtifactMerchant.Stock` (`IReadOnlyList`,
  changed by `Restock` and `Sell`) and `SkillSchool.Lessons` (`IReadOnlyDictionary`, changed by `SetLessons`), the last one found on
  the way. `MapObjectCollectionsTests` fails for any map object property whose type is a collection that can be changed.
- **Not done**: typed content ids (large, its own job) and `InfoSheets` lines as data, not English text. That needs a decision on how
  text is localised (keys, the English table, plurals), and it touches about 160 lines of text and the tests that read them.

### ADR-243: Code health: creature, spell, artifact and building ids are types of their own (ADR-226, ADR-239, 2026-11-19)
**Status**: implemented. No rule, save, map or LAN format change: the files and messages are the same byte for byte (the pinned samples and
the JSON shape did not move). The LAN schema hash changes (the field types it hashes).

- **The types** (`Common/ContentIds.cs`): `CreatureId`, `SpellId`, `ArtifactId` and `BuildingId`, each a `readonly record struct` around the id's
  string with an ordinal `CompareTo`, sharing `IContentId<T>` (`Value`, `From`). One kind cannot be passed where another is wanted.
- **Conversions**: a string turns into an id without a cast (the content tables, files, editor choices and the literals and `BuiltIn*`
  constants in code and tests, which stay `const string`); an id turns into a string only through `.Value`. *(choice: implicit from string
  keeps the change small and literals readable; what it buys is that kinds no longer mix.)* A `null` string must not reach an id: with
  nullable warnings on everywhere (and errors in the core), the build shows any such conversion; `cond ? null : id` needs a typed
  `(CreatureId?)null`.
- **Files and messages**: `ContentIdJsonConverterFactory` writes an id as its string, as a value and as a dictionary key; `StateCodec` treats
  an id as a scalar string. The format pin shows an id as `String`.
- **Where ids are typed**: the definitions (`CreatureDefinition.Id`, `UpgradesTo`, `SpellDefinition.Id`, `ArtifactDefinition.Id` and
  `Pieces`), the catalogs' lookups, armies and stacks, towns' buildings, dwellings, stock and guild spells, a hero's spells, artifacts and
  preferred creature, commands, events, decisions, map objects, map event actions that name one kind, the editor's calls, the campaign's
  carried heroes and the map documents' fields.
- **Left as strings** *(choice)*: the map's bans (one list helper for four kinds), a quantity's id in map events (resources, skills and
  more), a map event's build action and a template's start buildings (a building or a creature line), a hero status's source, creature
  caster parameters and artifact effect targets (free-form), and the editor's choice lists (the UI edge, converted back on the call).
- **A value type is never null**: `FirstOrDefault()` over ids gives an empty id, not null, so `… FirstOrDefault() is { } x` always matches;
  such code selects `(TId?)` first. Three places were found and fixed this way (the relic-scroll check, a relic's missing piece, a town's
  first dwelling in the editor's checks).
- Skills, roster heroes, town types and map object definitions keep string ids for now.

### ADR-431: Code health: a defeated player's garrison heroes leave, undoing a hero type keeps its spells, the AI's return-blow estimate is the engine's, user files are written whole (ADR-226, 2026-11-29)
**Status**: implemented (2026-11-29), Phase 0 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (B1, B2, B3, B5).
No save, map or protocol change.

- **Defeat** (B1): a defeated player's heroes in town garrisons leave with its heroes on the map (`GameFlowService.Defeat` walks
  `AllHeroesOf`): the town's garrison hero is cleared and `HeroDefeated` published, before the town turns neutral. A player beaten by a
  condition, a deadline or a script while holding a garrisoned town left its hero inside the neutral town.
- **Editor undo** (B2): "make hero a roster type" also sets the spell book and the spells (a mage's specialty spell, ADR-071); the undo
  snapshot keeps them, and both ways publish `HeroSpellsChanged`.
- **Battle AI** (B3): `BattleAi.RetaliationLoss` asks `Retaliation.StrikesBack` / `ShootsBack` / `AnswersFirst` (ADR-314) and halves the
  blow of a blinded or terrified stack as the engine does (ADR-123); it counted those as never striking back. A unit no longer waits for
  an own stack's free hit on a **blinded** target (`WaitsForAFreeHit`): any hit wakes it, so the free hit first turns the half return blow
  into a whole one. Without that, Shadow Mistresses with Dark Raiders against Pikemen and Monks fell from 74.8 % to 32 % won (400
  `sim battle` runs). With it: the 18 A/B games (duel, ffa-4, 2v2; seeds 1–6; 60 days) end as before in 17, the 18th won by the same
  team on the same day; `sim battle` win rates unchanged on four matchups, and within 2 battles of 400 with `--spells`.
- **User files** (B5): `AtomicFile` (Core.Data) writes beside the target, flushes and moves over it, deleting the part file on failure.
  Maps, templates, stamps, campaigns, zone presets, settings, the ranking, the editors' session marker and game records write through it;
  a test fails on any `File.WriteAll*` in the core.

### ADR-432: Code health: the LAN host checks what a client sends, the review's reported faults confirmed and fixed, work counters for the baseline (ADR-226, ADR-431, 2026-11-29)
**Status**: implemented (2026-11-29), Phase 0 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (B4, the reported
items, the counters of the baseline). No save, map or protocol change; the AI plays differently (ThreatMap). The event bus's
"fail fast" is superseded by ADR-446.

- **LAN host input** (B4): a message the host reads from a client holds what its type says: `NetSerializer` reads it with
  `RespectNullableAnnotations` and `RespectRequiredConstructorParameters`, a field that may be null being optional (a null is written as no
  field), so a join without a name or a command without one cannot be read and the link closes (ADR-203). A client reads what its host sends
  as save and map files are read (the host's map may come from a file read leniently, a player without a name), so it can still join; the
  host's end of a link knows it reads a client (`TcpGameListener`, `LoopbackConnection.Pair`'s host end). The game host cleans a joining
  player's name as the lobby does (`ChatText.Clean`, else "Player"): a seated client always has a name, and a nameless one no longer leaves
  its colour looking free. `GameHost.Poll` handles each message inside one boundary: a failure closes that client's link with the reason
  (its colour waits for a player, the chat says why) and the poll goes on with the other links and the views. A failure inside
  `GameSession.Execute` is not caught: the game may be half changed and its record would no longer replay it, so it goes on up like any
  other bug of the rules (`GameSession` catches only a rule's refusal).
- **The reported items**, each with a test:
  - `UndoHistory.Undo` moves the position once the step is undone, as `Redo` does: a step that throws stays applied in the history.
  - `ObjectCheck` reports every problem of a mine, a garrison and a prison, not the first one only.
  - `EntryEditor` refuses an entry whose definition is not of its placement's kind (a dwelling entry that is not a dwelling, an artifact
    entry that is not a pickup); a set-up refused after the object is placed (a bug, given the check before) throws instead of passing for a
    placed entry; the step is recorded as far as it went and undoes like any other.
  - `ArtifactService.Remove` publishes `ArtifactLost` and `HeroArtifactsChanged` for every caller (the altar, a map event, the Grail
    building), so every view of the hero refreshes; an altar's sacrifice published only the second, which the hero screen does not hear.
  - The map view redraws a flag on every owner event of a map object, the garrison's and the town's too (a source test lists them).
  - The editor's Players tab gives the same players' controls their values in place on each undo step instead of building the rows again:
    the spin box being clicked keeps its focus and its held arrow.
  - The AI's `ThreatMap` stops an enemy's day of reach at a border post it has no key for and a Quest Gate whose quest it does not meet
    (as the path finder does), and works the reach out again once an object leaves the map (a guard beaten opens the way). It reads the
    enemy's real keys and quest (not what the AI has seen), as the path finder would for that enemy: accepted, the gates being few and
    their keys a small leak. The object count is the cache's key, so an object built and one taken in the same turn leave the reach as it
    was until the next turn: a stale estimate, never a rule or digest difference. The 18 A/B
    games (duel, ffa-4, 2v2; seeds 1–6; 60 days) end with the same winner on the same day, 8 with the same digest; the armies at the end
    are 11 % stronger in all (the AI shied away from danger that could not reach it).
  - Confirmed and left: the event bus drops the queued events after a handler throws (by design, "fail fast" in the event system: a throwing handler is a bug and
    fails loudly). A remembered object's caption reads the live object (it vanishes once the object is gone, out of sight); the fix needs
    the memory to keep what the caption shows, left to Phase 3. Not confirmed: the Victory and loss tab keeps its spin box and check boxes
    on an undo step (it rebuilds only the condition rows).
- **Counters** for `sim game --profile`: `WorkCounters` (Core.Domain, per thread) counts the AI's target lists and their targets, the full
  refreshes of a player's object memory and the caravans' route searches.
- **Also** (the review of ADR-431): `AtomicFile` opens the part file before its `try`, so a part file another writer holds is not deleted,
  and a failed clean-up no longer hides the write's own failure; the in-place write scan also finds the async, append, `File.Create`,
  `StreamWriter` and `FileMode.Create` forms.

### ADR-436: Code health Phase 1: cheap wins that change no result (ADR-226, ADR-431, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 1 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (the core
items: AI, turn, battle, generation; the UI, Godot and editor items are still open). No save, map or protocol change, but the LAN state
schema hash (ADR-218) changes with the creature definition's new field: host and client must be the same build, as always.

- **The rule:** each change keeps every digest, every battle and every generated map. Checked against the commit before on a fixed set:
  30 AI games (duel, ffa-4, 2v2 seeds 1–6 at 60 days, fog games, three-crowns, six-banners, ffa-8 and deep-roots at 144²), 24 generated
  maps over all templates (144², dense, twin-vales-large), 10 seeded `sim battle` runs with and without spells, `sim selftest` and
  `sim maps`. A cache that could be filled at a different moment is filled at the same one (the threat map's reach).
- **AI** (P1, P2, P6, P7): `TargetValuer` walks only the object kinds its target switch values, lowest id first, the list kept until an
  object is added or removed; a tile's guards are worked out once for its check and its value; the gate's town, the hill fort's gain and
  the factory's wants once a list; the targets tried are the best `CandidatesChecked + FightsChecked` picked by a heap, in the old order
  (value for distance, level, row, column, then the list's order). `Explore` tests for unknown ground before the danger, on reused
  buffers, asking the threat map once where it first did. `GameState.MapHero` (a map hero by id) and `ObjectsById<T>` (cached, lowest id
  first) replace scans and sorts at about 60 sites; `GetPlayer` is a loop. The value judgments left in `TargetValuer` are `AiWeights` at
  their values (37 more weights: visits, loot artifacts, monsters, dwellings, keys, carrying, the loss taken against towns and heroes); the
  loot rules' chances and averages stay beside them. A map dwelling's purchase spends what `KeptGoldPart` spares, as a town's does
  (the same third at the default; with another value the AI buys differently there, so a run with that weight set changes).
- **Turn** (P4, P5): a caravan search stays within its reach (`MaxReach`, a square of 75 tiles) on reused buffers, one search a town for
  its dwellings and providers, one for a route; a caravan on its way still finds its route without the bound (a bound there would turn
  it back, a rule change). A town type's lines are worked out once a creature catalog (kept beside it, so the catalog's fields and the
  LAN schema stay).
- **Battle** (P8, P10, P11): a creature's capabilities as bits besides the list; cover traced once a shot without allocating; a free
  placement checked without building the whole clearance; the side controlling a stack kept beside its spells' sum.
- **Generation** (P12): a zone layout lists each zone's tiles once (a mirrored zone's in its old order); the fillable ground of a zone is
  updated pile by pile instead of worked out again.
- **Measured** (Release, alternating with the commit before): AI turns about 10 % faster (ffa-8 144² 36 → 33 ms, deep-roots 43 → 40 ms;
  the counters unchanged but caravan searches, 726 → 576 on the baseline game); a 256² ffa-8 generated 25–40 % faster (about 11 → 8 s);
  spell-heavy battles 10–15 % faster.

### ADR-438: Code health Phase 1, UI and editor: views refresh once a frame and not while hidden, the editor's selection by id (ADR-223, ADR-436, 2026-11-30)
**Status**: implemented (2026-11-30), the UI and editor items of Phase 1 in the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md)
(the Godot items still open). No rule, save, map or protocol change.

- **Hero list and HUD** (P18): one shared set of the events that change what a hero shows (`HeroDisplayEvents`), on a
  `RefreshScheduler` for both, so a hero's ten-step move refreshes them once a frame instead of ten times. The hero list keeps its
  entries by hero: a refresh updates gauges, tint and pressed state in place and redoes the portrait and label only when they change;
  only a hero added or gone makes or frees an entry. Closing End turn's question stays immediate.
- **Editor panels** (P20): General, Players, Victory and loss, Bans, Week events, Rumours and Texts refresh through a scheduler with
  `OnlyWhileShown` (History and the inspector too): once a burst of edits, and when shown again. `PlayersPanel` keeps the rows of the
  players still there; `ConditionsPanel` rebuilds its rows only when the conditions change. A panel that read its own rows right after
  an edit (Texts) reads the scenario instead. Fairness, Problems (the status bar's count), Overlays (drawn on the map while hidden) and
  the minimap already coalesced and stay as they are.
- **The question card** (P21) refreshes once a frame, so a quick combat no longer rebuilds it every round.
- **Editor selection and moves:** `EditorContext.Object<T>` looks the object up by id; a move's check holds the moved objects and heroes
  in sets, its shift finds their indexes in one pass, and the selection's event names are a set. Order, events, undo and refusals as
  before. On a 252² map with 6,889 chests selected: Select All 1.1–1.6 s → 0.1 s, a drop about 1 s → 0.3 s.

### ADR-439: Code health Phase 1, Godot: overlays on kept MultiMeshes, replaced meshes freed, the pick range kept, hidden levels wait, map view events while in the tree (ADR-308, ADR-438, 2026-11-30)
**Status**: implemented (2026-11-30), the Godot items of Phase 1 in the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md);
with ADR-436 and ADR-438 Phase 1 is done. No rule, save, map or protocol change; what is drawn is the same.

- **Selection overlays** (P23): each kind of mark (brush, move, selection, handles, links, paste ghost) is one `MultiMeshInstance3D` made
  once, with one mesh and material a colour; a mouse motion rewrites its transforms into a reused buffer instead of freeing and making
  nodes, meshes and materials.
- **Chunk meshes** (P24): a ground chunk's, the apron's or a road or river chunk's replaced `ArrayMesh` is freed at once, as the town
  scene's are (ADR-308), not left to the collector on every height or road stroke.
- **Pick range** (P25): `MapSpace` keeps each level's height range; a height edit (`GroundHeightsChanged`) or a view rebuilt (resize,
  crop, shift) forgets it, a size change reads it again.
- **Hidden levels** (P26): the fog of a hidden level keeps its fades but uploads its mask when shown; clutter builds a hidden level's
  marked squares when it is shown (`IsVisibleInTree`); both on reused buffers.
- **Map view events:** `WhileInTree(add, remove)` subscribes to `MapViewContext`'s C# events while the node is in the tree, again after
  it re-enters, as `SubscribeWhileInTree` does for game events; it replaces the hand-written blocks. `HeroView` takes `HeroMoved` once.
- **The review's notes on ADR-438:** the hero list lists again after the app selects a hero (the viewer taken over when a replay is
  played on changes whose heroes are listed with no game event); the question card answers only the question it shows, so a second
  press in the frame its question went answers nothing.
- **Checked** with the smoke scenarios against the commit before (frames compared): `game-town-open`, battles, the hero list and HUD,
  question cards, replay play-on, hot-seat, the editor's tools, heights, selection, move and paste, resize, layers, minimap and settings.
  The frames differ only by the run-to-run shimmer of the frames' rims and the pickups' new models (ADR-437).

### ADR-440: Code health Phase 2, algorithms: memory by object, searches kept by what they read, the generator's flags grid, the LAN feed by dirty pieces, views by parts, nothing blocking the frame (ADR-031, ADR-223, ADR-436, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 2 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md). No rule,
save, map, record or protocol change: every digest, battle result, generated map and byte sent to a LAN client is as before.

- **Object memory** (P3, P29): an object's event (removed, placed, changed, a garrison's flag) re-reads that object for each player; an
  owner's or a hero's change re-reads only the tiles that came into sight and the flagged object. The full look stays at the game's
  start and for an area shown for good. Remembered objects gone from the map are kept in a set fed by `GameState.RemoveObject`, so a
  step no longer walks every remembered object. Each player's memory indexes the cells its objects cover (`ObjectMemory.At`: a body
  before an entrance, of several the lowest id), which the cursor and the information window read; the map view's captions keep
  their own index (the editor has no viewer). Full refreshes in a 45-day fogged ffa-4 game: 481 → 1.
- **Battle searches** (P9, P10's rest): the reach cache keeps each search under its whole key (`ReachKey`), so a unit or a look-ahead
  copy that would read the same things gets the kept result; copies share the battle's cache. `ApproachSteps` is kept the same way
  (`ApproachKey`: field, footprint, side, structures, obstacles, blocking zones, targets). Spell battles 27–39 % faster (searches in
  the spell bench 25,957 → 7,039). Remembering "nothing to cast" per side and round was not done: it cost about 10 ms in 200 battles.
- **Generator** (P13, P14): one flags word per tile and level (occupied, entrance, free, road, river, passage, path, clearing, mouth);
  the public sets stay, in their order. The treasure stage updates each zone's fillable ground from a change log instead of rescanning
  per pile; mouths' spacing on a marked grid; neighbours in the frame's fixed order; scenery bucketed by terrain once. The
  distance-to-path field was not needed (the per-mouth search runs at most 17 times a map). Maps byte-identical (version 21); a 256²
  ffa-8's stages about 6–8 s → 3.6–4.2 s.
- **Network** (P15–P17): the view feed looks again only at the pieces an event or command names, the tiles whose sight changed,
  changed memory and new pieces; any other event, a turn, day, week or battle makes the next update look at everything. Heroes carry
  the shared move count (`GameState.HeroMoveCount`), so a move looks at every shown hero again. The codec caches scalar kinds and
  shapes and compiles setters and adders; a record loads from one read of its bytes. Feed polls in an AI game 2–3.3× faster.
- **Godot** (P19, P22, P27, P28): the town screen's parts and windows refresh each on their own narrow events (ADR-223), the open window
  keeps its scroll and the Hall's selection changes in place; map objects fill one buffer per batch and keep what a new hot-seat viewer
  knows alike, clutter re-marks only the tiles that differ; the minimap updates the cells an event reaches (`MinimapLayer`) and reads
  the camera when it moves (`IMapCamera`); joining a LAN game, the map list's sizes (read from the file's head), the players preview
  (kept per file) and the autosave's write (on a task, in order, waited for before loading or quitting) no longer block a frame.
- **Checked**: the golden set (digests, sim self-test, battles, generated maps) identical; equivalence tests for memory after every turn
  of AI games, kept searches against fresh ones, the minimap against a full build and the feed against a full pass; smoke frames
  against the commit before differ only by rim shimmer, hover text and the town screen's kept scroll.
- **The review's notes:** after a viewer change the map view points a tile two remembered objects share at the later one again (the
  caption shown from afar); the town screen's growth is a part of its own, refreshed when the owner's heroes come, go or change their
  artifacts (the Legion pieces); the strategy camera tells the minimap when it becomes the view again or gives it up (a town or battle
  scene), so the frame comes back without a pan. Not yet run: a hot-seat switch keeping the objects both players know alike (sound on
  reading; no smoke scenario has two players who know the same objects).

### ADR-442: Code health Phase 3: owner changes as one step and one event (ADR-432, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 3 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S2). No rule, save or map change; the LAN schema hash
changes with the events (a client of another build is refused, as before).

- **One step**: `Ownership.SetOwner(IFlaggable, owner, events)` gives a town, mine, map dwelling, resource provider or map garrison to a
  player (null: neutral) and then publishes `ObjectOwnerChanged(Object, Kind, Previous, Current)`; nothing happens when the owner is the same.
  `IFlaggable.Owner` has an internal setter. `Ownership.Announce` tells a change of an object made flagged in another's place (a bought
  deposit's mine). Every former site publishes at the same point as before: the guard battles, a visit (`ClaimOrFight` for mines and map
  dwellings, the providers' flag, a garrison walked into), a captured town, a bought deposit and a defeat (one list, in the order towns,
  mines, dwellings, providers, garrisons).
- **One event**: `TownOwnerChanged`, `MineOwnerChanged`, `DwellingOwnerChanged`, `ProviderOwnerChanged` and `GarrisonOwnerChanged` are
  gone. Views that care about one kind filter on `Kind` (the town screen on its own town). The LAN feed looks again only at the named
  object for every kind (towns and garrisons made it look at everything before); the visibility service has 15 handlers instead of 19.
- **The editor**: one undoable `ObjectEditor.SetOwner` ("Set mine owner") for the five kinds replaces four setters; a provider given to a
  player counts as claimed. The check reports an owner that is not a player of the map for all five kinds alike (Error, with the fix "Make
  the … neutral"); dwellings and providers were not checked. A dwelling's edit sets its creature, number and owner, then publishes
  `MapObjectChanged` and the owner's event.
- **Left as it was**: a garrison changing hands refreshes what players remember of it but reveals nothing around it for its new owner,
  unlike the other four (a fog and digest change if it did): [MAP-38](../open-questions.md#map-38).
- **Checked**: `OwnershipTests` (a defeat, the editor's step and undo for each kind, a provider claimed, a dwelling's order), the
  garrison's single event, `MapFixTests` over five kinds, an architecture test that `ObjectOwnerChanged` is the one owner event and the map
  view hears it; the golden set (digests, battles, maps, sim self-test) identical.

### ADR-446: Code health Phase 3: the event bus dispatches on past a failing handler; the undo history moves only on success (ADR-432, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 3 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md). Supersedes ADR-432's "fail fast" choice for the bus. Amended by ADR-524 for the session's views (a view's failure is thrown after the command is logged and settled).

- **The bus**: a handler that throws stops neither the event's other handlers nor the queued events; when the queue is empty the outermost
  `Publish` throws: one failure as itself (its stack kept), several as one `AggregateException` in order. A handler that publishes on
  another bus (the session's views hear the rules' events on their own) adds that bus's failures one by one. The state has changed before
  any handler runs, so dropping the rest left memory, visibility and views out of step with it, while the bug surfaced anyway.
- **Callers**: a command's refusal is unaffected (no handler refuses). The LAN client drops its link when every failure of an update is one
  it treats as "cannot follow" (one or several), and the replay viewer reloads when every failure is a divergence, so several views failing
  alike take the path one did.
- **Undo**: `Undo` and `Redo` move the position only once a step has undone or redone, and a command is recorded once it has run; a jump
  (`MoveTo`) that fails part of the way stays where it stopped and publishes that position. A view that throws on a step's events throws
  after the change, which the history does not count: a view's bug that leaves history and map disagreeing; there is no general roll
  back of a part-done composite step.
- **Checked**: `EventBusTests` (handlers and queue go on, one failure as itself, several as one aggregate, another bus's failures one by
  one, the bus works on), `EditorHistoryTests` (a failing undo, redo, jump or run), `NetLimitsTests` (two views failing on an update
  drop the client's link); the golden set identical.

### ADR-448: Code health Phase 3: one spend, one guard, one army event, one fit check, one flood, Pandora's box on the reward helpers (2026-11-30)
**Status**: implemented (2026-11-30), Phase 3 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (duplication). No rule change: texts, check order, draws
and events as before.

- **Spend**: `EconomyService.Spend(player, cost, refusal)` throws the refusal ("Not enough resources." unless a caller has its own); 11
  copies of "TrySpend or throw" and `TownService.Pay` use it.
- **Guard**: `CommandGuard` (`Refuse`, `DecisionPending`, `WhilePending`, `NothingPending`, with an `allowed` test for an open exchange's
  own heroes and town) replaces 4 private `Refuse`s, 9 inline refusals and 7 "resolve the pending decision first" throws.
- **Army event**: `ArmyChanged.Of(hero)` replaces 24 hand-built events.
- **Fit**: `PlacementRules` (`Fits` for an object, `FitsHero`, `CheckLimits`) is the editor's one fit check for placing, entries, pasting
  and moving (what moves along and the ground a paste lays are parameters), and the object limits.
- **Flood**: `MapFlood` (one `bool[]` over the levels, cells in the order reached) for `MapConnectivity`, `TournamentCheck`, `ArenaCheck`
  and the terrain fill; each caller keeps its steps and neighbour order.
- **Pandora's box** grants mana, morale and luck and skills through `ProgressionService.GainMana` (the cap `ManaRules.MostMana`, written
  once), `GrantForNextBattle` and `HeroSkills.TryRaiseTo`, as the map events do; its own clamps stay.
- **Checked**: `MapFloodTests` and `PlacementRulesTests` against the old code kept in the tests, `PandorasBoxRewardTests` against the map
  events; existing tests unchanged; the golden set identical.

### ADR-451: Code health Phase 4: `GameState` in parts (turn slots, map index, scenario setup) and an explicit acting turn (ADR-197, ADR-366, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S3), in four steps, each digest-checked. No behaviour
change; the LAN schema hash changes; no save, map or record change.

- **Turn slots**: `TurnSlots` (`state.TurnSlots`, internal) holds the shared and per-person slots, the open turns, who has begun and who is
  done today, the day's end and conflict. Only `SimultaneousDayCoordinator` and its watch change it; `TurnService` begins a turn through
  the coordinator. `GameState` keeps its public reads (`OpenTurns`, `IsSimultaneous`, `IsTurnOf`, `PlayersToAct`, `OpenBattles`,
  `BattleOf`, `DecisionFor`, …) as one-line forwards.
- **Map index**: `MapIndex`, private to `GameState`, holds the id maps, cells, guards, hero places and the by-type caches. An object's
  place changes only through `GameState.MoveObjects` / `MoveObject` (`MapObject.Position` and `Scenery.Orientation` have private setters;
  `MapObject.Relocate` needs the index): it checks every new cell first, so a refused move changes nothing, and moves cells and guards with
  the object. The editor's move and turn use it; `Reframe` places objects through the same step.
- **Scenario setup**: `ScenarioSetup` (`state.Setup`) has the nine pre-start setters (teams, controllers, team counts, locked teams, hero
  limits, factions, the Grail, map events, rules) with the started guard written once and the same messages.
- **Acting turn**: `CurrentPlayerIndex` is the turn order only (on a simultaneous day it stays at the day's first player). A command, a
  turn's start and the day's end run in an `ActingTurn` scope (`TurnSlots.Act`, `SimultaneousDayCoordinator.TurnOf`); between commands the
  game is in the turn it shows (`TurnSlots.Shown`: the watched turn, else the host's). `CurrentPlayer`, `Battle`, `PendingDecision`,
  `DecisionPlayer` and `SlotPlayer` read the acting turn. `TakeTurnOf`, `PointAtOpenTurn` and `TurnService`'s `-1` sentinels are gone
  (`PassTurn(fromDayStart: true)`); the digest, `GameView.Of` and `ReplayPlayer.PersonToShow` read the current player's place.
- **Left**: the forwards stay until their callers are touched; the acting turn is a scope, not a parameter of the rules.
- **Checked**: the golden set identical after each step; tests for moved objects and guards, refused and swapping moves, every setter
  refused after the start (a reflection test lists them), a command's acting turn. `GameState` 944 → 603 lines, 151 → 124 members, 20 → 9
  fields.

### ADR-452: Code health Phase 4: the game app's composers over `GameParts`; the battle's seats in Core (ADR-195, ADR-222, ADR-288, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S8). No behaviour change.

- **Seats**: `BattleSeats` (Core.Domain/Battles, `session.Battles.Seats(playsHere, watching)`) says who chooses the width, deploys or acts
  at a screen, whom it waits for, who may hand the battle to quick combat (every person commanding a side plays here), which battles the
  screen opens and which sides it plays. `playsHere` is null on one computer; the replay viewer's seats command nothing and open every
  battle. It only reads the game. `BattleView3D` keeps only its view's conditions (open, animations caught up, no result on screen);
  `DecisionPanel`'s battle card, `AutoCombatPanel` and the 2D harness ask the seats.
- **Composers** (the editor's shape, ADR-288): `Main` keeps the lifecycle and input mapping (2,239 → 235 lines, 57 → 8 fields). One
  composer per area over `GameParts` (the parts kept for the run and those each `BeginGame` makes again; handlers read them when they
  run): Session (with World, Hud, Battle and Town for a game's views), Setup, Settings, Save, Network, Replay, Campaign and PlayTest.
  Moves across areas (main menu, Multiplayer, the new-game screen, the saved games, start, begin and leave a game) go through `IGameFlow`,
  which `Main` implements, so the composers take each other by constructor without a cycle. Same nodes, order, subscriptions and
  handlers.
- **Checked**: `BattleSeatsTests` (hot-seat, a computer side, a LAN seat, a computer with no side, watching, deploying, width, a
  tournament's computer battle); the golden set identical; 23 smoke scenarios and a two-process LAN game before and after.

### ADR-457: Code health Phase 4: towns' commands, armies and calendar apart; map events on the object context; quest sites through the visit rules; the editor's selection hears removals (ADR-115, ADR-166, ADR-262, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S9). No behaviour change.

- **Towns**: `TownService` keeps the town's commands (build, dwellings, tavern, blacksmith, spell book, garrison hero, governors, name);
  `TownArmyService` the army commands (recruit, recruit all, upgrade, upgrade all, transform, move stacks); `TownCalendar` what the
  calendar does to towns (game-start dwellings and guild draws, plague, weekly growth, turn-start appointments) in `TownService`'s old
  place among the turn participants, so events and draws keep their order. 579 → 220 + 227 + 164 lines.
- **Map events**: `MapEventService` takes the objects' `ObjectInteractionContext` (handlers reach it as `context.Objects`) and no longer
  re-exposes state, publisher, economy, fog or decision steps. Progression, artifacts, battles, recruitment and construction stay on the
  service (`BattleService` needs Pandora's box, which needs the context).
- **Quest sites**: a visit goes through `VisitRules` like every kind (`MapObjectVisited`, then `MapEventService.VisitQuest`), for a step
  onto the site and a bump into a barrier.
- **Editor**: `EditorContext` has no back-references. `SelectionEditor` hears `MapObjectRemoved` / `HeroRemoved` and lets go of what left
  the map; the layers' hidden and locked kinds are context state that `MapLayers` changes (it still prunes the selection before
  `MapLayersChanged`); `MapResizer` takes the selection editor; a town's retype swaps the town before publishing Removed and Placed, so it
  stays selected.
- **Checked**: the golden set identical after each of the four commits; a selection test for a retype and a removal; editor smoke
  scenarios before and after.

### ADR-467: Code health Phase 5: a hero and a game built from setup records, a ground problem a stretch, the undo history capped by bytes, the sim's usage from its commands (ADR-226, ADR-250, 2026-12-03)
**Status**: implemented (2026-12-03), Phase 5 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md). No rule, save, map or
protocol change; every digest and pinned sample as before.

- **`Hero.Create` on a `HeroSetup`**: the 23 parameters become the hero's id, owner, tile, army and roster entry, one `HeroSetup` record
  (what the map sets on top: name, the four stats, skills, morale, luck, war machines, artifacts and backpack, spell book and spells, the
  placeholder mark, biography, portrait; null keeps the roster's) and the artifact table. The map's spells are checked against that table's
  spells (`ArtifactCatalog.Spells`, the game's), not the built-in spell table.
- **`GameState`'s constructor** takes the map, players, heroes, objects, options and one `ContentCatalogs` (13 → 6 parameters); the eight
  separate tables, which "won over the content's" when given, are gone. `GameState.Content` is the record it was given.
- **Ground problems a stretch** (`GroundCheck`): touching tiles (diagonals too) of road, or of river, on impassable terrain are one warning at
  the stretch's first tile in reading order, naming its length ("River on impassable terrain (6 tiles)."); a single tile reads as before.
- **The undo history capped by bytes**: besides its 200 steps, `UndoHistory` keeps at most 128 MiB as its steps tell
  (`IEditorCommand.Bytes`, read once when a step is recorded; a step that does not say counts 256 bytes). The oldest steps fall out first;
  the newest stays however large. A resize tells both maps' layers (`AdventureMap.Bytes`), a paint the tiles it changed and the corners its
  shaping moved, a height edit, a paste, a placement and a move the corners they changed. *(choice: an estimate from what each command keeps, not measured memory; on the
  largest map, two levels of 256², each map's layers are about 1.8 MiB, so a resize keeps about 3.6 MiB and some 35 fit.)*
- **The sim's usage from its commands**: `SimCommand.Usage` lists every command of `SimCommand.All` with its synopsis (positionals and options
  from its `OptionSpec`s; a text option names its value, `--out <file>`) and its `Summary`, then the options every command shares. The
  hand-written line (which missed `export`) and `Program`'s list in its comment are gone; a test checks that every command and option is in it.

### ADR-468: Code health: skills, roster heroes and town types are ids of their own (ADR-243, ADR-226, 2026-12-03)
**Status**: implemented (2026-12-03), the last of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md)'s typed ids (Phase 5).
No rule, save, map or replay format change: the files are the same byte for byte (the pinned samples did not move). The LAN schema hash changes
(the field types it hashes), so an older build cannot join a newer host.

- **The types** (`Common/ContentIds.cs`, ADR-243's shape): `SkillId`, `HeroTypeId` (a roster hero, `HeroDefinition.Id`; "hero type" is the
  editor's and the map format's word) and `TownTypeId`.
- **Where they are typed**: the skill and hero definitions and the roster; every skill dictionary and set (a hero's skills, the renames,
  rivals and schools, `HeroSetup`, level-up and witch-hut choices, lessons, prisons, witch huts, Pandora's boxes); a hero's roster type and
  portrait; a town's type and school spells; the town a creature, map object, spell school, terrain, unique building, skill group and
  building catalog belongs to; a player's start town and factions, `GameOptions.StartTowns`, the battle's native towns; the commands, events,
  decisions, map event nodes (hero, faction, class conditions, give hero, skill), map documents, campaigns' carried heroes and the ranking's
  faction that carry one; Godot's heraldry, hero icons, town pictures and siege looks.
- **Left as strings** *(choice)*: the `BuiltInSkills` and `TownIds` constants; skill group ids and a specialty's target (free-form); values that
  may be the `"random"` or `"neutral"` sentinel (bans, week-event factions, the generator's start towns and `PlayerSetup.TownType`); a template
  zone's town types (a preset with an unknown entry skips it instead of failing to load); `BuildingLevel.Town`, dialogue speakers, map event
  quantities, map object definition ids; the UI's choice lists (the LAN lobby's records among them).
- **An id left out of a map event node** reads as an empty id: when the editor reads a node's text (`MapEventNodeJson`, the Events tab) it is
  refused as missing, as a left-out text is; ADR-243's creature, spell, artifact and building ids too, which read empty before. A map file's
  events are not checked this way on load (as before); the validator names the unknown id.
- **Traps found**: outside the core (warnings, not errors) `cond ? new HeroTypeId(x) : null` sends the null through the string conversion,
  which throws (the editor's "no portrait", "custom" and "random prisoner", a null hero choice in the new-game setup); typed as
  `(HeroTypeId?)null`. A Pandora's box skill
  check over `FirstOrDefault()` reported skill `''` on every load. Two tests that filtered towns with `OfType<string>()` had stopped testing.
  Sorts the views and the sim made with the culture comparer sort on `.Value`, so their order is as before.

### ADR-469: Code health: guardrails against regrowth: CA1502 at 40 as an error, kind switches only in registered tables, a view refreshes on a hero's step through a scheduler (ADR-226, ADR-438, ADR-449, 2026-12-03)
**Status**: implemented (2026-12-03), the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md)'s "guardrail so it does not grow
back". No rule or format change.

- **Complexity ratchet**: `Directory.Build.props` gives every project under `src/` `complexity.globalconfig` (CA1502 as an **error**) and
  `CodeMetricsConfig.txt` (`CA1502: 40`). *(choice: an error, not a warning: the Godot projects do not treat warnings as errors, and a ratchet
  that only warns does not hold.)* After Phase 4 only `GameStateDigest.Describe` (54) is above 40; it is suppressed by name in
  `Core.Domain/ComplexitySuppressions.cs` (a flat list of the digested fields with their version gates; splitting it risks a pinned digest).
  At 30 there would be 15 offenders, at 25 there are 27 (the plan's next step is to lower the number as they are split).
- **Kind switches** (`ArchitectureTests.OnlyTheRegisteredTables_SwitchOnAMapObjectsKind`): a `case MapObjectKind.X` or a switch arm
  `MapObjectKind.X =>` may appear only in the files that are tables by kind (`BrowserCatalog`, `MapLayers`, `MapDensity`, `Palette`,
  `PlaceholderModel`, and `PlaceholderLooks` since ADR-492). A test of a kind (`Kind is MapObjectKind.Town`) is not a switch. A new file joins the list with an ADR.
- **Refresh on a hero's step** (`ArchitectureTests.NoView_RefreshesFromAHeroMovedHandler`): in `src/Godot` and `src/Apps`, a
  `SubscribeWhileInTree<HeroMoved>` handler (a lambda, or a method named there) may not call a `Refresh…` or `Rebuild…` method; the view uses
  a `RefreshScheduler`'s `On<HeroMoved>` (ADR-438). Moving a model, hiding a card or closing a panel stays direct. The dwelling, marketplace
  and object service panels refreshed on every event directly; each now has one scheduler for all its events, so a step's burst refreshes it
  once at the end of the frame (explicit opens still refresh at once).
- Both tests were checked against a violation (a panel put back as it was, a probe file with a kind switch) before landing.

### ADR-471: Localisation after 1.0: keys and an English table in Core, CLDR plurals, the information windows first; meanwhile nothing new that blocks it (owner, LOC-1, ADR-239, 2026-12-03)
**Status**: accepted (2026-12-03); its "when" superseded by ADR-496 (localisation now; the "how" built as here). The owner's answer to LOC-1: no localisation before 1.0; the rest as proposed.

- **When**: after 1.0. `InfoSheets` keeps its English lines until then; the roadmap's "structured lines" item waits for this work.
- **How, when it comes** (b, c, d): keys and an English table in Core (`TextTable`, embedded like the content tables, with a designer
  override as for the CSVs), so the sim, the tests and both apps share it and Core stays Godot-free; a line is a key with typed arguments,
  written out by the table; plurals by the CLDR forms of each key (`one` / `other` in English). The information windows move first (their
  tests read lines and would read keys), then the refusals and the validator's issues.
- **Meanwhile, nothing new that blocks it** (a): a new sentence shown to a player is made in Core (not put together in a view), whole in one
  format string with its numbers and names as arguments (not joined from pieces), and without plurals made in code by adding an "s".

### ADR-472: Code health plan closed: the game's timing on a large hot-seat map, save and hot-seat smoke scenarios, LAN in Godot, the complexity ratchet at 30 (ADR-226, ADR-278, ADR-469, 2026-12-03)
**Status**: implemented (2026-12-03). Closes the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md): every item is done
or handed on (`InfoSheets` as structured lines to localisation after 1.0, ADR-471). No rule or format change.

- **The game's timing** (`tools/perf-game.ps1`, the game's `--perf=` with `--map=`, `GamePerfProbe`, `GameTimings` in Core.Domain), the
  game's counterpart of the editor's (ADR-278): it opens the map with every player a person at hot seat, then times the start (to the first
  drawn frame), 120 idle frames, 300 frames panning round the middle, and eight hot-seat switches (End turn through its events to the next
  drawn frame), with the objects each switch kept and drew again (`AdventureWorldView.LastObjectRebuild`). Budgets: starting 7 s, 60 fps
  idle and panning, a switch 500 ms. Exit 0 when every budget is met, 3 when one is missed, 4 on a failure. *(choice: frames run unpaced,
  `Engine.MaxFps` 0, as the editor's; Movie Maker paces its frames and cannot time.)* Baseline, 256² ffa-8 with eight people: starting
  5.2–5.6 s, about 120 fps idle and 125 panning, switches 156–197 ms on average and 318–406 ms at worst (the first carries the warm-up);
  the dense 192² map 4.9–5.3 s, 128–133 / 122–128 fps, 158–165 / 333–341 ms. A switch is the viewer change, selecting and focusing the hero, the autosave's
  snapshot (15–63 ms) and the rules. *(left: the autosave's JSON could move off the frame, about 7 ms a switch.)*
- **Smoke scenarios**: `game-hot-seat-shared` (the quests map; three switches between players who know the same objects: each keeps them
  and draws at most one again, the path Phase 2's review could not run) and `game-save-load` (F5, F9, the game menu's save and the save
  name, Continue from the main menu, and Load from the saved-game screen). `game-random-map`, `game-dwelling-caravan` and `game-ember-march`
  press the End turn button by its tooltip and answer its question (its text was dropped for an icon); `game-ember-march` closes the
  computer's battle it now shows. `game-info-windows` and `game-hero-screen` pass again.
- **Fixed by them**: the game menu kept the last message when opened again (now cleared on open), and a failed load reported only in the
  menu (now also on the status line); a LAN client's save reaches it from the host later, so the open save list refreshes when it arrives
  (`GameMenuPanel.SavesChanged`).
- **LAN in Godot**: two processes on one machine. The client found the host's game from the Multiplayer screen's list (discovery), joined
  it, waited in the lobby, played as Red, opened its hero screen and saved (the record comes from the host); both ended their turns and
  the host reached day 2.
- **Complexity ratchet at 30** (from 40, ADR-469): the 14 methods between 30 and 40 are suppressed by name in their project's
  `ComplexitySuppressions.cs` (Domain, Generation, Data, Network, Godot.UI), each "split when it is next changed, then removed from this
  list"; `GameStateDigest.Describe` stays for good. *(choice: suppress rather than split 14 methods at once; each is flat, tested, and
  split more safely beside the change that next touches it.)*
- **Test time**: 4,147 tests run in about 100 s of wall time and 1,050–1,090 s summed: the run is bound by the processor's cores
  (generation 57 %, the domain 27 %, the network 8 %). The generator pin makes its maps side by side (21 → 12 s alone). *(left: the
  slowest tests, 30–42 s each, are generated maps and long games; shrinking them would lose what they check.)*

### ADR-496: Localisation now: keyed text tables in Core, Godot's TranslationServer fed from them, a language setting and a pseudo-language; the menus, the end screen and the leaderboard moved first (owner, ADR-471, 2026-12-05)
**Status**: implemented (2026-12-05); partly supersedes ADR-471 (its "when": now, not after 1.0; its "how" stands). The owner: "Moving UI
strings to keyed tables early is far cheaper than retrofitting it later."

- **Tables** (`TextTable`, `TextCatalog`, Core.Domain): one CSV per language in `src/Core/data/text/<language>.csv`, embedded like the
  content tables: columns `key` and `other`, and `zero`, `one`, `two`, `few`, `many` where a language's plural needs them (`PluralRules`:
  English-like, French, Russian/Ukrainian/Belarusian, Polish, Czech/Slovak, Japanese/Chinese/Korean). A key is lower-case words joined by
  dots (`menu.new-game`); a line's arguments are `{name}`, filled with numbers in the language's culture; a missing argument stays visible.
  A key a language lacks falls back to English, one every table lacks shows itself. A designer's tables (`--texts=<folder>`) go over the
  built-in ones, line by line.
- **Use** (`Texts`): `Texts.Key("…")` marks a key handed to a Godot control as it is; `Texts.Line("…", args)` and `Texts.Plural("…", n,
  args)` make a finished line in the language chosen. Sentences stay whole in one line with arguments (ADR-471). Rules never read the
  language; the sim and the tests run in English.
- **Godot** (`TextTranslation`, Godot.Shared): one `Translation` whose messages are the keys and the chosen language's lines; the engine's
  locale stays `en`. Labels, buttons, check boxes, tab titles, drop-down items, tooltips and placeholders given a key show the line and
  redraw when the language changes (`NotificationTranslationChanged`); lines made with `Texts.Line` change when their screen is next
  shown. Text that is no key passes through untouched. *(choice: our own tables rather than Godot's CSV import, so Core, the sim and the
  tests share them and Core stays Godot-free.)*
- **Setting**: `InterfaceSettings.Language` (English by default), a Language row in the game menu's Settings listing each table by its
  own name (`language.name`); `--language=` overrides it for a run.
- **Pseudo-language** (`pseudo`): made from English, every keyed line accented, a third longer and between ⟦ ⟧, arguments kept, so a line
  not yet keyed stands out in plain English and a layout too tight for longer languages shows (`game-pseudo`).
- **Moved first**: the main menu, the game menu (its tabs, settings, sound and layout), the end-of-game screen and its summary, the
  leaderboard, the achievements (`achievement.<id>.name` and `.description`) and the summary's graph titles: about 190 lines. The other
  screens, the information windows (ADR-471's first) and the refusals follow screen by screen.
- **Smoke scenarios** name buttons by the words shown (`AutoInput` reads a keyed text in the language shown), so they keep naming them in
  English. The game menu grew a row; `game-save-load`'s two clicks by position moved with it.
- **Tests**: `LocalisationTests` (every key a `Texts` call names in `src/` is in the English table; the keys made from achievement ids and
  graph metrics; every table's arguments match English's; the plural rules; plural lines and the count; fallbacks; a designer's table;
  filling; a broken table's errors; the pseudo-language; the setting in the settings file).

### ADR-521: Instruments and guardrails of the fourth code review: render loads with budgets in the timing probes, pinned work counters, generation timed by stage, the size ratchet, banned APIs in the core, the guard script and its hook, the views' handler times, a reviewer agent (ADR-036, ADR-469, ADR-472, 2026-12-11)
**Status**: implemented (2026-12-11). Phase 0 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md)
(its guardrails G1–G4 and G10); the numbers measured are in the plan. No rule or format change.

- **Render loads in the probes** (`RenderLoad`, `RenderBudget` in Core.Domain; `RenderLoads.Sample` in Godot.UI): the last frame's draw
  calls and primitives, the video memory held, the nodes alive and outside the tree, and the batches the map's objects are drawn with.
  `GamePerfProbe` samples the last idle frame, the dearest frame of the pan and the end of the run; `EditorPerfProbe` the last idle frame
  and the end. `GameTimings` and `EditorTimings` print them and miss on `FrameBudget` (a tenth over what the benchmark map costs today:
  the game 1,270 draw calls, 4.83 M primitives, 715 MB; the editor 4,310, 4.625 M, 945 MB), the game also on more than 1,500 more nodes
  alive after the eight switches and on any more nodes outside the tree. The budgets only go down, as the rendering work lands.
  *(choice: counts rather than times, since a count does not depend on the machine's speed and a frame time is the laptop's that day;
  draw calls and primitives are the same on every run, video memory moves by a few per cent.)* The frame at the end of the run is
  printed and not held to the budget: after eight switches it draws every person's view of the objects (1,330 draw calls, 1,499
  batches), which is Phase 2's to remove.
- **The budget overlay fails a run**: with `--budget`, a scene (the map, a battle, a town) over the town scene budget's triangles, draw
  calls or video memory (its `BudgetLine.IsCount` lines) logs an error once, so the three budget smoke scenarios fail instead of printing numbers nobody reads.
- **Work counters pinned** (`WorkCounters`, `WorkCountPinTests`): the AI's work also counts explorations and their tiles, threat lists,
  enemy reaches and town rounds (with the time spent exploring, on reaches and in the towns in `sim game --profile`). Two short computer games (`duel` at 72 and `ffa-4` at 96,
  seed 1; the duel for 28 days, so the two meet and the threat map's reaches are counted, the four for 14) have every counter and the
  state's digest pinned in `tests/.../Tools/WorkCounts.*.txt`: a change that makes the AI
  search more, or play differently, fails with the numbers side by side. `EW_UPDATE_PINNED=1` rewrites the files when the change is
  meant; it is refused when `CI` is set. *(choice: counts, not times, in the tests; times only as wide limits in CI.)*
- **Speed limits in CI**: `sim game --max-ms-per-turn N` fails when a game's computer turns took longer on average; `sim generate --profile` prints
  each attempt's time by stage (`GenerationProfile`: layout, terrain, connections, settlements, roads, rivers, free paths, treasure,
  obelisks, signs, path joins, obstacles, water, relief, fairness) and `--max-seconds N` fails a slow one. CI runs `ffa-8` at 144 for 28
  days under 250 ms a turn and generates `ffa-8` at 256 within 60 s, several times what they take today.
- **The size ratchet** (`SizeRatchetTests`): no file under `src/` over 800 lines and no partial class over 1,500 lines across its files,
  but the nine files and one class listed in the test, each with the size it may not pass; one that shrinks by more than 25 lines has
  its allowance lowered, one under the limit must leave the list. The complexity ratchet's ways round are pinned beside it (ADR-469):
  the suppressions counted (15), CA1502 named nowhere but in the suppression files, the threshold (30) only going down.
- **Banned APIs in the core** (`Microsoft.CodeAnalysis.BannedApiAnalyzers`, RS0030, an error): every core project may not use
  `System.Console` nor write a file in place (`File.WriteAll*`, `AppendAllText`: `AtomicFile`, ADR-431) (`BannedSymbols.Core.txt`);
  Core.Domain and Core.Generation also not `System.Random` or the system's random numbers, the clocks (`Stopwatch` among them) or a
  new GUID (`BannedSymbols.Rules.txt`), so ADR-036 is the compiler's. Two exceptions, each a pragma with its reason, listed in
  `SizeRatchetTests` so a third fails: `WorkClock` (Core.Domain), the one place the clock is read, through which the rules and the
  generator time their own work for a profile and nothing else; and `DemoScenario`, which draws its fixed demo map from
  `new Random(seed)`: saves and replays rebuild that map from its seed, so another generator would change it under them. `DemoScenarioTests` pins the surface
  its seed draws, since a seeded `System.Random` keeping its numbers across .NET versions is practice, not a promise.
- **The guard** (`tools/guard.sh`, the trait `Category=Guard`): builds the tests and runs the tests that check a written rule
  (`ArchitectureTests`, `RulesPurityTests`, `SizeRatchetTests`, `AtomicFileTests`, `ThemeTokenTests`, `IconPlacesTests`,
  `LocalisationTests`): about a minute. `.claude/settings.json` runs it after an agent's every edit of a source or build file with the
  Edit or Write tool (not blocking the edit; a broken rule or build comes back to the agent a little later as a message of its own),
  one run at a time, on the tree the edited file is in. Only files held by another build count as "not checked", and that is
  reported too; a run in which no test carries the trait fails. A new test of a written rule takes the trait.
- **The views' handler times** (`HandlerTimes`, Godot.Shared): while a probe asks, every handler subscribed with `SubscribeWhileInTree`,
  every `RefreshScheduler` refresh and every listener of the map context's viewer and level is timed by its view's class and what it
  heard, its own time without the handlers that ran inside it. `GamePerfProbe` asks over each hot-seat switch and logs the eight dearest,
  so a slow switch names its handlers. Outside a probe a handler is called as it is.
- **The reviewer** (`.claude/agents/invariant-reviewer.md`): an agent that reads a finished change against the project's written rules
  (the tiers, commands and decisions, determinism, events, what a player may know, formats, the UI's rules, performance budgets, tests and
  the memory bank), runs the guard and the area's tests, and reports what breaks a rule, what weakens a guardrail and what no test
  enforces. Run on a change before it is committed.
- **Scripts**: `smoke-godot.ps1` matches errors by case (a warning's backtrace has frames named `…_error`) and `-Only` takes several
  patterns; `perf-game.ps1 -Settings <file>` starts each run from a settings file (the atmosphere off, to compare) and
  `-GameArguments` passes more (`--pipelines`), and it prints each switch with its handlers.
- **Exit leaks fixed**: the town screen's tavern book is made when first opened, and a hero card shown as a prospect keeps the parts it
  does not show as hidden children; both were nodes never added to the tree, so never freed.
- **Not taken from the plan's wording**: CA1506 (class coupling) stays off, and the generator's culture-sensitive parsing and `Math.Pow`
  are not banned yet: each needs its offenders fixed first (Phase 4). The text scans (`RulesPurityTests`, `AtomicFileTests`) stay beside the
  analyzer.

### ADR-522: An object id is given once in a scenario: a high-water mark in the state and in the map file, format v49 (ADR-006, ADR-174, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 1 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md) (B7).
Map format v49 (one optional field, no upgrade step). The digest's text, the golden games and the generated maps do not change.

- **Why**: `GameState.NextObjectId` was the highest id on the map plus one, so removing the newest object freed its id. A victory
  condition, a map event (its towns, a defeated monster, a town's owner) or a player's memory of the removed object then named whatever
  was placed next, and the validator saw nothing wrong. The same held in a game: a month's monster could take the id of an object
  removed before it. Each placement also scanned every object.
- **Decision**: `GameState.HighestObjectId` is the highest id an object of the scenario has had. Every added object raises it and
  `NextObjectId` is the one above it, in the editor and in a game alike. Only the editor's undo of a placement lowers it, back to where
  it was (`EditorContext.RunPlacement`: Place, a monster, a paste): undo is last in, first out, so nothing still names those ids, undo
  restores the file and the state exactly, a redo adds the same objects and the same edit made again gives the same ids.
- **In the map file**: `highestObjectId`, written only when it is above every id on the map (`MapConverter`, read through
  `ScenarioSetup.SetHighestObjectId`, which never lowers the mark and refuses a negative one). Left out it means the highest id on the
  map, so older files need no upgrade. It is not in the state digest, like the caravans' high-water mark. An object id or a mark
  above `GameState.MaxObjectId` (a thousand million) is refused, so a planted file cannot leave the scenario without ids to give.
- **Older saves and replays**: a game gives its ids by the new rule from its first day, and ids are in the digest. A record of an
  older build in which the newest object was removed (a pile taken, a monster beaten) before a month's monsters appeared replays
  to other ids and is refused as other content, as after any rule change. Keeping the old rule for such records would need the
  rule's version kept in the record and carried by a game played on from it; not taken for a fault that is the bug itself.
- **What follows**: a cut and paste gives the pasted objects new ids; what named the cut ones dangles and the validator says so, as it
  does for any object that is gone.
- **Not taken**: a mark kept in the editor session only (lost on reload, so the fault comes back after save and open); never lowering
  the mark on undo (undo would not restore the file); the old rule kept for games (the fog and event faults stay).
- **Checked**: `EditorObjectIdTests` (a condition naming a removed town names nothing after the next placement; undo, redo and the same
  edit again; an undone paste; save and reload; a game never gives a removed id again), `EditorFragmentTests`, the format samples and
  `FormatShape.txt` at v49. Hero ids in the editor have the same fault (`GameState.NextHeroId`); it is in the plan's list.

### ADR-523: Digest version 4: a pending decision is written whole (ADR-213, ADR-036, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 1 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md). No
save, replay or map format change; a new record's `DigestVersion` is 4.

- **Why**: the digest wrote a pending decision by its `ToString`. `LevelUpDecision` had none, so its offers came out as their list's
  type name and two level-ups with different offers digested alike. `SphinxDecision` left out the right answer and `MapEventDecision`
  the hint.
- **Decision**: `GameStateDigest.FourthVersion` (now `CurrentVersion`) writes every field of a decision: a level-up's offers by id, a
  sphinx's `Correct`, a map event's `Hint`. A record is checked with the version it was written with: versions 1–3 keep their text
  exactly (`GameStateDigest.DecisionText` reproduces version 3's), so older saves and replays load and check as before.
  `DecisionDigestTests` goes over every decision type by reflection and fails for a field that does not change the text or for a type
  name in it, so a new decision cannot repeat the fault; `HeroExchangeDecision.Opened` stays out (ADR-407).
- **Fragile by design**: version 3's text of a level-up names the runtime type of the offer list (`List<SkillId>` from
  `SkillOffers.Generate`), pinned literally in a test; changing that list's type breaks the check of older records at a level-up.
- **Not taken**: leaving old digests unchecked (every older save would lose its determinism check); fixing the text in place without a
  version (every older record ending on a level-up would fail to load).
- **Checked**: `DecisionDigestTests`; a record stopped at a level-up replays as version 4 and as its version-3 copy; the computer-game
  pins unchanged (computers level up without a question, so their digests are the same in both versions).

### ADR-524: A view's failure no longer stops the rules: `Execute` logs and settles, then throws it (ADR-036, ADR-446, 2026-12-12)
**Status**: implemented (2026-12-12). Amends ADR-446 for the session's views. Phase 1 of the
[fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: the session's outside bus (`GameSession.Events`) is fed by a subscriber of the rules' bus, so ADR-446 made a view's failure
  one more failure of the rules' bus. That bus throws at the end of its outermost `Publish`, which runs inside a service, so a view's
  bug stopped the rules half-way: a route after its first step, an ended turn before the next began, `Start` before the week roll. The
  command was not logged and the game not settled, so a save replayed to another game. A view's `CommandRefusedException` was taken
  for the rules' refusal of a command that had changed the game.
- **Decision**: while a command runs (`Execute`) or the game starts (`Start`), what the outside bus's subscribers throw is kept
  (`ViewFailures`) and never reaches the rules. The other views still hear every event and every queued event (ADR-446's bus,
  unchanged), because the state has changed and they must stay in step with it. Once the command is logged, the game settled and
  `CommandExecuted` published, `Execute` throws: one failure as itself with its stack, several as one `AggregateException` in order,
  the bus's own shape, which the replay viewer and the LAN client already handle. A command a view gives from a handler leaves the
  throw to the outermost. A refusal is only what the rules throw. A rules' own exception goes up as before, the command unlogged, and
  the views' failures of that command are dropped so the bug keeps its type. Outside a command (a LAN client's updates) nothing changes.
- **Callers**: the replay viewer still reloads on a view's `InvalidOperationException`; the LAN host lets it go up through `Poll`, not
  blamed on the client, with a consistent, logged game.
- **Not taken**: treating a failing view as a rules bug (the game diverges from its record); catching view failures in the bus itself
  (the bus cannot tell views from rules); throwing only the first failure (the others would be hidden).
- **Checked**: `FailingViewTests` (the command logged, the digest equal to the same command with no failing view, a save replays, the
  failure reaches the caller, several come out as one aggregate, a real refusal changes and throws nothing, `Start` finishes);
  `EventBusTests`, `NetLimitsTests` and `RefusalTests` unchanged.

### ADR-526: Files a player did not write: a path from a file is followed only inside its folder, every format read strictly, a damaged file left out of its list (ADR-006, ADR-174, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 1 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md)
(S2, S3, G9). No format change: every shipped map, template, sample and pinned file reads as before.

- **Why**: maps, templates, campaigns and saves pass between players, and a LAN host writes the record its client saves. A campaign's
  source and its map names went to `File` calls as they were: a UNC path makes Windows send the user's NTLMv2 hash to the named server,
  `..` reads outside the folder. A row of `ranking.json` could name any file for deletion (four of four planted paths were deleted in
  the test). One damaged file (a null where none is allowed, a map 999 or 0 wide, a hero off the map) threw
  `NullReferenceException`, `ArgumentOutOfRangeException` or `JsonException` out of a whole screen: 32 kinds of failure on the first
  run of the hostile set.
- **Paths**: a name or path a file holds is followed only through `SafePath`: `IsFileName` (no separators, drive or stream colons,
  wildcards, control characters, `.` and `..`, trailing dots and spaces, device names, over 255 characters), `Child(folder, name)`
  and `In(path, folders)`. A campaign opens only from its two folders (`CampaignSerializer.LoadFrom`) and its maps only as plain
  file names beside it (`MapPath`). A ranking row's record is followed only as `ranking/<file name>`; any other row is never read or
  deleted.
- **Strict reading**: every format is read with its nullable annotations and required constructor parameters respected
  (`JsonDefaults.ReadOptions`), and a null inside a list is refused too (`NoNullElements`). A map's size, levels and hero positions
  are checked before anything is built, its events are checked whole on load, and an object id or id mark above
  `GameState.MaxObjectId` is refused. A damaged file is a `FormatException`, a newer map a `NotSupportedException`.
- **One catch per file** at every folder scan and load (templates, saves, the new-game choices, replays, generation, campaigns):
  the list leaves that file out and goes on.
- **`HostileFileTests`** (G9): every sample under `tests/.../Data/*Samples` is mutated mechanically from its JSON tree (each property
  left out or null, objects and arrays swapped, emptied or lengthened, numbers 0, -1, 9999 and the largest, strings empty, huge or a
  number, the file empty or cut in half) and given to every public reader of its format; only the format's own refusals are allowed,
  within 5 s and 256 MB a mutant. About 250 mutants a sample in a normal run, all of them with `EW_HOSTILE_FULL=1`. A test fails when
  a format with a reader has no sample.
- **Left lenient on purpose**: zone presets (a null list is an empty one, pinned by `ZonePresetTests`), the settings file, the
  profile's records (a damaged one is the defaults) and the ranking (a null row is dropped). The hostile set runs over all four.
- **Not confirmed**: older save, replay and template versions have no samples of their own (maps have one per version), so strict
  reading is tested on them only by the records the tests write with few fields. A sample per older version would settle it.
- **Not taken**: catching every exception at the screens (it hides real bugs); validating each format by hand (it drifts from the
  types); refusing a campaign map name with a colon when a campaign is checked (the built-in campaign's map names have one; loading
  from a file refuses it).
- **Checked**: `SafePathTests`, `HostileFileTests`, `RankingFileTests`, `ContinueSaveTests`, `SaveSlotTextTests`, `EditorObjectIdTests`.

### ADR-528: Phase 1 of the fourth code review: the bugs and security findings fixed, what was not a fault, what stays open (ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 1 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md); the
plan's tables say what each finding was. The decisions with reasons of their own are ADR-522 (object ids), ADR-523 (digest version 4),
ADR-524 (a view's failure), ADR-525 (the LAN host), ADR-526 (paths and hostile files) and ADR-527 (template limits). This entry holds
the smaller choices. No golden game, generated map or work-count pin changed.

- **Rules fixed as the plan said** (a failing test first for each): the Undead Transformer works on a copy of the army (B1); the
  hero conditions look in garrisons too (B2); the cursor and the route's end mark decide from the player's memory (B3); the AI values
  a town by a gatekeeper only when it sees the hero (B4); one `TownRules.NextWeekGrowth` for the three screens (B6); gold interest in
  `long`; a tavern prospect is `Hero.Copy` joined to the game, so a map's own artifacts count on its card; the Fort window's shot text
  from `FortDefences` and `SiegeRules`; a town's name, not its id, in the tavern's texts; the `BlindOnHit` sheet says melee blows.
- **Older saves and replays**: each rule fix changes how a record replays where the fault had struck (troops the Transformer
  destroyed, a game a garrisoned hero ended, a pickup met with a full backpack). Such a record is
  refused as other content, as after any rule change; the pinned games met none of them.
- **The chronicle (B5)**: the plan's fix (clear the slot's battle on `BattleEnded`) cannot work, because `HeroDefeated` comes after
  `BattleEnded`. The chronicle credits only the hero the battle remembered as its loser.
- **Mutations that said nothing now publish an event that existed**: a captured town's governor (`GovernorChanged`), a wrong sphinx
  answer and a pickup from the next tile (`HeroMovementGained` with a negative amount), a returning caravan (`DwellingCreaturesGrew`).
  The three paid decisions resolve before they pay (`EconomyService.CheckAfford` first), and a pickup is removed before
  `ArtifactGained`, as [event-system.md](../../docs/technical/event-system.md) orders.
- **Kept as it was**: `DemoScenario` draws its map from `System.Random` behind ADR-521's exception (saves and replays rebuild the
  map from the seed).
- **Not faults**: the AI's ranking of half-growth dwellings (640 rankings are the same by this week's number and by the average);
  `BattleBlindingHit` (it says the blow landed; the Blind follows as `BattleSpellApplied`); `AsOneStep` keeping what was done when a
  later edit is refused (a step is what got done, which scatter relies on; `AllOrNothing` is for an operation that must be whole).
- **The editor's crash recovery**: an autosave offer stays until it is answered. `AutosaveFolder.BeginSession` keeps the dead session's
  safe time while there is an offer; Restore (`OfferAnswered`), Discard (`MarkSafe`) and Later (Escape, nothing) are the answers, for
  the map and the template alike. *(choice: Later can offer a later session's autosave after a proper close without a save; losing
  the work was the worse fault.)*
- **Typing kept in the Events panel (B8)**: `TypedFields` keeps what a field holds and has not applied across the panel's rebuilds,
  by a key that names the field; a rebuild that does not make the field again drops it. The node text notes its typing as it changes,
  since picking a node fills it without a rebuild.
- **The Terrain tool's terrains are colour swatches** (28 px, the map's colour, the name as tooltip and beside them), so the object
  browser keeps its rows at 1600 × 900 (`editor-first-use`).
- **The crash at exit** was not a static reference: the logs show `GodotObject.Finalize()` freeing wrappers while the engine shuts
  down (the .NET finalizer thread racing it). `EngineExit.FinalizeGarbage` runs the finalizers at the end of each app's `_ExitTree`
  and holds further collections off. A finalizer frees its object on .NET's thread, and a physics server queues what another thread
  asks of it until the main thread next gives it work; no frame follows a quit, so the helper then makes and frees one shape in each
  physics server, which runs the queue (without it `game-hero-armies` reported 12 leaked shapes on every run). The crash was 2 starts
  of 236, so a clean smoke suite is evidence, not proof.
- **Smoke checks**: `expect:<words>` fails a scenario unless a visible text holds the words; `dump` prints text fields too
  (`editor-events-typing`).
- **The guard's hook** skips an edit inside an agent's worktree: its report reached the lead session, not the agent. An agent there
  runs `sh tools/guard.sh` by hand. A failure's message is cut to the first errors and failed tests.
- **Open, in the plan**: the path finder plans over the live map, so a route past a place that changed under the fog shows the change
  (three cases of `FogInvarianceTests` are skipped for it); the map view's captions and monster figures read the live object when the
  view is rebuilt; hero ids are reused in the editor as object ids were; S7 (the release script's downloads); the low network items
  (ADR-525).

### ADR-531: The hot-seat switch reads nothing it could have read before, and its budget is 400 ms (ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).
No handler above 50 ms and a start under 5.5 s are not reached.

- **Why**: on the 256² benchmark map the worst switch of a run still took 427–503 ms after the autosave left End turn (ADR-532).
  The handlers' table showed first-use reads, not drawing: scenery model files read one after another the first time a viewer sees
  them (`MapObjectsView`, about 200 ms; the plan's "keep what both viewers know" does not apply, the eight players of a first
  day know no object in common); creature icons, portraits and crests scaled on first use and the hero card's 21 badges made
  again (`SessionComposer` on `TurnStarted` 90–105 ms, the hero list 15–30, the turn banner 8); the underground's music made on
  the main thread (95–108 ms); the hidden level's fog mask worked out whole (17 ms).
- **Decision**: `PictureWarmup` reads and keeps the HUD's pictures of every person at this screen from the frame after the first,
  4 ms a frame, then frees itself. The hero card's badges are made once and refilled. `SoundLibrary` reads or makes music and
  ambience off the main thread; a mood starts when its music is ready, and a two-level game prepares the other level's mood when
  it begins. A fog mask of a level that is not shown is worked out when the level shows, before it is drawn, and a snap with a
  viewer reads only the tiles that viewer has explored. The model files a viewer change or a reveal draws for the first time are
  asked of the loader's threads together. `GameTimings.SwitchBudgetMs` is 400.
- **Not taken**: reading the next person's models ahead (video memory over its budget, 60–66 fps after a switch, hitches of
  about 190 ms); models arriving after the switch (they would pop in); the game's hidden level built after the first frame (the
  start would be 5.4 s, but a frame of 392–414 ms follows: the ground's water, apron and strips are built in one step); the town,
  hero and exchange screens built when first opened (151–333 ms, over the 100 ms a first open may take); a hand-over screen in a
  plain hot-seat game.
- **Measured** (quiet machine, default settings): the worst switch 427–503 → 222–279 ms, the mean 229–253 → 105–132 ms; the
  start 7.0–7.2 → 6.1–6.6 s; by handler, the worst of a run: the audio 95–108 → 0–3 ms, `SessionComposer` on `TurnStarted`
  90–105 → 0–3, the hero list 18–30 → 5–7, the fog 17–18 → 2–3, the turn banner 8–9 → 0; `MapObjectsView` 194–210 → 134–201
  (the first read of large models, textures of about 4.7 MB each). Counts unchanged; video memory 7–16 MB more (the pictures
  kept), 699–708 MB against 712. Sixteen scenarios compared frame by frame: nothing differs but panel edges over the moving sky.
- **Open**: the first read of large scenery models in a switch (cheaper textures, or a decision on pop-in); the start under
  5.5 s needs the ground built in pieces; scaling an icon costs 4–8 ms (about 600 ms of the start, likely a read back from video
  memory in `UiIcons.LoadScaled`).
- **Docs**: [architecture.md](../../docs/technical/architecture.md), [development.md](../../docs/technical/development.md)
  (Game timing).

### ADR-532: The autosave is a snapshot taken on the game's thread, serialized and written on a task (ADR-058, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: Phase 0 measured `SessionComposer`'s `CommandExecuted` handler at 14–16 % of a hot-seat switch. The file write was
  already on a task, but the whole record, the 256² start map included, was still serialized to bytes inside End turn: 8–75 ms with
  spikes to 210 ms and about 8 MB of large objects a turn, on top of the digest's 8–50 ms.
- **Decision**: the game's thread takes only an `AutosaveSnapshot`: the record with its commands copied, the digest and the label,
  nothing of which changes afterwards. `AutosaveWriter` (Core.Data) serializes it straight into the slot's temporary file and
  writes it with `AtomicFile`, the slots turned as before, one write at a time in the order taken.
- **A worker that falls behind**: of the snapshots waiting for one folder the newest two are kept; they are what the two slots
  would hold had every one been written.
- **Nothing lost**: a failed write is queued and reported on the status line once a frame, and the writes after it still run.
  `WaitForWrites` waits for every write handed, and writes them itself when the worker has not begun: before the save folder is
  read, listed or deleted from, before a load, at the start of every game (`BeginGame`) and at quit. The worker's start and the
  write are injected, so the tests run the worker by hand and none sleeps.
- **Stays on the game's thread**: manual saves, the end screen's replay, the ranking's record and a LAN client's save; the player
  waits for them.
- **Not taken**: autosaves without a digest (they would lose the content-changed check on load, ADR-058); copying the game state
  to digest it on the worker (the copy costs more than the digest); one waiting snapshot a folder (the previous slot would skip a
  turn); asynchronous manual saves.
- **Measured** (ffa-8 256², recorded AI games of 14 and 56 days, the Debug core): the main thread's part of an autosave from
  18–92 ms to 8–52 ms, what is left being the digest (85–90 % of it building its text); the worker 26–550 ms, mostly the file's
  flush. The files are byte for byte what they were.
- **Follow-up**: hash the digest's lines straight into an incremental SHA-256 (the same bytes, so every digest stays, the golden
  games proving it) to cut the rest.
- **Docs**: [architecture.md](../../docs/technical/architecture.md), Saves.

### ADR-535: Scheduled probes: the timing scripts run on a timer, each run kept and compared with the last (ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12); the timer itself is registered by the owner. Guardrail G11 of the
[fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: the game's frame rate fell by two thirds in a week and the editor's paint rate from 72–81 fps to 1.5, and nobody saw
  it, because `perf-game.ps1` and `perf-editor.ps1` run only when someone starts them and nobody had since 3 December. The budgets
  (ADR-521) fail only a run that is made.
- **Decision**: `tools/probes.ps1` builds once, then runs the game's timing with the default settings and with the atmosphere
  off, the editor's timing and, with `-Smoke`, the smoke suite: one after another, silent, each in its own process so one failure
  does not stop the rest, under a lock file. A run is kept under `.perf/history/<date>_<commit>[-dirty]/` (outside git) with the
  machine, the power source, the commit and the tree's state, and adds one line to `.perf/history/index.csv`.
- **What a regression is**: each line is compared with the previous line from the same machine. A count that grew fails the run:
  draw calls, primitives, batches, nodes outside the tree and failed scenarios exactly, node counts within 2, video memory within
  5 % (both move that much between two runs of one build). A time or frame rate worse by more than a wide margin (100 % by
  default) is listed and fails nothing, because a laptop's times vary several-fold. Nothing is compared across a change of the
  benchmark map, and times are not compared across a change of power source.
- **The timer**: `tools/schedule-probes.ps1 -Register` creates a Windows task for the current user, only after the owner confirms
  it: while logged on, on mains, at normal priority (Task Scheduler's default is below normal and would slow what it times), never
  waking the computer, a missed time skipped. `-Status` shows the task and the last comparison; `-Unregister` removes the task and
  keeps the history.
- **Not taken**: a self-hosted CI runner (it needs a logged-on session with a graphics card and a machine kept for it); failing on
  times; comparing with a fixed baseline instead of the previous run (the budgets do that already, and the previous run shows the
  day a count moved); keeping the smoke suite's frames (about 6 GB a run); catching up a missed run or waking the computer (it
  would time a machine in use or on battery); running the probes side by side (they would time each other).
- **Docs**: [development.md](../../docs/technical/development.md), Scheduled probes.

### ADR-536: The state digest is written straight into its hash (ADR-213, ADR-532, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: the digest (ADR-213, ADR-523) is what an autosave still costs on the game's thread (ADR-532), and every replay check,
  record and template batch computes it too. On a 256² ffa-8 game at day 57 (15,901 objects) it first built a text of 0.86 million
  characters: one `FormattableString` a line, a state string, a position string and boxed numbers for each object, and a LINQ sort.
  That was 10.4 MB allocated and 15–47 ms a digest in Release on a busy machine, inside a hot-seat switch whose budget is 500 ms.
- **Decision**: one writer (`DigestWriter`) writes the canonical text into a pooled buffer and hands it on in chunks: to an
  incremental SHA-256 through a UTF-8 encoder (`Compute`), or to a string builder (`Describe`). Both come from one `Write`, so the
  digest is always the hash of `Describe`'s text. Each line's holes are formatted as `FormattableString.Invariant` formatted them;
  strings, nested interpolations included, go in unchanged; whole numbers and map positions are written without allocating. The
  objects are ordered by sorting a pooled array of id and list place together, the order the stable sort gave. Every version's text
  stays byte for byte as it was, and the method, split by section, needs no complexity suppression.
- **Not taken**: changing the text or adding a digest version (older records must keep checking); hashing a cheaper binary form (a
  new version, and a text could no longer show the first line that differs); each object kind writing its `DigestState` into the
  writer (about 45 overrides in the object files; the next step, 0.86 MB and about 1.5 ms of what is left); skipping the sort when
  the list is in id order (a played game's list is not, quite).
- **Measured** (that game, 9 runs after 2 warm-ups, four rounds): allocation a digest from 10.36 MB to 0.99 MB; Release medians
  from 15–47 ms to 8–9 ms, Debug from 13–62 ms to 11–13 ms. The digests (versions 1, 3, 4) and the whole text of the game are the
  same. `DigestStreamTests` pins that the hash is the SHA-256 of the text in every version for five kinds of state, across the
  buffer's edges and surrogate pairs, and under four cultures; no golden game, work-count pin, format sample or older record changed.
- **Docs**: [architecture.md](../../docs/technical/architecture.md), Saves.

### ADR-546: The UI tier's written rules as source scans, with allow-lists that only shrink (ADR-438, ADR-496, ADR-521, ADR-540, ADR-543, ADR-544, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 4 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md), its guardrail G8.

- **Why**: the UI tier's rules were held by review, and the one scan there was (`HeroMoved`) covered one event. Phase 4 made the
  bevel material and the artifact tiles' styles once (ADR-543, ADR-544) and Phase 3 put the whole validator in the Problems
  panel (ADR-540): without a check a new panel undoes them unseen. Most of the UI's English does not go through the text table,
  and nothing told new hard-coded text from old.
- **Decision**: `UiSourceScanTests` (trait Guard) scans the Godot tiers through `SourceTree`, which reads `src/` once a run and
  gives each file its code with comments and literal text blanked, its literals and its members (methods, constructors, local
  functions).
  1. No direct `.Subscribe` on the event bus in `src/Godot` and `src/Apps` outside `SubscribeWhileInTree`.
  2. No `Refresh…` or `Rebuild…` call in the handler (a lambda, or a method of the same file named as the handler) of a burst
     event: `HeroMoved`, `UndoHistoryChanged`, `TemplateChanged`, `TurnStarted`, `ResourcesChanged`. Such a handler asks a
     `RefreshScheduler`. The `HeroMoved` scan of `ArchitectureTests` is this one.
  3. No `new ShaderMaterial` and no `new StyleBox…` in Godot.UI where it runs again: a constructor, `_Draw`, `_Process`,
     `_PhysicsProcess`, a method named `Show…`, `Refresh…` or `Rebuild…`. A shared one is static, made on first use.
  4. No `MapValidator.Validate` and no `ProblemsPanel.Validate` outside the panel's check, the report's export and Test play.
  5. Literal English a player reads, counted a UI file: a literal with a word in it given to a control's text property, or a
     phrase (two words) anywhere; not keys, patterns, paths, log lines, exceptions, attributes or node names, and not the
     developers' own screens (the perf probes, the budget overlay, the style sample, Harness2D).

  Each allow-list is a file with a count and a reason and only shrinks: over the count fails, under it asks for the count to be
  lowered, a file with nothing left leaves the list. A message names the file, the line, the rule, the decision and what to do
  instead. Fixed as found: `TurnPanel`, `CalendarLabel` (it refreshed on every command), `AdventureActionButtons` and
  `GrailView` refresh through a scheduler; the editor's paste ghost follows edits through one; the spell book's buttons share
  one empty box, and its cells' and plaque's boxes are made once instead of in every `_Draw`.
- **What a scan cannot see** (stated in `development.md`): a refresh reached through another method, a handler in another file
  of a partial class, a refresh under another name; a box made by a theme helper called from a repeated method, a target-typed
  `new()`; a single English word handed to a helper, English made in the core.
- **Not taken**: Roslyn analyzers (more exact; a project of their own and slower to change than a test); following a handler
  into the methods it calls (more caught and more often wrong); counting single words handed to helpers (node names, keys and
  theme names would be caught); `TurnBannerPanel`'s refresh through a scheduler (it carries whether a turn began) and the
  template graph's (2.6 ms a change, ADR-540): both listed; moving text into the table (Phase 5; the list shrinks as it happens).
- **Checked**: each scan run first with no allow-list and every hit read: 2 subscriptions (both `SubscribeWhileInTree` itself),
  8 handlers (5 fixed, 3 listed), 6 styles (4 fixed, 2 listed), 4 validator calls (listed), 1,730 literal texts in 173 files
  (listed with counts: Godot.UI 153 files and 1,561 texts, the editor app 11 and 109, the game app 8 and 59, Godot.Shared 1).
  Each scan made to fail by a planted offence, a comment and a log line beside it not counted. Seven smoke scenarios before and
  after the fixes (the action buttons, the tavern's book, the Grail, hot-seat, the turn timer, the editor's paste and Grail):
  the editor's frames identical, the game's at noise level. The guard about 2 s longer (98 tests).

### ADR-566: Game loading and shutdown in parallel smoke runs (2026-12-14)
**Status**: implemented (2026-12-14).

- **Evidence**. Two parallel smoke processes blocked in `Foliage.Swaying` at `Resource.Duplicate` during
  `ClutterModels` construction. Waiting for the entire threaded batch before duplicating still hung in
  `LoadThreadedGet`. Native stacks showed the loader workers waiting. A separate graphics run stalled on
  shutdown after its final frame. Its native stack did not establish the same cause.
- **Decision**. Load the shared ground clutter synchronously once per process. Keep the texture fallback order,
  scenery prefetch and parallel smoke workers. Accept possible extra startup cost to avoid the loader stall.
  Each smoke process has a private data directory on Windows and Linux, drains both output streams concurrently
  and fails on timeout or a reported object or RID leak. A timeout is a failed check even if a recording exists.
- **Ownership**. Stop playback while mixing can still run and prevent map exit from restarting menu music.
  Parent the harness garrison control and the warm-up stage immediately. Allocate price controls only for priced
  dialogs. A replay seek can remove a warm-up before its first draw.
- **Checks**. Repeat the two ridges scenarios, harness guard battle, graphics changes, town armies,
  exchange gestures, replay play-on and save/load together with eight workers. Inspect the save name and
  restored turn. The [smoke guide](../../docs/technical/development.md#godot-smoke-tests) covers the full suite.

### ADR-567: Phase 5 structure and build checks (2026-12-14)

**Status**: implemented

The fourth review found repeated screens and file lifecycles, and classes too large for the size limits.
Keep window state in town sections and share the resource picker, hero identity and document lifecycle.
The town picker supports direct exchanges, so the HUD uses it too, with the map market passed through to the commands.
Keep format, recovery and session transitions in each editor adapter. Core supplies fort projections and affordable trade amounts.
Separate placeholder families, shooting geometry, valuation and casting without changing battle step order or random draws.

Enforce warnings and locked, audited CI restores across projects. Set initial coupling ceilings by symbol kind to fit existing
composition roots and registries. Godot nodes transfer ownership to the scene tree and fixtures to the test runner, so disposal
diagnostics there are advisory. Keep leak detection in smoke. Count existing kind comparisons separately from switch tables,
and test event payloads by reflection and publication order through real command scenarios.

### ADR-568: Hero ids and fourth review follow-ups (2026-12-14)

**Status**: implemented

Hero placement and recruitment share one high-water mark. Format 50 adds an optional highestHeroId after deletion,
mirroring object ids (ADR-522). Old files start from the largest hero id still on the map. No transformation is required.
Undo of placement restores both counters. Deletion keeps the number reserved, including across a save. Older maps
cannot recover deletions they never recorded. Garrison heroes enter the initial scenario roster.

The editor's Seeds gallery keeps reports and uploaded thumbnails. Selecting a card generates the original template
and seed on a worker, trading selection latency for avoiding hundreds of retained game states. The minimap reuses
its buffers while rebuilding from the current viewer's knowledge, with a fresh layer for a different map.
Only visible artifact panels respond to drag changes.

The release script verifies the reviewed SHA-512 before extracting a download and requires audited locked restore.
Save names use the existing device-name rules. The generator squares a distance directly and AI ties compare ids
ordinally. Replay and work-count baselines are unchanged.

### ADR-569: Godot 4.8 and the .NET SDK (2026-12-14)

**Status**: implemented

Use the stable 4.8 .NET editor with Godot.NET.Sdk 4.8.0 for all three apps and the shared Godot libraries.
This supersedes the editor and SDK versions in ADR-001. Keep .NET 10 and the engine-free core. Pin NuGet
resolutions alongside the SDK. Match release templates to the editor's exact version, including releases with
no patch component. Use SpinBox.Format with catalog strings for translated units and labels.

On 4.8 a rapid town switch used up to 119 MiB transiently. Auto reserves 128 MiB per switch under
the same 1 GiB ceiling. Movie Maker workers prime button hover with their own input events. Only explicit
moves and clicks at the same point position the desktop pointer for controls that read its location.

### ADR-570: Treasury limits, dwelling stock and remote commands (2026-12-14)

**Status**: implemented

Keep the existing signed 32-bit resource fields. Add in 64 bits and saturate each sum so automatic grants
cannot turn a full treasury negative. Refuse voluntary trades and gifts that would lose resources before
debiting the sender. Limit the trade controls to what the receiving balance can hold.

The first stock of a newly built dwelling includes growth artifacts worn by the owner's heroes. AI construction
estimates use that same amount. This can change old replays in games that reached either corrected rule.

A host view exception still propagates under ADR-524. A remote command already in the log counts against
the client's window even in that case. The next poll sends pending updates. Refusals remain uncharged.

A joining client reconstructs a remembered gate from its last observed link id. Resolving the link requires
knowledge of the destination object. This does not transmit the exit position or inspect the host's live gate.

### ADR-640: Review boundaries for rules and views (2026-12-18)

**Status**: implemented

Keep AI, presentation, cursors and settings in Domain. Check compiled calls to internal setters, rule mutators and
the game random stream. The AI builds an isolated battle for estimates. Only the two independent rendering loops
in ShownRelief may use Parallel. The session exposes queries and keeps the selected turn for display. Settlement
uses the acting slot or the host slot. Starting play freezes map geometry and metadata.

Protocol 9 assigns logical member names to hero, visit and object views. The viewer determines which data is
present before serialization. One writer feeds the JSON payload and the change hash. Remaining nested types,
events and battles still use reflected layouts. Both peers must upgrade together.

Historical terrain and footprint decisions belong to the migration that consumes them. Unknown custom objects
reserve their origin because old files lack their footprint. A new catalog must not change the result of an upgrade.

Building effects use ordered registration. Schools share the guild effect. Determine eligibility for all unique
bonuses before recording visits because multiple bonuses may share a scope. The calendar order is also explicit
and tested because changing it can change replay draws.

### ADR-652: Rendered CI and deterministic checks (2026-12-19)

**Status** implemented

Run the three apps on a virtual display in CI. The dummy renderer reports zero triangles and cannot exercise
thumbnail drawing. Require nonzero geometry and enforce draw, triangle and memory budgets there. Measure frame
time on one fixed GPU because software rendering and runner contention distort it. Keep simulator speed limits
separate from unit tests. Drive TCP write and heartbeat deadlines with a controllable clock, and test generated
work by counts. Exercise replay on both shipping and CI platforms and run the Windows suite in Swedish to
expose accidental dependence on numeric formatting.

### ADR-655: Bounded searches and frame work (2026-12-19)

**Status** implemented

A route using gates must reach a first entrance and leave a last exit. Use those independent minima or a direct
walk, whichever is cheaper. This permits chains of free jumps without overestimating. Cache passability per
search and cursor movement days per hero and session stamp. Keep exploration in breadth-first order to preserve
AI tie breaks. The director yields between heroes while the simulator plays the same order without yielding.

The host keeps a per-viewer index of live objects. Visibility deltas include the date a remembered object left
sight. Ignore other players’ battle-only events when choosing what to refresh, but recheck battle aftermath.
The preview worker owns a battle copy and its random state. Resolve rewards on the game thread.

Recheck caravan reach each travel day. A longer open route credits days already travelled, a shorter one keeps
the promised arrival, and a route beyond reach uses the blocked-route refund. Replay reconstructs elapsed days
from commands. Digest 6 includes this progress. Records through version 5 retain the earlier caravan and
gate tie rules, including on subsequent saves, because choosing another equally cheap path can change play.

Run fairness directly after relief on the attempt worker (supersedes that part of ADR-537). Put record version
and save metadata before large payloads and probe only the root version before reading a current map.

### ADR-660: Map resource lifetime and buffer ownership (2026-12-19)

**Status** implemented

The [memory review](../../docs/papers/code-review-2026-12-18.md#memory-allocations-and-gc-pressure)
covers resources with several lifetimes. Drop the app’s references when leaving play. Collect managed
wrappers after the queued game node has left the tree. The performance probe measures the menu and the
next game separately from the eight handovers.

Keep the adventure terrain arrays across maps. Bake BC7 for colour with height and for normal XY with
roughness and occlusion, since both need four channels. Use BC1 for emission. Slot zero is a shader
fallback. Keep a source path for hardware without desktop compression and for changed layouts.
Share single-surface geometry with batch material overrides, winter foliage with an instance uniform
and mine effects with a fog sampler per level. Multi-surface meshes with different finishes still
need private bindings. A reflected transform needs reversed indices, including its LODs and shadows.

Each generation attempt owns its distance buffers through repairs. Each guard search returns its
temporary arrays even on failure. Guard strength stays 64-bit. A LAN sender owns a pooled frame
until enqueue, then the writer returns it after sending or discarding it. The wire format is unchanged.

Share a map document across editor checks until history moves. Give each worker a separate scenario.
Share only read-only UI styles. Scope building previews to their plots and grade slices to their view.

### ADR-666: Explicit LAN views and hot-seat resource lifetime (2026-12-19)

**Status** implemented

Protocol 10 defines the members of each Domain payload in ViewMembers, including nested values,
commands, events and battle state. Reflection binds those entries to storage. Adding a local field
cannot publish it. The same selection supplies the event subjects a viewer may witness and the
references checked on receipt. Both ends must agree on the schema. Keep host and client messages
in the text catalogue where they are displayed. Player names, addresses and saved map identifiers
remain data. Preserve map identifiers when the interface language changes.

A hot-seat handover can spend most of its time loading a newly visible district. With one town
layout kept, prepare files for the next two local players, covering small starts of up to 128
remembered objects apiece. A single player ahead was insufficient on dense maps in fast succession.
Keep the files separate from the shown viewer's batches and skip network sessions. Release batch
resources and drop model caches when retiring a game, never when merely hiding a level.
Give the game and editor room for the shader instances of a fully revealed dense map.

Test generator v40 against fixed seeds. Check terrain dominance per map and small-kind frequency
over three layouts, since settlements can cause equal counts on one layout. Keep the per-round
guard repair bounds, final count and determinism checks on a seed that exercises successive repairs.

### ADR-671: Durable memory for significant changes (2026-12-20)

**Status**: implemented

Agent sessions, branches and machines do not share working context. Before a change is called complete
or handed off, record any new game mechanic, substantial feature spanning systems, game or art-direction
change, or project-wide architecture, build or agent-workflow change in durable project memory.

Use an ADR to preserve the decision, rationale, scope and important constraints. The relevant human-facing
design or technical document states the current rules; the roadmap records progress and remaining work;
the active context points the next agent to those records and the next action. Reuse an existing ADR when
the change implements its decision unchanged. If the decision changes, add a later ADR that supersedes it;
never rewrite the old record. An undecided proposal belongs in open questions. Routine fixes and internal
implementation details that change no rule or direction do not need an ADR.

`AGENTS.md` and `CLAUDE.md` carry the same completion rule, and the invariant reviewer checks memory
coverage. This is a review guardrail, not an automatically enforced source check.

### ADR-745: Project skills and invariant review (2026-12-21)

**Status**: implemented

The same smoke fixtures, simulation experiments and asset probes serve several different questions.
Use project skills to select checks and interpret evidence for each task. Keep budgets, rules and
command definitions in their owning documents and tools so that changes have one source of truth.
The [development guide](../../docs/technical/development.md#working-with-agents) lists the workflows.

Use the existing invariant checklist for both Claude and the project-scoped Codex reviewer.
Separate read-only review from checks that write build outputs. A local memory checker catches
index and reference drift while the reviewer still judges decision coverage under ADR-671.

### ADR-746: Focused project context and verification (2026-12-21)

**Status**: implemented

The handoff had accumulated hundreds of lines of scenario instructions and the roadmap mostly
described delivered work. Keep the handoff short, route tasks by subject and separate open work
from delivery history. Retain the detailed handoff as dated evidence. Preserve decision numbers,
text and inbound links through stable directories when splitting presentation and technical guides.

Use the category tables for concise status labels and derive the indexes from decision headings
and those labels. One integrator allocates IDs and reconciles shared memory. Local tools check
links and coverage while the reviewer judges the substance of the change (ADR-671, ADR-745).
Research status belongs in a directory so historical reports remain intact.

Discover smoke scenarios from the runner itself to avoid a second roster. Use a read-only environment
report, path-based verification suggestions and paired captures to make checks reproducible.
Path matches and pixel differences still require interpretation. See the [workflow](../../docs/technical/agent-workflows.md).

### ADR-753: Claude Code uses the same project skills, through entries that point at them (ADR-745) (2026-12-24)

**Status**: implemented

The project skills of ADR-745 were written in `.agents/skills/`, which Codex reads. Claude Code finds project skills only in
`.claude/skills/`, so it had the release skill alone, and `CLAUDE.md` had missed the later additions to `AGENTS.md`.

Keep one text per skill, in `.agents/skills/`. Each has an entry in `.claude/skills/` with the same name and description, which is
what Claude Code chooses a skill by, and a line that points at the shared text. This mirrors the Codex reviewer, which points at the
Claude Code checklist. Links between the folders were rejected because Git on Windows checks a symlink out as a text file unless
`core.symlinks` is on, and full copies because they drift.

`AGENTS.md` and `CLAUDE.md` stay separate, since their commands differ (the guard is a hook in Claude Code and run by hand in Codex).
Their Rules sections are the same. The documentation check fails on a missing or stale entry, on a skill only Claude Code has and on
Rules that differ; an entry may add settings of its own to the front matter. The Commands sections are compared by hand. The
reviewer's checklist runs that check for documents, memory and agent files.

### ADR-756: The screens' own lines are all in the text tables, and a rule gives its reason as a key (ADR-496) (2026-12-24)

**Status**: implemented; the content's names, the shipped maps and the campaign are no longer in English only (ADR-773)

ADR-496 moved the menus first and left the other screens to follow. About 1,100 of 5,000 lines were in the tables, so a translation
would have covered a fifth of what the screens say, and a LAN client read refusals in its host's language.

Every line the game's and the editor's screens write themselves is now in `en.csv`: the new-game, HUD, hero, town and battle screens,
question cards, refusals, the lobby, the editor's steps, checks and reports, and what the map generator finds. `InfoSheets` returns
lines made of parts, each number named by its `InfoStat`, so a window no longer reads words back to find an icon (ADR-471).

- **A rule says why with a `KeyedLine`**: a key, its arguments and a count. Whoever shows it asks for its `Text`. Finished sentences in
  exceptions and events were rejected: the rules would have to read the language, which they must not (ADR-496).
- **On a LAN** the host sends the key and its arguments, for the lobby's map, settings and seats too, and each computer writes its own
  language (protocol 13, so the host and its clients need the same build). A client that lacks a line says something plainer, or leaves
  out a notice or a part of the lobby. A game's name in the list of LAN games stays in its host's language, for every version of the game
  reads that answer. A line may hold other lines, so a client measures a message's lines before it keeps them, all against one
  allowance: a hostile host could otherwise send one without end, or enough of them to stop the client.
- **What is made only to be shown** (a sheet, a finding, a report) is written at once with `Texts.Line`. A line kept in a static field
  or in the game's state would stay in the language it was made in. So a save no longer holds `versionWarning`, a finished line that no
  build read: the format keeps its version, and saves load both ways.
- **A control's text** without arguments is its key, which the engine writes again when the language changes. A label of more than one
  key ("Wait [W]") on a control that stays is written again by `WithLabel` or `Rewritten`. The engine finds no key inside a longer text,
  so a text read back from a control goes through `Texts.Shown` before more is joined to it.
- **A language changed during a game** reaches a view that is never opened anew (the map's and the battle's HUD, the game menu) through a
  refresh of its own; a window's lines change when it is next opened. Refreshing every view at once was rejected: a question card's
  refresh takes the keyboard from the menu in which the language is chosen.
- **An enum's values** are named by rows `name.<type>.<value>`, all of an enum or none. A value given as an argument is written by its
  name.
- **The state digest** writes a message's rewards in the built-in English whatever the language. New words in one of those rows change
  the digest of a save that waits at such a message, and need a digest version of their own.
- **English on purpose**: names and descriptions in the content tables, the shipped maps and campaigns, words kept in a map, a save or
  the command log, the help pages cut from the design documents, the engine's names of keys and its file dialog, what is wrong with a
  file or with an event's JSON, and reports for developers. `UiSourceScanTests` lists the files with their reasons. Why a simultaneous
  day is played again is among them: the command log holds it, and a key there needs a record version.

The scan for literal English covers the core as well as the UI. Three more scans find a control's plain line that is not its key, a key
inside a longer text and a finished line in a static field. A smoke run fails when a control, a menu or a 3D label shows a key or an
unfilled argument; it does not see text a control draws itself. Tests read refusals, question cards and a host's lines in the
pseudo-language, and check that the digest and a generated map do not follow the language or the tables.

### ADR-773: Five more languages: the content's English wording is what its translation is looked up by (owner, ADR-496, ADR-756, 2026-12-26)

**Status**: implemented

- **Owner**: a language selector in the settings, and Spanish, Italian, French, German and Russian beside English.
- **What was missing**: ADR-756 put every line of the screens into tables, yet the names and stories of the content (about 2,700 texts of
  creatures, buildings, spells, artifacts, heroes, map objects, maps and the campaign) were English only. The Language setting stood in a
  tab that the settings window leaves out before a game, so nobody could choose a language in the main menu.

**Decisions**
- **The English wording is the key.** `data/text/content/<language>.csv` holds `english,text`. The content, the shipped maps, saves, the
  command log, the digest and what a LAN host sends stay as they were, in English, and a language's words are put in where a text is shown.
  Rejected: a key per creature, building and map text, which every table, map file, save and record would have to carry, with new
  versions of the map, save and LAN formats; and a table per content file with a column for each language, which cannot hold the maps' texts.
- **Where it is looked up**: a text given to a line as an argument is translated by the line; a control that shows a name alone, by the engine;
  a text joined with more, drawn, measured or searched, by `Texts.Shown`. Rules never read a shown text.
- **Texts the game fills in** (a scroll's name, a generated quest's words, a rumour, a random map's name) are rows with `{arguments}` that
  recognise the finished text. So the state keeps one English text, and older saves are translated too. A host or a map's author can send any
  text, so only one of up to 400 characters is compared with the rows, and a name inside it is taken apart once more at most.
- **A table is read when its language is first shown**, so a player pays for English and their own language at the start, not for six.
- **The price**: two things of the same English name share one translation, and rewording an English name loses its translations until the
  tables follow. `tools/texts.cs` lists both cases, and a test fails when a language lacks more than 2 % or keeps as many stale rows.
  A word that a player or a map's author wrote is translated when it equals one of the content ("Griffin" as a hero's name).
- **The picker** stands above the tabs of the settings window, a globe beside a list of the languages by their own names: one place before and
  during a game, found by a player who cannot read the screen. The pseudo-language is offered only in builds for testing. The map editor
  follows the game's setting.
- **Letters**: Cinzel and Marcellus SC have no Cyrillic, so the body face's bold writes those letters in headings, until a carved face with
  Cyrillic (Forum by Denis Masharov, OFL, looked right in the game) is added. A test reads the faces' own tables and fails on a letter they lack. French parts its thousands with a no-break space, for no face has the narrow one.
- **In English only**: the editor's help pages, which are cut from the design documents, the engine's names of keys and its file dialog, what is
  wrong with a file, the description of a generated map and reports for developers.
- **The translations are the agent's.** They were checked by a program (arguments, plural forms, letters, conflicts) and read in samples and
  in the game's screens, not by people who speak the languages.

**Tests**: `TranslationTests` (coverage, arguments, plural forms, letters, no text translated twice), `ShownLanguageTests` (a game, a
generated map and a rumour are the same in every language; names in sentences; numbers), the smoke scenario `game-language`.
