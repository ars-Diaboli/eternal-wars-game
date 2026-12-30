"""Rebuild screened adventure obstacles and scenery from the full import (ADR-840)."""
import base64
import hashlib
import importlib
import json
from pathlib import Path
from types import SimpleNamespace
import zlib

import numpy as np

from geometry_levels import select_cuts

builder = importlib.import_module("geometry-simplify")
PROFILES = json.loads(Path(__file__).with_name("scenery-lod.json").read_text(encoding="utf-8"))


def encode_locks(pins):
    """Store one bit per source vertex, in the order exported by geometry-index.gd."""
    packed = np.packbits(pins, bitorder="little").tobytes()
    return base64.b64encode(zlib.compress(packed, 9)).decode("ascii")


def decode_locks(encoded, vertices):
    packed = zlib.decompress(base64.b64decode(encoded, validate=True))
    pins = np.unpackbits(np.frombuffer(packed, dtype=np.uint8), bitorder="little")
    if len(packed) != (vertices + 7) // 8 or pins[vertices:].any():
        raise ValueError("Invalid scenery vertex lock mask")
    return pins[:vertices]


def index_digest(cuts):
    # Equal triangle counts alone can't detect a different edge collapse.
    return hashlib.sha256(json.dumps(cuts, separators=(",", ":")).encode()).hexdigest()


def leaf_cards(indices, recipe):
    """Replay the reviewed triangulation of each consecutive card without joining leaves."""
    cards = np.asarray(indices).reshape(-1, 3 * recipe["width"])
    order = recipe.get("order", range(len(cards)))
    if sorted(order) != list(range(len(cards))):
        raise ValueError("Invalid scenery card order")
    output = []
    for card, choice in zip(order, recipe["choice"], strict=True):
        if not 0 <= choice < len(recipe["groups"]):
            raise ValueError("Invalid scenery leaf pattern")
        vertices = np.unique(cards[card])
        pattern = recipe["groups"][choice]
        if (len(vertices) != recipe["grid"] or not pattern or len(pattern) % 3
                or min(pattern) < 0 or max(pattern) >= len(vertices)):
            raise ValueError("Invalid scenery leaf card")
        output.extend(vertices[pattern].tolist())
    return output


