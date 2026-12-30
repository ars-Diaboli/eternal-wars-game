"""Reproduce the reviewed static interactable cuts from imported surfaces (ADR-841)."""
import json
from pathlib import Path
from types import SimpleNamespace

import numpy as np

from deadtree_lod import collapse, vertex_copies
from geometry_levels import select_cuts
from scenery_lod import builder, decode_locks, index_digest

PROFILES = json.loads(Path(__file__).with_name("object-lod.json").read_text(encoding="utf-8"))


def reduce_surface(surface, simplify, recipe):
    target, mask, normal, uv, error = recipe
    if not 0 < target < len(surface["indices"]) // 3:
        raise ValueError("Invalid object reduction target")
    pins = decode_locks(mask, len(surface["positions"]) // 3)
    options = SimpleNamespace(normal_weight=normal, uv_weight=uv, permissive=True, error1=error, error2=error)
    cuts = builder.make_levels(surface, simplify, options, pinned=pins, target_triangles=target)
    if not cuts:
        raise ValueError("Expected a reduced object surface")
    return cuts[0]


def object_levels(path, data, simplify, catalog):
    profile = PROFILES[path.stem]
    if data["signature"] != profile["signature"]:
        raise ValueError(f"{path.stem}: review object-lod.json against the changed import")
    surfaces = data["surfaces"]
    original = None

    def source(i, recipe):
        nonlocal original
        if recipe == "full":
            return surfaces[i]["indices"]
        if recipe in ("catalog1", "catalog2"):
            if original is None:
                original = catalog()
            return original[i][0 if recipe == "catalog1" else 1]
        return reduce_surface(surfaces[i], simplify, recipe)

    def assemble(i, recipe, previous):
        if not isinstance(recipe, dict):
            return source(i, recipe)
        if "collapses" in recipe:
            # A far cut can retain the original collapse sequence even if the
            # middle cut failed its visual check and was restored independently.
            if recipe.get("from_full"):
                previous = surfaces[i]["indices"]
            groups, copies, uv = vertex_copies(surfaces[i])
            normals = np.asarray(surfaces[i]["normals"], dtype=np.float32).reshape(len(groups), 3)
            faces = np.asarray(previous).reshape(-1, 3)
            for batch in recipe["collapses"]:
                faces = collapse(faces, batch, groups, copies, uv, normals=normals)
            if not 0 < faces.size < len(previous):
                raise ValueError(f"{path.stem}: invalid object collapse")
            return faces.ravel().tolist()
        # A silhouette pass can still lose the key on a gate or the inscription on
        # the sphinx. Keep selected faces of those components in their source order.
        result = []
        for base, mask in recipe["parts"]:
            triangles = np.asarray(source(i, base)).reshape(-1, 3)
            keep = decode_locks(mask, len(triangles)).astype(bool)
            result.extend(triangles[keep].ravel().tolist())
        return result

    cuts = []
    totals = [0, 0, 0]
    for i, (surface, recipes) in enumerate(zip(surfaces, profile["surfaces"], strict=True)):
        if len(recipes) > 2:
            raise ValueError(f"{path.stem}: too many object levels")
        levels = []
        for recipe in recipes:
            levels.append(assemble(i, recipe, levels[-1] if levels else surface["indices"]))
        cuts.append(levels)
        bands = [surface["indices"], *levels]
        for j in range(3):
            totals[j] += len(bands[min(j, len(levels))]) // 3
    cuts, totals = select_cuts(surfaces, cuts, totals)
    if totals != profile["counts"] or index_digest(cuts) != profile["digest"]:
        raise ValueError(f"{path.stem}: regenerated cuts differ from the reviewed object")
    return cuts, totals
