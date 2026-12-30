"""Replay the reviewed edge collapses on opaque walkable cover (ADR-840)."""
import json
from pathlib import Path

import numpy as np

from deadtree_lod import collapse
from geometry_levels import select_cuts

PROFILES = json.loads(Path(__file__).with_name("cover-lod.json").read_text(encoding="utf-8"))


def cover_levels(path, data):
    profile = PROFILES[path.stem]
    if data["signature"] != profile["signature"]:
        raise ValueError(f"{path.stem}: review cover-lod.json against the changed import")
    (surface,) = data["surfaces"]
    if surface["cutout"] or not surface["material"].startswith("Ground cover "):
        raise ValueError(f"{path.stem}: expected opaque ground cover")
    if len(profile["levels"]) != 2 or not any(profile["levels"]):
        raise ValueError(f"{path.stem}: expected two cover bands and at least one cut")

    positions = np.asarray(surface["positions"]).reshape(-1, 3)
    uv = np.asarray(surface["uv"], dtype=np.float32).reshape(len(positions), 2)
    points, groups = np.unique(positions, axis=0, return_inverse=True)
    groups = groups.ravel()
    copies = [[] for _ in points]
    for i, group in enumerate(groups):
        copies[group].append(i)

    # As on dead trees, offsets refer to the current flat list, including any
    # earlier collapses. Empty passes retain that level's preceding geometry.
    source = np.asarray(surface["indices"]).reshape(-1, 3)
    faces = source
    totals, levels = [len(faces)], []
    for band, passes in enumerate(profile["levels"]):
        # A separately reviewed far mesh can retain a different set of stems
        # from the middle mesh. Replay its complete sequence from the import.
        if band == 1 and profile.get("far_from_source", False):
            faces = source
        for batch in passes:
            faces = collapse(faces, batch, groups, copies, uv)
        if not len(faces) or (passes and len(faces) >= totals[-1]):
            raise ValueError(f"{path.stem}: invalid cover reduction")
        totals.append(len(faces))
        if passes or not levels:
            levels.append(faces.ravel().tolist())
    return select_cuts([surface], [levels], totals)
