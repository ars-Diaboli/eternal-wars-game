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


def reduce_surface(surface, simplify, recipe):
    target, mask, *flags = recipe
    if flags not in ([], ["fine"]) or not 0 < target < len(surface["indices"]) // 3:
        raise ValueError("Invalid scenery reduction recipe")
    pins = decode_locks(mask, len(surface["positions"]) // 3)
    normal, uv, error = (.004, .007, .015) if flags else (.014, .012, .025)
    options = SimpleNamespace(normal_weight=normal, uv_weight=uv, permissive=True, error1=error, error2=error)
    cuts = builder.make_levels(surface, simplify, options, pinned=pins, target_triangles=target)
    if not cuts:
        raise ValueError("Expected a reduced scenery mesh")
    return cuts[0]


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
            else:
                cut = reduce_surface(surface, simplify, recipe)
            levels.append(cut)
        cuts.append(levels)
        bands = [source, *levels]
        for j in range(3):
            totals[j] += len(bands[min(j, len(levels))]) // 3
    cuts, totals = select_cuts(surfaces, cuts, totals)
    if totals != profile["counts"] or index_digest(cuts) != profile["digest"]:
        raise ValueError(f"{path.stem}: regenerated cuts differ from the reviewed scenery mesh")
    return cuts, totals
