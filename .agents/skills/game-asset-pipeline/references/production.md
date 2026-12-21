# Asset production checks

## Brief and reuse

Match two nearby shipped examples for terrain palette, faction silhouette, lighting and scale. Compare interactive and decorative objects side by side. At normal travel zoom at 2560 × 1440, apply the 2 px² threshold and intake caps. Aim for 50–100% more geometry and visible detail on interactables than similarly sized scenery. Specify entrance, footprint, fitted dimensions and cap before modeling.

For settlements and interactables, trace the asset ID through tools/site-models.py, site_*.py, mine-models.py, pickup-models.py and fishing-equipment.py as relevant. Read [assembly results](../../../../docs/papers/asset-reuse-production.md#interactable-parts). Prefer a parameterized part to duplicated meshes. Check tools/test_model_parts.py and regenerate only intended outputs. Review unrelated consumers of a modified common part.

## Geometry and paint

- Identify which axis varies. Geometry LOD, texture tier and shadow proxy have separate costs. Use [imported levels](../../../../docs/technical/geometry.md#measure-imported-levels) and tools/geometry-pairs.json to trace the pair. Compare both directions through the transition at a fixed heading. Check ground contact, canopy coverage, alpha edges and shadow continuity.
- Follow [nature texture tiers](../../../../docs/technical/asset-pipeline.md#nature-texture-tiers). Preserve the separate pairs for Cotton Hummock, Roped Lava and Sea Cobbles. Compare mesh, UV and material bindings before sharing another scene.
- Follow [shared object finishes](../../../../docs/technical/asset-pipeline.md#shared-object-finishes) and tools/object_finishes.py for workshop surfaces. Inspect the material audit and matching tests. Check near and far examples across sites, towns, mines and pickups for unintended recolouring.
- For portrait changes use [guard paint](../../../../docs/technical/asset-pipeline.md#guard-paint) and tools/test_guard_paint.py. Compare the source portrait with both world tiers.

## Evidence

Check changed file paths, catalog IDs, LFS objects, per-app imports and audit findings against baseline. Inspect representative map and editor frames at the intended size. Report package bytes, resident memory and frame times separately. Use the same pack entry set for size comparisons and rendering-performance for timing claims.
