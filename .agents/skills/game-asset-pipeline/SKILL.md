---
name: game-asset-pipeline
description: Prepare and verify Eternal Wars 3D models, map scenery, textures, icons and game art. Use for intake, catalog placement, LOD or texture optimization and visual quality checks.
---
# Game asset pipeline

For adventure map art, apply the [map readability guidelines](../../../docs/design/presentation.md#adventure-map-readability)
when writing the brief and when reviewing the asset in its surroundings.

Start at docs/README.md for the matching content brief and prompts, then docs/technical/development.md under Outside the repository and Nature models. Check the asset folder's credits and existing naming conventions.

- Inspect source scale, axes, pivot, bounds, footprint, entrances and camera angle. For UI sheets check cell padding, transparency, silhouette at actual display size and cursor hotspots. Verify rights and keep originals available.
- Read the target tool's help and inspect its output paths. For scenery use tools/nature-models.py with source packs, tools/model-packs for recorded metadata and tools/scenery-rows.py for catalog rows. Check terrain, seating, facing, weights and collisions. Keep generated IDs stable.
- Measure before simplifying. Preserve originals with tools/simplify-models.py --keep, compare with tools/compare-models.py and review silhouettes, normals, vertex colours and alpha edges at game zoom. Check light variants with tools/model-textures.py. Keep full and light variants consistent.
- Verify Git LFS content and import each affected app sequentially. Review metadata changes against the initial working tree. Test catalog and texture rules, then inspect matching editor and game smoke frames. For dense scenery check performance budgets and generated-map pins. Report missing source packs, visual tradeoffs and actual measured savings.
