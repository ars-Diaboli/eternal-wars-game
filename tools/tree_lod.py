"""Fit the reviewed tree and shrub crowns to whole-model budgets (ADR-837, ADR-838)."""
import importlib
import json
import math
from pathlib import Path
from types import SimpleNamespace

import numpy as np
from PIL import Image

from scenery_lod import index_digest

builder = importlib.import_module("geometry-simplify")
PROFILES = json.loads(Path(__file__).with_name("tree-lod.json").read_text(encoding="utf-8"))
SHRUB_PROFILES = json.loads(Path(__file__).with_name("shrub-lod.json").read_text(encoding="utf-8"))


def card_groups(faces, vertex_count):
    """Keep connected strips together, ordered by their first vertex in the import."""
    roots = np.arange(vertex_count)
    while True:
        before = roots.copy()
        np.minimum.at(roots, faces.ravel(), np.repeat(roots[faces].min(axis=1), 3))
        roots = roots[roots]
        if np.array_equal(before, roots):
            break
    _, groups = np.unique(roots[faces[:, 0]], return_inverse=True)
    cards = [[] for _ in range(groups.max() + 1)]
    for i, group in enumerate(groups):
        cards[group].append(i)
    return cards, groups


def exposure(points, faces, uv, opaque, side, groups):
    """Count frontmost opaque samples at eight azimuths and directly overhead."""
    scores = []
    for yaw in [*range(-180, 180, 45), None]:
        a = math.radians(yaw or 0)
        tilt = math.radians(26.5 if yaw is not None else 0)
        right = [math.cos(a), 0, -math.sin(a)]
        eye = [math.sin(a)*math.sin(tilt), math.cos(tilt), math.cos(a)*math.sin(tilt)]
        projected = points @ np.stack([right, np.cross(right, eye), eye]).T * 144 / side
        projected[:, :2] -= projected[:, :2].min(axis=0)

        # Enumerate pixel centres inside each triangle's screen bounds.
        triangles = projected[faces]
        lower = np.ceil(triangles[:, :, :2].min(axis=1)).astype(int)
        upper = np.floor(triangles[:, :, :2].max(axis=1)).astype(int)
        size = np.maximum(0, upper - lower + 1)
        count = size.prod(axis=1)
        index = np.repeat(np.arange(len(faces)), count)
        offset = np.arange(len(index)) - np.repeat(count.cumsum() - count, count)
        x = lower[index, 0] + offset % size[index, 0]
        y = lower[index, 1] + offset // size[index, 0]
        origin, b, c = triangles.transpose(1, 0, 2)
        u, v = b - origin, c - origin
        det = u[:, 0]*v[:, 1] - u[:, 1]*v[:, 0]
        dx, dy = x - origin[index, 0], y - origin[index, 1]
        with np.errstate(divide="ignore", invalid="ignore"):
            r = (dx*v[index, 1] - dy*v[index, 0]) / det[index]
            s = (dy*u[index, 0] - dx*u[index, 1]) / det[index]
        inside = (r >= 0) & (s >= 0) & (r+s <= 1)
        i, r, s = index[inside], r[inside], s[inside]
        tex = uv[faces[i]]
        sample = tex[:, 0]*(1-r-s)[:, None] + tex[:, 1]*r[:, None] + tex[:, 2]*s[:, None]
        tx, ty = ((sample % 1) * opaque.shape[::-1]).astype(int).T
        valid = opaque[ty, tx]
        depth = (origin[i, 2] + u[i, 2]*r + v[i, 2]*s)[valid]
        pixel = (x[inside] + y[inside]*int(projected[:, 0].max()+2))[valid]
        front = np.full(pixel.max(initial=0)+1, -np.inf)
        np.maximum.at(front, pixel, depth)
        hits = groups[i[valid][depth == front[pixel]]]
        scores.append(np.bincount(hits, minlength=groups.max()+1))
    # Protect cards exposed from just one direction as well as consistent contributors.
    return np.mean(scores, axis=0) + .65*np.max(scores, axis=0)


def strip_corners(card):
    """Keep the original winding when replacing the known two-strip card by a quad."""
    if len(card) != 12:
        return None
    a, b, left, right, c, d = card[[0, 4, 2, 1, 11, 8]]
    if not np.array_equal(card, [a, right, left, a, b, right, left, right, d, left, d, c]):
        return None
    return card[[0, 8, 11, 0, 4, 8]]


