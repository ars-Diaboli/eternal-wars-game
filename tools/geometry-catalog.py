"""Generate and screen index-only levels for a directory of geometry-index exports."""
import argparse
import csv
import importlib
import json
import math
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import binary_dilation, minimum_filter
from conifer_lod import CONIFERS, leaf_levels

builder = importlib.import_module("geometry-simplify")
PROTECTED = {
    "obstacle_creosote", "obstacle_dry_bunchgrass", "obstacle_dune_rose",
    "obstacle_gale_cedar", "obstacle_oat_hummock", "obstacle_prickly_pear",
    "obstacle_sage_fault", "scenery_fungus_ring", "scenery_mire_large_wet",
    "scenery_mire_medium_wet", "scenery_pond_large_wet", "scenery_river_sedge",
    "scenery_ruins_small_cold", "scenery_ruins_small_wet", "clutter_blackthorn",
    "clutter_dry_rosette", "clutter_horsetail", "clutter_horsetail_clump",
    "clutter_iron_nodules", "clutter_sea_thrift", "clutter_soft_rush",
    "clutter_split_pods", "clutter_sundew", "clutter_wood_chips",
}
OPTIONS = argparse.Namespace(normal_weight=0.02, uv_weight=0.01, permissive=True,
                             error1=None, error2=None)


def project(points, yaw, tilt):
    c, s = math.cos(yaw), math.sin(yaw)
    return points @ np.array([[c, 0, -s],
                              [s * math.cos(tilt), -math.sin(tilt), c * math.cos(tilt)]]).T


def mask(xy, indices):
    image = Image.new("1", tuple(xy.max(axis=0) + 2))
    draw = ImageDraw.Draw(image)
    for triangle in xy[indices].reshape(-1, 6).tolist():
        draw.polygon(triangle, fill=1)
    return np.asarray(image)


def pixels(points, scale):
    return np.rint((points - points.min(axis=0)) * scale).astype(np.int32) + 1


def equivalent_side(surfaces, guard=False):
    # Use the projected union, so overlapping surfaces don't count twice.
    points = np.vstack([np.asarray(s["positions"]).reshape(-1, 3) for s in surfaces])
    offset = 0
    indices = []
    for surface in surfaces:
        indices.append(np.asarray(surface["indices"]) + offset)
        offset += len(surface["positions"]) // 3
    scale = 384 / np.ptp(points, axis=0).max()
    sides = []
    for yaw in (-45, 0, 45):
        xy = project(points, math.radians(yaw * 0.31), math.pi / 2 - 0.24) if guard else project(
            points, math.radians(yaw), math.radians(26.5))
        sides.append(math.sqrt(mask(pixels(xy, scale), np.concatenate(indices)).sum()) / scale)
    return round(sum(sides) / len(sides), 5)


def guard_locks(surface):
    """Keep the front-facing outline and thin moving parts through the guard shader's tilt."""
    points = np.asarray(surface["positions"]).reshape(-1, 3)
    scale = 384 / np.ptp(points, axis=0).max()
    locked = np.zeros(len(points), dtype=np.uint8)
    # guard_idle compensates for 69% of camera yaw and all but 0.24 radians
    # of pitch. Include head-on and both directions of the breathing turn.
    for yaw in (-0.4, 0, 0.4):
        for tilt in (math.pi / 2 - 0.24, math.pi / 2):
            grid = pixels(project(points, yaw, tilt), scale) + 4
            silhouette = mask(grid, surface["indices"])
            inside = minimum_filter(silhouette, 5, mode="constant")
            locked[~inside[grid[:, 1], grid[:, 0]]] = 1
    return locked


def guard_views(points, motion):
    """Sample both sides of the idle stroke after guard_idle.gdshader's camera compensation."""
    upper = np.clip((points[:, 1] - .13) / .76, 0, 1)
    upper = upper**2 * (3 - 2 * upper)
    wing, tail = motion.T
    for phase in (0.7, 2.1, 4.9):
        x, y, z = points.T.copy()
        turn = math.sin(phase * .53) * math.cos(phase * .28)
        flap = (wing % 1) * np.sin(phase * 2.26 - abs(x) * 2.1)
        x += upper * .015 * turn
        y += upper * .013 * math.sin(phase) + flap * .057
        z += upper * (.014 * math.cos(phase) - x * turn * .15) + flap * .135
        x += .018 * tail * np.sin(phase + x * 6)
        y += (wing > .95) * .034 * math.sin(phase * 2.26 - 1.8)
        for yaw in (-.24, 0, .24):
            yield project(np.column_stack((x, y, z)), yaw, math.pi / 2 - .24)