def reduce_surface(surface, simplify, recipe):
    if isinstance(recipe, list):
        target, mask, *flags = recipe
        if flags not in ([], ["fine"]):
            raise ValueError("Invalid scenery reduction recipe")
        normal, uv, error = (.004, .007, .015) if flags else (.014, .012, .025)
    else:
        target, mask = recipe["target"], recipe["locks"]
        normal, uv, error = recipe["normal"], recipe["uv"], recipe["error"]
    if not 0 < target < len(surface["indices"]) // 3:
        raise ValueError("Invalid scenery reduction recipe")
    pins = decode_locks(mask, len(surface["positions"]) // 3)
    options = SimpleNamespace(normal_weight=normal, uv_weight=uv, permissive=True, error1=error, error2=error)
    cuts = builder.make_levels(surface, simplify, options, pinned=pins, target_triangles=target)
    if not cuts:
        raise ValueError("Expected a reduced scenery mesh")
    return cuts[0]


def obstacle_cut(surface, simplify, recipe, levels):
    if "grid" in recipe:
        return leaf_cards(surface["indices"], recipe)
    # Palm leaflets share a material with the trunk. Separate them before simplifying
    # the wood, and continue the far cut from the reviewed middle band if specified.
    source = levels[0] if recipe.get("from_medium") else surface["indices"]
    retained = []
    if "retain" in recipe:
        faces = np.asarray(source).reshape(-1, 3)
        mask = decode_locks(recipe["retain"], len(faces)).astype(bool)
        surface = dict(surface, indices=faces[~mask].ravel().tolist())
        retained = faces[mask].ravel().tolist()
        if "cards" in recipe:
            retained = leaf_cards(retained, recipe["cards"])
    elif recipe.get("from_medium"):
        surface = dict(surface, indices=source)
    cut = reduce_surface(surface, simplify, recipe) + retained
    # At UV seams the same position can have several atlas addresses.
    if "edits" in recipe:
        points = np.asarray(surface["positions"]).reshape(-1, 3)
        for offset, vertex in recipe["edits"]:
            if not 0 <= offset < len(cut) or not 0 <= vertex < len(points):
                raise ValueError("Invalid scenery UV correction")
            if not np.array_equal(points[cut[offset]], points[vertex]):
                raise ValueError("Scenery UV correction moved a vertex")
            cut[offset] = vertex
    if "restore" in recipe:
        # Restore complete disconnected components visible at the silhouette.
        original = np.asarray(source).reshape(-1, 3)
        restored = original[decode_locks(recipe["restore"], len(original)).astype(bool)]
        reduced = np.asarray(cut).reshape(-1, 3)
        belongs = np.isin(reduced, restored)
        if np.any(belongs.any(axis=1) != belongs.all(axis=1)):
            raise ValueError("Scenery restoration splits a connected component")
        cut = reduced[~belongs[:, 0]].ravel().tolist() + restored.ravel().tolist()
    return cut


def refine_bands(surfaces, cuts, targets, simplify):
    """Reduce selected bands independently with explicit locks or the full mesh outline."""
    result = []
    totals = [0, 0, 0]
    for surface, levels, pair in zip(surfaces, cuts, targets, strict=True):
        source = surface["indices"]
        pins = None
        bands = [source]
        for band, (target, error) in enumerate(zip(pair, (.012, .022), strict=True)):
            indices = levels[min(band, len(levels) - 1)] if levels else source
            if isinstance(target, dict):
                indices = reduce_surface(dict(surface, indices=indices), simplify, target)
            elif target:
                if not 0 < target < len(indices) // 3:
                    raise ValueError("Invalid scenery refinement target")
                if pins is None:
                    pins = builder.outline_locks(surface["positions"], source, 384, 1, 8)
                options = SimpleNamespace(normal_weight=.014, uv_weight=.012, permissive=True,
                                          error1=error, error2=error)
                reduced = builder.make_levels(dict(surface, indices=indices), simplify, options,
                                              pinned=pins, target_triangles=target)
                if not reduced:
                    raise ValueError("Expected a reduced scenery band")
                indices = reduced[0]
            if len(indices) > len(bands[-1]):
                raise ValueError("Scenery refinement increased triangle count")
            bands.append(indices)
        for i, indices in enumerate(bands):
            totals[i] += len(indices) // 3
        # A same-size far band cannot be stored as a separate Godot switch.
        if len(bands[2]) == len(bands[1]):
            bands.pop()
        result.append([] if bands == [source, source] else bands[1:])
    return result, totals


def restore_components(source, reduced, mask):
    """Keep complete components from the preceding band, including all their seam copies."""
    def select(indices, restore):
        triangles = np.asarray(indices).reshape(-1, 3)
        belongs = mask[triangles]
        if np.any(belongs.any(axis=1) != belongs.all(axis=1)):
            raise ValueError("Scenery restoration splits a connected component")
        return triangles[belongs[:, 0] == restore].ravel().tolist()

    return select(reduced, False) + select(source, True)


def scenery_levels(path, data, simplify, catalog):
    """Replay only the retained cuts. Evaluate the original catalog lazily for cheaper existing bands."""
    profile = PROFILES[path.stem]
    if data["signature"] != profile["signature"]:
        raise ValueError(f"{path.stem}: review scenery-lod.json against the changed import")
    surfaces = data["surfaces"]
    original = None
    cuts = []
    totals = [0, 0, 0]
    for i, (surface, recipes) in enumerate(zip(surfaces, profile["surfaces"], strict=True)):
        if len(recipes) > 2:
            raise ValueError(f"{path.stem}: too many scenery levels")
        source = surface["indices"]
        levels = []
        for band, recipe in enumerate(recipes):
            if recipe == "full":
                cut = source
            elif recipe == "catalog":
                if original is None:
                    original = catalog()
                previous = original[i]
                cut = previous[min(band, len(previous) - 1)] if previous else source
            elif isinstance(recipe, dict):
                cut = obstacle_cut(surface, simplify, recipe, levels)
            else:
                cut = reduce_surface(surface, simplify, recipe)
            levels.append(cut)
        cuts.append(levels)
    # Both cuts must be built before repairs. A far cut can depend on the
    # unmodified middle mesh, then take exposed parts from the repaired one.
    for slot, band, encoded in profile.get("repairs", []):
        if not 0 <= slot < len(cuts) or not 0 <= band < len(cuts[slot]):
            raise ValueError("Invalid scenery repair band")
        surface = surfaces[slot]
        mask = decode_locks(encoded, len(surface["positions"]) // 3)
        levels = cuts[slot]
        source = levels[band - 1] if band else surface["indices"]
        levels[band] = restore_components(source, levels[band], mask)
    for surface, levels in zip(surfaces, cuts, strict=True):
        bands = [surface["indices"], *levels]
        for j in range(3):
            totals[j] += len(bands[min(j, len(levels))]) // 3
    cuts, totals = select_cuts(surfaces, cuts, totals)
    if "refine" in profile:
        cuts, totals = refine_bands(surfaces, cuts, profile["refine"], simplify)
        cuts, totals = select_cuts(surfaces, cuts, totals)
    if totals != profile["counts"] or index_digest(cuts) != profile["digest"]:
        raise ValueError(f"{path.stem}: regenerated cuts differ from the reviewed scenery mesh")
    return cuts, totals
