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
        if "parts" in recipe:
            # Keep identifying details in source order. The gold pile uses
            # these faces as the starting mesh for its edge collapses.
            previous = []
            for base, mask in recipe["parts"]:
                triangles = np.asarray(source(i, base)).reshape(-1, 3)
                keep = decode_locks(mask, len(triangles)).astype(bool)
                previous.extend(triangles[keep].ravel().tolist())
            # Repair individual outline corners in the assembled index buffer.
            # Keep the original material, UVs and vertex attributes.
            for offset, vertex in recipe.get("corners", []):
                if not 0 <= offset < len(previous) or not 0 <= vertex < len(surfaces[i]["positions"]) // 3:
                    raise ValueError(f"{path.stem}: invalid object corner")
                previous[offset] = vertex
                start = offset - offset % 3
                if len(set(previous[start:start + 3])) != 3:
                    raise ValueError(f"{path.stem}: collapsed object triangle")
            if "collapses" not in recipe:
                return previous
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
        raise ValueError(f"{path.stem}: unknown object cut")

    cuts = []
    totals = [0, 0, 0]
    visible = profile.get("visible", [None] * len(surfaces))
    for i, (surface, recipes, masks) in enumerate(zip(surfaces, profile["surfaces"], visible, strict=True)):
        if len(recipes) > 2:
            raise ValueError(f"{path.stem}: too many object levels")
        levels = []
        for recipe in recipes:
            levels.append(assemble(i, recipe, levels[-1] if levels else surface["indices"]))
        # Replay both bands before omitting hidden faces. Far collapses address
        # corners in the untrimmed middle mesh. A single mask serves both bands.
        if masks is not None:
            if len(masks) not in (1, 2):
                raise ValueError(f"{path.stem}: invalid visibility masks")
            source_bands = levels or [surface["indices"]]
            levels = []
            for j, mask in enumerate(masks):
                indices = source_bands[min(j, len(source_bands) - 1)]
                if mask is not None:
                    triangles = np.asarray(indices).reshape(-1, 3)
                    keep = decode_locks(mask, len(triangles)).astype(bool)
                    indices = triangles[keep].ravel().tolist()
                if not indices or levels and len(indices) >= len(levels[0]):
                    raise ValueError(f"{path.stem}: invalid visible face count")
                levels.append(indices)
        cuts.append(levels)
        bands = [surface["indices"], *levels]
        for j in range(3):
            totals[j] += len(bands[min(j, len(levels))]) // 3
    cuts, totals = select_cuts(surfaces, cuts, totals)
    if totals != profile["counts"] or index_digest(cuts) != profile["digest"]:
        raise ValueError(f"{path.stem}: regenerated cuts differ from the reviewed object")
    return cuts, totals