def atlas_locks(surface):
    """Keep every copy of a position shared by separate texture islands."""
    points = np.asarray(surface["positions"]).reshape(-1, 3)
    uv = np.asarray(surface["uv"]).reshape(len(points), 2)
    _, mapping = np.unique(points, axis=0, return_inverse=True)
    mapping = mapping.ravel()
    lo = np.full(uv.shape, np.inf)
    hi = -lo
    np.maximum.at(hi, mapping, uv)
    np.minimum.at(lo, mapping, uv)
    return np.any(hi[mapping] != lo[mapping], axis=1).astype(np.uint8)


def checked(surface, side, simplify, retry=False, woody=False, pinned=None, attempts=3, motion=None, refine=False):
    # Alpha coverage cannot be inferred from geometry. Preserve all card triangles.
    name = surface["material"].lower()
    # These surfaces encode moving parts in UV2 or identify entrances by light.
    # Their rest poses alone cannot establish a safe cut.
    if name in {"minemotion", "mineair", "mineheat", "millsaw", "sails", "paddles", "portal", "glow"}:
        return [], 0
    if surface["cutout"] or name.endswith(("_leaves", "_twigs", "_foliage")):
        return [], 0
    profile = (384, 2, 12, 0.002, 0.004) if retry else (320, 1, 8, 0.004, 0.008)
    if refine:
        options = argparse.Namespace(**vars(OPTIONS))
        scale = .5 ** max(0, 3 - attempts)
        options.error1, options.error2 = .002 * scale, .005 * scale
        if motion is not None:
            options.motion_weight = .15
        else:
            options.normal_weight = .002
            options.uv_weight = .025 if name == "setpiece_stone" else .003
        levels = builder.make_levels(surface, simplify, options, pinned=pinned)
    elif name == "paint":
        raise ValueError("guards need motion-aware reduction")
    elif woody and not retry:
        # A thin branch can have no interior vertices at all. Try a tight
        # geometric error bound first, then test the same nine projections.
        options = argparse.Namespace(**vars(OPTIONS))
        options.error1, options.error2 = 0.0015, 0.004
        levels = builder.make_levels(surface, simplify, options, pinned=pinned)
    else:
        levels = builder.make_levels(surface, simplify, OPTIONS, outline=profile)
    # The 1080p travel mask lost coverage even with the bark held at full detail.
    # Keep the ground silhouette through the first switch.
    if name == "obstacle_tundra_larch_hollow_tundra" and levels:
        levels = [surface["indices"], levels[-1]]
    if name == "obstacle_sand_creosote_sand" and levels:
        # This small shrub still reaches the first threshold at 6 m.
        levels = [surface["indices"], levels[0]] if levels[0] != surface["indices"] else []
    points = np.asarray(surface["positions"]).reshape(-1, 3)
    source = surface["indices"]
    rejected = 0
    locks = np.zeros(len(points), dtype=np.uint8) if pinned is None else pinned.copy()
    for level, cut in enumerate(levels):
        if cut == source:
            continue
        # Reject cuts that lose or add coverage beyond one neighbouring pixel at
        # the upper edge of their overlap. Test each surface even when occluded.
        failed = False
        if refine and name == "setpiece_stone":
            # A large new UV span can pull the bank texture across the pond
            # without changing its outline. Retry with those endpoints pinned.
            uv = np.asarray(surface["uv"]).reshape(-1, 2)
            original = np.asarray(source).reshape(-1, 3)
            limit = max(.13, np.ptp(uv[original], axis=1).max())
            faces = np.asarray(cut).reshape(-1, 3)
            stretched = faces[np.ptp(uv[faces], axis=1).max(axis=1) > limit]
            if len(stretched):
                locks[stretched] = 1
                failed = True
        views = [project(points, view * math.pi / 4, 0 if view == 8 else math.radians(26.5))
                 for view in range(9)]
        if motion is not None:
            views.extend(guard_views(points, motion))
        for xy in views:
            grid = pixels(xy, (160, 50)[level] / side)
            reduced = mask(grid, cut)
            expanded = binary_dilation(reduced)
            def differences(indices):
                full = mask(grid, indices)
                return (full & ~expanded) | (reduced & ~binary_dilation(full))
            missed = differences(source)
            if level and levels[0] != source:
                missed |= differences(levels[0])
            if missed.any():
                failed = True
                if not woody:
                    break
                # Lock only the branch neighbourhood responsible for a failed
                # silhouette. Keep all copies of the position across UV seams.
                near = binary_dilation(missed, iterations=3)
                locks[near[grid[:, 1], grid[:, 0]]] = 1
                if refine:
                    # The pixel may lie midway along a long, thin triangle.
                    # Pin the endpoints even when neither is near the pixel.
                    triangles = np.asarray(source).reshape(-1, 3)
                    lo = grid[triangles].min(axis=1)
                    hi = grid[triangles].max(axis=1)
                    area = near.astype(np.int32).cumsum(0).cumsum(1)
                    x, y = (lo - 1).T
                    u, v = hi.T
                    locks[triangles[area[v, u] + area[y, x] > area[v, x] + area[y, u]]] = 1
        if failed:
            levels[level] = source if level == 0 else levels[0]
            rejected += 1
    if len(levels) == 2 and levels[0] == levels[1]:
        levels.pop()
    if levels == [source]:
        levels.clear()
    if refine:
        if rejected and attempts:
            safer, failures = checked(surface, side, simplify, woody=True, pinned=locks,
                                      attempts=attempts - 1, motion=motion, refine=True)
            if safer and (not levels or (len(safer[0]), len(safer[-1])) < (len(levels[0]), len(levels[-1]))):
                return safer, rejected + failures
        return levels, rejected
    if (rejected or woody) and not retry and name != "paint":
        if woody and rejected and attempts and locks.any() and not np.array_equal(locks, pinned):
            safer, failures = checked(surface, side, simplify, woody=True, pinned=locks, attempts=attempts - 1)
        else:
            safer, failures = checked(surface, side, simplify, retry=not woody)
        if safer and (not levels or len(safer[0]) < len(levels[0]) or
                      ((len(safer[0]) == len(levels[0]) if woody else safer[0] == levels[0])
                       and len(safer[-1]) < len(levels[-1]))):
            return safer, rejected + failures
    return levels, rejected