def operations(cards, points, uv, score, side):
    """Rank straightening a bent strip and removing a card by exposure per triangle saved."""
    choices = []
    for k, card in enumerate(cards):
        quad = strip_corners(card)
        if quad is None:
            continue
        a, b, left, right, c, d = card[[0, 4, 2, 1, 11, 8]]
        if uv[a, 1] == uv[c, 1]:
            continue
        t = (uv[left, 1] - uv[a, 1]) / (uv[c, 1] - uv[a, 1])
        delta = points[[left, right]] - points[[a, b]]*(1-t) - points[[c, d]]*t
        bend = np.linalg.norm(delta, axis=1).max() / side
        choices.append(((score[k]+.2)*min(.46, bend*12)/2, k, quad))
    for k, card in enumerate(cards):
        choices.append(((score[k]+.2)/(len(card)//3), k, None))
    return sorted(choices, key=lambda op: op[0])


def branch_level(wood, simplify, pins, target, error):
    args = SimpleNamespace(normal_weight=.006, uv_weight=.001, permissive=True, error1=error, error2=error)
    levels = builder.make_levels(wood, simplify, args, pinned=pins, target_triangles=target)
    return levels[0] if levels else wood["indices"]


def shrub_cards(leaves, recipe, pinned=None, flatten_card=strip_corners):
    """Replay the approved card edits. Each key identifies the first triangle of a connected card."""
    if "drop" not in recipe and "flatten" not in recipe:
        return leaves["indices"]
    faces = np.array(leaves["indices"]).reshape(-1, 3)
    parts, _ = card_groups(faces, len(leaves["positions"]) // 3)
    drop, flatten = set(recipe.get("drop", [])), set(recipe.get("flatten", []))
    if drop & flatten or (drop | flatten) - {part[0] for part in parts}:
        raise ValueError("Invalid or conflicting shrub card edits")
    remaining = []
    for part in parts:
        card = faces[part].ravel()
        if pinned is None or not pinned[card].any():
            if part[0] in drop:
                continue
            if part[0] in flatten:
                card = flatten_card(card)
                if card is None:
                    raise ValueError("Expected a two-strip leaf card")
        remaining.extend(card.tolist())
    if not remaining:
        raise ValueError("A shrub cut must keep some foliage")
    return remaining


def shrub_levels(path, data, simplify, extra=None):
    profile = SHRUB_PROFILES[path.stem]
    if data["signature"] != profile["signature"]:
        raise ValueError(f"{path.stem}: review shrub-lod.json against the changed import")
    if extra is not None and "digest" in profile:
        raise ValueError(f"{path.stem}: review shrub-lod.json before applying new silhouette constraints")
    return card_levels(data, profile, simplify, extra)


def restore_parts(source, reduced, previous, keep):
    """Replace exposed stems or leaf cards with the same components from the preceding band."""
    faces = np.asarray(source["indices"]).reshape(-1, 3)
    labels = np.zeros(len(source["positions"]) // 3, dtype=int)
    parts, groups = card_groups(faces, len(labels))
    if any(i < 0 or i >= len(parts) for i in keep):
        raise ValueError("Invalid tree component")
    labels[faces.ravel()] = np.repeat(groups, 3)

    def select(indices, restore):
        triangles = np.asarray(indices).reshape(-1, 3)
        mask = np.isin(labels[triangles[:, 0]], keep)
        return triangles[mask == restore].ravel().tolist()

    return select(reduced, False) + select(previous, True)


def ordered_parts(source, indices, tail):
    """Keep the reviewed draw order of cards and stems restored during silhouette checks."""
    faces = np.asarray(source["indices"]).reshape(-1, 3)
    labels = np.zeros(len(source["positions"]) // 3, dtype=int)
    _, groups = card_groups(faces, len(labels))
    labels[faces.ravel()] = np.repeat(groups, 3)
    triangles = np.asarray(indices).reshape(-1, 3)
    ids = labels[triangles[:, 0]]
    if tail == "source":
        return triangles[np.argsort(ids, kind="stable")].ravel().tolist()
    rank = {key: i + 1 for i, key in enumerate(tail)}
    if len(rank) != len(tail) or rank.keys() - set(ids):
        raise ValueError("Invalid tree component order")
    order = np.argsort([rank.get(key, 0) for key in ids], kind="stable")
    return triangles[order].ravel().tolist()


def refine_branch(wood, reduced, simplify, recipe):
    """Rebuild one exposed stem independently, leaving the rest of the wood unchanged."""
    faces = np.asarray(wood["indices"]).reshape(-1, 3)
    pins = np.zeros(len(wood["positions"]) // 3, dtype=np.uint8)
    parts, _ = card_groups(faces, len(pins))
    part = recipe["part"]
    if not 0 <= part < len(parts):
        raise ValueError("Invalid branch component")
    stem = faces[parts[part]].ravel().tolist()
    if set(recipe["pins"]) - set(stem):
        raise ValueError("Branch pin outside the selected component")
    pins[recipe["pins"]] = 1
    replacement = branch_level(dict(wood, indices=stem), simplify, pins, recipe["target"], recipe["error"])
    return restore_parts(wood, reduced, replacement, [part])


def collapse_stems(indices, pairs):
    """Apply the remaining signed bark collapses without changing surviving face order."""
    remap = dict(pairs)
    vertices = set(indices)
    if len(remap) != len(pairs) or remap.keys() - vertices or set(remap.values()) - (vertices - remap.keys()):
        raise ValueError("Invalid stem collapse")
    faces = np.array([remap.get(i, i) for i in indices]).reshape(-1, 3)
    return faces[np.all(np.diff(np.sort(faces, axis=1), axis=1) != 0, axis=1)].ravel().tolist()


def card_levels(data, profile, simplify, extra=None):
    if len(profile["levels"]) != 2:
        raise ValueError("Expected two foliage cuts")
    wood, leaves = data["surfaces"]
    cuts = [[], []]
    totals = [sum(len(s["indices"]) for s in data["surfaces"]) // 3]
    # Each band was checked independently. A pinned stem at travel distance
    # need not constrain the far cut, where it may be hidden by other cards.
    for recipe in profile["levels"]:
        pins = np.zeros(len(wood["positions"]) // 3, dtype=np.uint8)
        pins[recipe["wood"]] = 1
        if extra is not None:
            pins |= extra[0]
        branches = branch_level(wood, simplify, pins, recipe["target"], recipe["error"])
        if "branch" in recipe:
            branches = refine_branch(wood, branches, simplify, recipe["branch"])
        foliage = shrub_cards(leaves, recipe, extra[1] if extra is not None else None, flatten_card=palm_corners)
        for i, (surface, indices) in enumerate(zip(cuts, (branches, foliage))):
            if "restore" in recipe:
                source = data["surfaces"][i]
                previous = surface[-1] if surface else source["indices"]
                indices = restore_parts(source, indices, previous, recipe["restore"][i])
            if i == 0 and "collapse" in recipe:
                indices = collapse_stems(indices, recipe["collapse"])
            if recipe.get("order") and recipe["order"][i]:
                indices = ordered_parts(data["surfaces"][i], indices, recipe["order"][i])
            if not surface or len(indices) < len(surface[0]):
                surface.append(indices)
        totals.append(sum(len(surface[-1]) for surface in cuts) // 3)
    if "digest" in profile and (totals != profile["counts"] or index_digest(cuts) != profile["digest"]):
        raise ValueError("Regenerated foliage differs from the reviewed cuts")
    return cuts, totals


def palm_corners(card):
    """The oil palm also has strips with the opposite diagonal in the lower half."""
    if len(card) == 12:
        right, a, left, b, d, c = card[[0, 1, 2, 3, 8, 11]]
        if np.array_equal(card, [right, a, left, b, a, right, right, left, d, d, left, c]):
            return card[[3, 1, 11, 3, 11, 8]]
    return strip_corners(card)


def palm_stem(faces, uv, count):
    """Retain the UV seam while tapering three-sided rings along a frond to its tip."""
    ids = np.unique(faces)
    rows = []
    for height in np.unique(uv[ids, 1]):
        ring = ids[uv[ids, 1] == height]
        # Complete cross sections have four sides and a repeated seam vertex.
        if len(ring) == 5:
            rows.append(ring[np.argsort(uv[ring, 0])][[0, 1, 3, 4]])
    if not 2 <= count <= len(rows):
        raise ValueError("Not enough complete palm stem rings")
    rings = [rows[i] for i in np.rint(np.linspace(0, len(rows) - 1, count)).astype(int)]
    result = []
    for lower, upper in zip(rings, rings[1:]):
        for a, b, c, d in zip(lower, lower[1:], upper, upper[1:]):
            result.extend([a, d, b, a, c, d])
    tip = ids[np.argmax(uv[ids, 1])]
    if tip in rings[-1]:
        raise ValueError("Expected a tapered palm stem tip")
    for a, b in zip(rings[-1], rings[-1][1:]):
        result.extend([a, tip, b])
    return np.asarray(result).tolist()


def palm_levels(wood, leaves, profile, simplify):
    # Reducing all wood together can remove entire frond supports inside the crown.
    # Component zero is the trunk. The stems follow it in the signed import.
    uv = np.asarray(wood["uv"]).reshape(-1, 2)
    faces = np.asarray(wood["indices"]).reshape(-1, 3)
    parts, _ = card_groups(faces, len(uv))
    trunk = dict(wood, indices=faces[parts[0]].ravel().tolist())
    cuts = [[], []]
    totals = [len(faces) + len(leaves["indices"]) // 3]
    for recipe in profile["levels"]:
        pins = np.zeros(len(uv), dtype=np.uint8)
        pins[recipe["wood"]] = 1
        branches = branch_level(trunk, simplify, pins, recipe["target"], recipe["error"]).copy()
        for i in range(1, profile["stems"] + 1):
            stem = faces[parts[i]]
            branches.extend(stem.ravel().tolist() if i in recipe["keep"] else palm_stem(stem, uv, recipe["rings"]))
        for i in profile["details"]:
            branches.extend(faces[parts[i]].ravel().tolist())
        foliage = shrub_cards(leaves, recipe, flatten_card=palm_corners)
        cuts[0].append(branches)
        cuts[1].append(foliage)
        totals.append((len(branches) + len(foliage)) // 3)
    if totals != profile["counts"] or index_digest(cuts) != profile["digest"]:
        raise ValueError("Regenerated palm differs from the reviewed cuts")
    return cuts, totals


def tree_levels(path, data, side, simplify, extra=None):
    profile = PROFILES[path.stem]
    if data["signature"] != profile["signature"]:
        raise ValueError(f"{path.stem}: review tree-lod.json pins against the changed import")
    wood, leaves = data["surfaces"]
    if "levels" in profile:
        if "digest" not in profile or "counts" not in profile:
            raise ValueError(f"{path.stem}: reviewed tree levels require counts and an index digest")
        if extra is not None:
            raise ValueError(f"{path.stem}: review tree-lod.json before applying new silhouette constraints")
        if "stems" in profile:
            return palm_levels(wood, leaves, profile, simplify)
        return card_levels(data, profile, simplify)
    trunk, crown = (np.asarray(s["positions"], dtype=float).reshape(-1, 3) for s in (wood, leaves))
    points = np.vstack([trunk, crown])
    crown -= (points.min(axis=0) + points.max(axis=0))/2
    faces = np.array(leaves["indices"]).reshape(-1, 3)
    uv = np.array(leaves["uv"]).reshape(-1, 2)
    components, groups = card_groups(faces, len(crown))
    cards = [faces[part].ravel() for part in components]
    protected = set(groups[profile["leaves"]])
    pins = np.zeros(len(trunk), dtype=np.uint8)
    pins[profile["wood"]] = 1
    if extra is not None:
        pins |= extra[0]
        protected.update(groups[extra[1][faces].any(axis=1)])
    with Image.open(path.with_suffix(".leaves.png")) as image:
        opaque = np.asarray(image.convert("RGBA"))[:, :, 3] >= 99
    score = exposure(crown, faces, uv, opaque, side, groups)
    choices = operations(cards, crown, uv, score, side)
    wood_count = len(wood["indices"])//3
    totals = [wood_count + len(faces)]
    cuts = [[], []]
    for share, bark, error, limit in [(.60, .38, .012, 13), (.36, .205, .031, 35)]:
        branches = branch_level(wood, simplify, pins, round(bark*wood_count), error)
        remaining = cards.copy()
        total = len(branches)//3 + len(faces)
        for _, k, replacement in choices:
            if total <= math.floor(share*totals[0]):
                break
            if k in protected or remaining[k] is None or (replacement is None and score[k] > limit):
                continue
            total -= len(remaining[k])//3 - (0 if replacement is None else len(replacement)//3)
            remaining[k] = replacement
        foliage = np.concatenate([card for card in remaining if card is not None]).tolist()
        for surface, indices in zip(cuts, (branches, foliage)):
            if not surface or len(indices) < len(surface[0]):
                surface.append(indices)
        totals.append(sum(len(surface[-1]) for surface in cuts)//3)
    return cuts, totals
