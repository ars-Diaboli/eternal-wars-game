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

builder = importlib.import_module("geometry-simplify")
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
    locked = np.ctypeslib.as_array(builder.outline_locks(surface["positions"], surface["indices"], 320, 1, 8))
    # guard_idle compensates for 69% of camera yaw and all but 0.24 radians
    # of pitch. Include head-on and both directions of the breathing turn.
    for yaw in (-0.4, 0, 0.4):
        for tilt in (math.pi / 2 - 0.24, math.pi / 2):
            grid = pixels(project(points, yaw, tilt), scale) + 4
            silhouette = mask(grid, surface["indices"])
            inside = minimum_filter(silhouette, 7, mode="constant")
            locked[~inside[grid[:, 1], grid[:, 0]]] = 1
    return locked


def checked(surface, side, simplify, retry=False, woody=False, pinned=None, attempts=3):
    # Alpha coverage cannot be inferred from geometry. Preserve all card triangles.
    name = surface["material"].lower()
    # These surfaces encode moving parts in UV2 or identify entrances by light.
    # Their rest poses alone cannot establish a safe cut.
    if name in {"minemotion", "mineair", "mineheat", "millsaw", "sails", "paddles", "portal", "glow"}:
        return [], 0
    if surface["cutout"] or name.endswith(("_leaves", "_twigs", "_foliage")):
        return [], 0
    profile = (384, 2, 12, 0.002, 0.004) if retry else (320, 1, 8, 0.004, 0.008)
    if name == "paint":
        levels = builder.make_levels(surface, simplify, OPTIONS, pinned=guard_locks(surface))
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
        for view in range(9):
            xy = project(points, view * math.pi / 4, 0 if view == 8 else math.radians(26.5))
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
        if failed:
            levels[level] = source if level == 0 else levels[0]
            rejected += 1
    if len(levels) == 2 and levels[0] == levels[1]:
        levels.pop()
    if levels == [source]:
        levels.clear()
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