def build(job):
    path, library = job
    simplify = builder.load_simplifier(library)
    data = json.loads(path.read_text(encoding="utf-8"))
    surfaces = data["surfaces"]
    side = equivalent_side(surfaces, guard=path.stem.startswith("guard_"))
    cuts = []
    totals = [0, 0, 0]
    rejected = 0
    for surface in surfaces:
        if path.stem in CONIFERS and len(cuts) == 1:
            levels, failures = leaf_levels(surfaces, side), 0
        elif path.stem.startswith("guard_"):
            points = np.asarray(surface["positions"]).reshape(-1, 3)
            motion = np.asarray(surface["uv2"]).reshape(len(points), 2)
            # Do not collapse across discontinuous animation groups.
            locked = np.zeros(len(points), dtype=np.uint8)
            groups = np.floor(motion[:, 0]) + (motion[:, 0] > .95)
            triangles = np.asarray(surface["indices"]).reshape(-1, 3)
            locked[triangles[np.ptp(groups[triangles], axis=1) > 0]] = 1
            if path.stem in {"guard_necropolis_bone-dragon", "guard_inferno_imp"}:
                # The rib and wing outlines passed offline but shifted at travel zoom.
                locked |= guard_locks(surface)
            levels, failures = checked(surface, side, simplify, woody=True, pinned=locked, motion=motion, attempts=5, refine=True)
        elif path.stem in PROTECTED:
            locked = np.zeros(len(surface["positions"]) // 3, dtype=np.uint8)
            if surface["material"].lower() == "setpiece_stone":
                locked = atlas_locks(surface)
            elif path.stem == "obstacle_creosote":
                locked = np.ctypeslib.as_array(builder.outline_locks(surface["positions"], surface["indices"], 320, 3, 16))
            elif path.stem.startswith("obstacle_"):
                locked = np.ctypeslib.as_array(builder.outline_locks(surface["positions"], surface["indices"], 480, 1, 8))
            levels, failures = checked(surface, side, simplify, woody=True, pinned=locked, attempts=6, refine=True)
            # The far cut opened a hole in a petal at 1080p and on zoom reversal.
            if path.stem == "obstacle_dune_rose":
                levels = levels[:1]
        else:
            levels, failures = checked(surface, side, simplify, woody=path.stem.startswith(("tree_", "deadtree_", "shrub_")))
        rejected += failures
        cuts.append(levels)
        sizes = [len(surface["indices"])] + [len(level) for level in levels]
        for i in range(3):
            totals[i] += sizes[min(i, len(sizes) - 1)] // 3
    output = {"signature": data["signature"], "side": side, "surfaces": cuts}
    path.with_suffix(".lod.json").write_text(json.dumps(output, separators=(",", ":")), encoding="utf-8")
    return [path.stem, side, *totals, cuts.count([]), rejected]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--library", type=Path, required=True)
    parser.add_argument("--jobs", type=int, default=5)
    args = parser.parse_args()
    paths = sorted(p for p in args.directory.glob("*.json") if not p.name.endswith(".lod.json"))
    if not paths:
        parser.error("no exports found")
    with ProcessPoolExecutor(args.jobs) as pool, (args.directory / "levels.csv").open(
            "w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(["model", "side", "full", "medium", "low", "uncut_surfaces", "rejected_cuts"])
        writer.writerows(pool.map(build, ((p, args.library) for p in paths)))


if __name__ == "__main__":
    main()
