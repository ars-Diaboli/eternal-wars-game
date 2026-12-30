"""Reproduce the reviewed cuts of the four shared adventure map rocks (ADR-840)."""
import importlib
import json
from pathlib import Path
from types import SimpleNamespace

import numpy as np

builder = importlib.import_module("geometry-simplify")
PROFILES = json.loads(Path(__file__).with_name("rock-lod.json").read_text(encoding="utf-8"))


def rock_levels(path, data, side, simplify, catalog_levels, atlas_locks, screen):
    profile = PROFILES[path.stem]
    if data["signature"] != profile["signature"]:
        raise ValueError(f"{path.stem}: review rock-lod.json against the changed import")
    if len(profile["levels"]) != 2:
        raise ValueError(f"{path.stem}: expected two rock cuts")
    (surface,) = data["surfaces"]
    positions, source = surface["positions"], surface["indices"]
    height = np.asarray(positions).reshape(-1, 3)[:, 1]
    cuts = []
    for level, recipe in enumerate(profile["levels"]):
        if recipe.get("use_catalog"):
            # Medium and huge already have cheaper far meshes. Keep the original
            # catalog reduction independent of the new middle cut.
            original, _, _ = catalog_levels(path, [surface.copy()], side, simplify, False, None, None)
            if level != 1 or len(original[0]) != 2 or len(original[0][1]) != 3 * recipe["triangles"]:
                raise ValueError(f"{path.stem}: review the changed catalog far cut")
            cuts.append(original[0][1])
            continue

        pins = atlas_locks(surface)
        # A ground threshold keeps both the footprint and convex hull. The small
        # far cut uses only seam and sample pins to meet its lower budget.
        ground = recipe.get("ground_height")
        if "ground_fraction" in recipe:
            ground = recipe["ground_fraction"] * height.max()
        if ground is not None:
            pins |= np.ctypeslib.as_array(builder.hull_locks(positions))
            pins[height < ground] = 1
        if level == 0:
            pins |= np.ctypeslib.as_array(builder.outline_locks(positions, source, 384, 1, 8))
        pins[recipe["pins"]] = 1
        options = SimpleNamespace(normal_weight=.04, uv_weight=.012, permissive=True,
                                  error1=recipe["error"], error2=recipe["error"])
        reduced = builder.make_levels(surface, simplify, options, pinned=pins, target_triangles=recipe["target"])
        if not reduced or len(reduced[0]) > 3 * recipe["target"]:
            raise ValueError(f"{path.stem}: LOD{level + 1} missed its rock triangle budget")
        cuts.append(reduced[0])

    rejected, _ = screen(surface, side, cuts.copy(), woody=True, pinned=None, motion=None, refine=True)
    if rejected:
        raise ValueError(f"{path.stem}: rock silhouette missed offline coverage")
    return [cuts], [len(source) // 3, *(len(cut) // 3 for cut in cuts)]
