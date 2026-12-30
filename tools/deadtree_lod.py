"""Replay the reviewed branch collapses on the imported dead trees (ADR-839)."""
import json
from pathlib import Path

import numpy as np

PROFILES = json.loads(Path(__file__).with_name("deadtree-lod.json").read_text(encoding="utf-8"))


def vertex_copies(surface):
    """Group imported seam vertices by exact position, retaining import order."""
    points = np.asarray(surface["positions"]).reshape(-1, 3)
    uv = np.asarray(surface["uv"], dtype=np.float32).reshape(len(points), 2)
    unique, groups = np.unique(points, axis=0, return_inverse=True)
    groups = groups.ravel()
    copies = [[] for _ in unique]
    for i, group in enumerate(groups):
        copies[group].append(i)
    return groups, copies, uv


def collapse(faces, batch, groups, copies, uv, *, normals=None):
    """Offsets are one-based in the flat index list at the start of this pass.

    Positive collapses to the next corner of that triangle, negative to the previous.
    """
    edges = np.asarray(batch)
    if not batch or edges.dtype.kind != "i" or np.any(edges == 0) or np.any(abs(edges) > faces.size):
        raise ValueError("Invalid dead tree corner")
    row, corner = np.divmod(abs(edges) - 1, 3)
    source = groups[faces[row, corner]]
    target = groups[faces[row, (corner + np.sign(edges)) % 3]]
    # Two sides of an end ring may taper to the same tip. No source may
    # move twice or be another collapse's destination in the same pass.
    moved_groups = set(source)
    if len(moved_groups) != len(source) or not moved_groups.isdisjoint(target):
        raise ValueError("Conflicting dead tree collapses")
    remap = np.arange(len(groups))
    for a, b in zip(source, target):
        # Move every copy across the seam. Break ties in import order.
        for i in copies[a]:
            distance = np.abs(uv[copies[b]] - uv[i]).sum(axis=1)
            if normals is not None:
                # Hard edges on polished pickups can share UVs. Match the
                # reviewed weighting so a side face keeps its own highlights.
                distance += 3 * (1 - (normals[copies[b]] * normals[i]).sum(axis=1))
            remap[i] = copies[b][distance.argmin()]
    moved = remap[faces]
    a, b, c = groups[moved].T
    return moved[(a != b) & (b != c) & (c != a)]


def deadtree_levels(path, data):
    profile = PROFILES[path.stem]
    if data["signature"] != profile["signature"]:
        raise ValueError(f"{path.stem}: review deadtree-lod.json against the changed import")
    if len(profile["levels"]) != 2 or not all(profile["levels"]):
        raise ValueError(f"{path.stem}: expected two dead tree cuts")
    (surface,) = data["surfaces"]
    groups, copies, uv = vertex_copies(surface)
    faces = np.asarray(surface["indices"]).reshape(-1, 3)
    levels, totals = [], [len(faces)]
    # LOD2 continues from LOD1, in surviving triangle order.
    for passes in profile["levels"]:
        for batch in passes:
            faces = collapse(faces, batch, groups, copies, uv)
        if not 0 < len(faces) < totals[-1]:
            raise ValueError(f"{path.stem}: invalid dead tree reduction")
        levels.append(faces.ravel().tolist())
        totals.append(len(faces))
    return [levels], totals
