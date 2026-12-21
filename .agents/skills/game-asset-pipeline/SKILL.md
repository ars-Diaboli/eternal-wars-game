---
name: game-asset-pipeline
description: Prepare and verify Eternal Wars models, scenery, textures and icons. Use for asset reuse, procedural assembly, geometry budgets, catalog placement, LODs, shared finishes and guard paint.
---
# Game asset pipeline

Before commissioning or generating art, search the catalog, model packs, shared materials and generators for a compatible source. Record what can be reused and what genuinely needs new work. Follow the [production checks](references/production.md) for the affected stages.

Before generating geometry set the fitted size and triangle cap in the brief using [authoring limits](../../../docs/technical/geometry.md#authoring-limits). Run `dotnet run --file tools/geometry-audit.cs` after generation.

For adventure map art, apply the [map readability guidelines](../../../docs/design/presentation/adventure-map.md#adventure-map-readability)
when writing the brief and when reviewing the asset in its surroundings.

Start at docs/README.md for the matching content brief and prompts, then docs/technical/setup.md under Outside the repository and docs/technical/asset-pipeline.md under Nature models. Check the asset folder's credits and existing naming conventions.

- Inspect source scale, axes, pivot, bounds, footprint, entrances and camera angle. For UI sheets check cell padding, transparency, silhouette at actual display size and cursor hotspots. Verify rights and keep originals available.
- Read the target tool's help and inspect its output paths. For scenery use tools/nature-models.py with source packs, tools/model-packs for recorded metadata and tools/scenery-rows.py for catalog rows. Check terrain, seating, facing, weights and collisions. Keep generated IDs stable.
- Measure before simplifying. Preserve originals with tools/simplify-models.py --keep, compare with tools/compare-models.py and review silhouettes, normals, vertex colours and alpha edges at game zoom. Check light variants with tools/model-textures.py. Keep full and light variants consistent.
- Verify Git LFS content and import each affected app sequentially. Review metadata changes against the initial working tree. Test catalog and texture rules, then inspect matching editor and game smoke frames. For dense scenery check performance budgets and generated-map pins. Report missing source packs, visual tradeoffs and actual measured savings.
