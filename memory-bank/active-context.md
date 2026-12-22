# Active context

**22 December 2026** · Start with the [task map](context-map.md) and [open work](roadmap.md).
[Detailed reproduction notes](completed/handoff-2026-12-21.md) preserve previous checks and investigations.

## Current work

- **Graphics targets** (ADR-748, ADR-750, ADR-752). Use the [short integrated checks](../docs/technical/performance.md#game-timing).
  Use the [travel audit](../docs/technical/geometry.md#reading-the-csv) to evaluate [intake exceptions](../docs/papers/geometry-intake-2026-12-22.md).
  Review the [integrated resolution and LOD comparison](../docs/papers/integrated-map-detail-2026-12-22.md) before extending the static model pass.
  Investigate [handover spikes and variable editor painting](../docs/papers/native-map-detail-2026-12-22.md#large-map).
  Repeat the optimized editor checks on idle hardware.

- **Asset reuse**. Next, contrast the Ember March mine yards on either side of the ridge.
  Use the [district workshops and terrain edges](../docs/papers/asset-reuse-production.md#industrial-districts-and-terrain-edges)
  beside the regional ore mines and sawmills (ADR-751).
  Draw on the [road margins, mine equipment and forest details](../docs/papers/asset-reuse-production.md#roads-working-caves-and-forest-edges)
  to connect the yards to the landscape.
  Use the [assembly tools](../docs/technical/geometry.md#reusable-assemblies) for new variants.
  Place [farms and faction hamlets](../docs/papers/asset-reuse-production.md#cultivated-land-and-regional-hamlets)
  along settled roads where the approach stays clear.
  Use the [ruins and terrain pairs](../docs/papers/asset-reuse-production.md#forest-idols-fallen-castles-and-landforms)
  to distinguish the ridge and woodland edges.
  Follow the [shipped map plan](../docs/papers/asset-reuse-plan.md#step-6-use-the-parts-to-improve-shipped-maps).
  Keep the [eight protected pairs](../docs/technical/asset-pipeline.md#nature-texture-tiers) intact.
- **Battle controls**. Repeat the [focus and cancellation checks](../docs/papers/battle-scene-plan.md#battle-input-and-compatibility)
  with a physical controller. Cell targeting still uses the mouse.
- **Creature motion** (ADR-749). Use the [feathered flyer checks](../docs/papers/battle-scene-plan.md#feathered-flyers)
  when changing flight, rebirth or rider poses. Compare [weapons on foot](../docs/papers/battle-scene-plan.md#weapons-on-foot)
  at first strike, contact and shot release. Check both wings and weapons against the next rank.
- **Battle rendering**. Investigate [entry stalls](../docs/papers/battle-scene-plan.md#isolated-entry-and-zoom-repeats)
  and check [battle landscapes](../docs/design/presentation/battle.md#battle-screen)
  at both zoom limits. Repeat the [siege checks](../docs/papers/battle-scene-plan.md#siege-camera-checks)
  after changes to the street, gate or keep.
- **UI**. Follow the [screen decisions](../docs/papers/game-ui-review-2026-12-20.md).
  The horse for Move and alternative map level selector remain studies.
- **Performance**. Keep the fully revealed dense stress case separate from
  [normal-sight targets](../docs/papers/geometry-performance-2026-12-20.md#hardware-targets).
  See [review follow-ups](roadmap.md#code-health-fifth-review-report).

## Open work

- Implement [garrison sight on capture](roadmap.md#decided-to-build) (MAP-38, ADR-520).
  Check fog, simulator comparisons and golden games.
- Measure tier-five and ability upgrade worth (ADR-507). Investigate the prologue seed 1 stall.
  Border Watch's story remains provisional.
- Human checks remain for Ember March, prologue lessons and the editor's 15-minute first-use test.
- Use matching LAN builds for view schema changes. Keep remaining decisions in
  [open questions](open-questions.md) and current rules in [docs](../docs/README.md).

## Agent workflow

Use [focused checks](../docs/technical/testing.md#choosing-checks) and the
[shared reviewer](../docs/technical/agent-workflows.md#working-with-agents) (ADR-745).
Use [targeted lookup](README.md#targeted-lookup) and the [research directory](../docs/papers/README.md)
when following older guidance (ADR-746). Replace resolved items here. Preserve procedures in their owning guide.
