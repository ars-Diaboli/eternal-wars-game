#!/usr/bin/env python3
"""Build two index-only LODs from each Godot mesh export in a scratch directory.

    python tools/geometry-simplify.py .shots/pilots --library path/to/meshoptimizer.dll

Each model.json keeps its original vertices. The sibling model.lod.json lists zero to
two index buffers per surface, in source order. Both levels start from the full mesh.
"""

import argparse
import ctypes as ct
import json
import math
from pathlib import Path


# https://github.com/zeux/meshoptimizer/blob/v1.1/src/meshoptimizer.h#L473
PERMISSIVE = 1 << 5
FLOATS = ct.POINTER(ct.c_float)
INDICES = ct.POINTER(ct.c_uint)


# Sample density (pixels on the longest axis), outline radius, azimuth count,
# then the LOD1 and LOD2 simplifier error limits. A wider band protects thin
# stems and small gaps. Only the reviewed opaque surfaces use these settings.
OUTLINES = {
    "obstacle_tundra_pine_gate_tundra": (320, 1, 8, 0.005, 0.009),
    "obstacle_tundra_spruce_bowl_tundra": (384, 2, 12, 0.0045, 0.006),
    "obstacle_tundra_stormfall_tundra": (384, 2, 12, 0.0045, 0.006),
    "obstacle_sand_tumble_snare_sand": (448, 2, 8, 0.004, 0.005),
    "obstacle_wasteland_rust_window_badlands": (320, 1, 8, 0.0035, 0.005),
    "setpiece_stone": (320, 1, 8, 0.006, 0.012),
}


def load_simplifier(path: Path):
    library = ct.CDLL(str(path.resolve(strict=True)))
    simplify = library.meshopt_simplifyWithAttributes
    simplify.restype = ct.c_size_t
    simplify.argtypes = [
        INDICES, INDICES, ct.c_size_t, FLOATS, ct.c_size_t, ct.c_size_t,
        FLOATS, ct.c_size_t, FLOATS, ct.c_size_t, ct.POINTER(ct.c_ubyte),
        ct.c_size_t, ct.c_float, ct.c_uint, FLOATS,
    ]
    return simplify


def floats(values):
    data = (ct.c_float * len(values))(*values)
    if not all(map(math.isfinite, data)):
        raise ValueError("non-finite vertex data")
    return data


def hull_locks(positions):
    """Keep the boulders' extreme points for all viewing directions, including at a low sun."""
    from scipy.spatial import ConvexHull
    hull = ConvexHull([positions[i:i + 3] for i in range(0, len(positions), 3)])
    locks = (ct.c_ubyte * (len(positions) // 3))()
    for i in hull.vertices:
        locks[i] = 1
    return locks


def outline_locks(positions, indices, density, radius, views):
    """Keep vertices near any projected boundary, including holes and detached pieces."""
    import numpy as np
    from PIL import Image, ImageDraw
    from scipy.ndimage import minimum_filter

    # Share the classification across UV and normal seams, never weld the mesh.
    points, mapping = np.unique(np.asarray(positions).reshape(-1, 3), axis=0, return_inverse=True)
    mapping = mapping.reshape(-1)
    triangles = mapping[indices].reshape(-1, 3)
    side = np.ptp(points, axis=0).max()
    if not math.isfinite(side) or side <= 0:
        raise ValueError("invalid surface extent")
    centered = (points - points.mean(axis=0)) * (density / side)
    locked = np.zeros(len(points), dtype=bool)
    for view in range(views + 1):
        # A ring of travel views and the editor's top-down view.
        yaw = math.tau * view / views
        tilt = 0 if view == views else math.radians(26.5)
        c, s = math.cos(yaw), math.sin(yaw)
        projected = centered @ np.array([[c, 0, -s],
                                         [s * math.cos(tilt), -math.sin(tilt), c * math.cos(tilt)]]).T
        pixels = np.rint(projected - projected.min(axis=0)).astype(np.int32) + radius + 1
        mask = Image.new("L", tuple(pixels.max(axis=0) + radius + 2))
        draw = ImageDraw.Draw(mask)
        for triangle in pixels[triangles].reshape(-1, 6).tolist():
            draw.polygon(triangle, fill=1)
        interior = minimum_filter(np.asarray(mask), 2 * radius + 1)
        locked |= interior[pixels[:, 1], pixels[:, 0]] == 0
    return (ct.c_ubyte * len(mapping)).from_buffer_copy(locked[mapping].astype(np.uint8))


def make_levels(surface, simplify, args, rock=False, outline=None, pinned=None, target_triangles=None):
    positions, indices = surface["positions"], surface["indices"]
    vertices = len(positions) // 3
    if len(positions) % 3 or len(indices) % 3:
        raise ValueError("expected XYZ positions and triangle indices")
    if any(type(i) is not int or not 0 <= i < vertices for i in indices):
        raise ValueError("invalid index in surface")
    name = surface["material"].lower()
    if len(indices) <= 3 or name.endswith(("_foliage", "stormfall_bark", "setpiece_leaves")):
        return []

    # Keep detached sprigs, branch tips and gaps in the arch within the silhouette budget.
    # Preserve the leaf cards and exposed dead branches above at both reduced levels.
    profile = OUTLINES.get(name, outline) if pinned is None else None
    defaults = profile[3:] if profile else ((0.006, 0.015) if rock else (0.003, 0.008))
    first = args.error1 if args.error1 is not None else defaults[0]
    second = args.error2 if args.error2 is not None else defaults[1]
    if not 0 <= first <= second <= 1:
        raise ValueError("require 0 <= error1 <= error2 <= 1")
    locks = hull_locks(positions) if rock else None
    if pinned is not None:
        if len(pinned) != vertices:
            raise ValueError("one lock required per vertex")
        locks = (ct.c_ubyte * vertices).from_buffer_copy(pinned)
    if profile:
        density, radius, views, limit1, limit2 = profile
        locks = outline_locks(positions, indices, density, radius, views)
        first, second = min(first, limit1), min(second, limit2)
    elif name.endswith("_tundra"):
        first, second = min(first, 0.0015), min(second, 0.0025)
    elif "tumble_snare" in name:
        # A detached stem crossed the two-pixel limit at the near switch.
        first, second = min(first, 0.00015), min(second, 0.0006)
    elif "rust_window" in name:
        first, second = min(first, 0.0007), min(second, 0.0012)

    # Interleave attributes for meshopt. Godot can omit either channel.
    streams, weights = [], []
    for name, width, weight in (("normals", 3, args.normal_weight), ("uv", 2, args.uv_weight),
                                ("uv2", 2, getattr(args, "motion_weight", 0))):
        stream = surface.get(name)
        if stream and len(stream) != vertices * width:
            raise ValueError(f"{name} length does not match positions")
        if stream and weight:
            streams.extend(stream[channel::width] for channel in range(width))
            weights.extend([weight] * width)
    attributes = floats([value for row in zip(*streams) for value in row]) if streams else None
    xyz, priorities = floats(positions), floats(weights) if weights else None
    source = (ct.c_uint * len(indices))(*indices)
    dest = (ct.c_uint * len(indices))()
    stride = ct.sizeof(ct.c_float)
    levels = []
    for divisor, error in ((2, first), (4, second)):
        target = 3 * max(1, target_triangles if target_triangles is not None else len(indices) // (3 * divisor))
        if rock:
            target = min(target, 3 * (6400 // divisor))
        count = simplify(
            dest, source, len(indices), xyz, vertices, 3 * stride,
            attributes, len(weights) * stride, priorities, len(weights), locks,
            target, error, PERMISSIVE if args.permissive else 0, None,
        )
        if count % 3 or count > len(indices):
            raise ValueError("invalid meshoptimizer output")
        if count and count < len(indices) and (not levels or count < len(levels[-1])):
            # If only the looser error allows a reduction, keep it in the second slot.
            if divisor == 4 and not levels:
                levels.append(indices)
            levels.append(dest[:count])
        if target_triangles is not None:
            break
    return levels


def process(path, simplify, args):
    source = json.loads(path.read_text(encoding="utf-8"))
    surfaces = source["surfaces"]
    output = []
    for i, surface in enumerate(surfaces):
        levels = make_levels(surface, simplify, args, rock=path.stem == "scenery_rock_large_rock")
        output.append(levels)
        counts = [len(surface["indices"]) // 3] + [len(level) // 3 for level in levels]
        print(f"{path.stem}[{i}] {surface['material']}    {' -> '.join(map(str, counts))} triangles")
    data = {"signature": source["signature"], "surfaces": output}
    path.with_suffix(".lod.json").write_text(json.dumps(data, separators=(",", ":")), encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--library", type=Path, required=True, help="meshoptimizer shared library")
    parser.add_argument("--error1", type=float, help="override relative error limit at 50%%")
    parser.add_argument("--error2", type=float, help="override relative error limit at 25%%")
    parser.add_argument("--normal-weight", type=float, default=0.5)
    parser.add_argument("--uv-weight", type=float, default=10.0)
    parser.add_argument("--permissive", action="store_true", help="allow collapses across attribute seams")
    args = parser.parse_args()
    if not all(0 <= weight and math.isfinite(ct.c_float(weight).value) for weight in (args.normal_weight, args.uv_weight)):
        parser.error("weights must be finite and nonnegative")
    paths = sorted(path for path in args.directory.glob("*.json") if not path.name.endswith(".lod.json"))
    if not paths:
        parser.error("no Godot mesh exports in the input directory")
    try:
        simplify = load_simplifier(args.library)
    except (OSError, AttributeError) as error:
        parser.error(str(error))
    for path in paths:
        try:
            process(path, simplify, args)
        except (ImportError, OSError, ValueError, KeyError, TypeError, OverflowError) as error:
            parser.error(f"{path}: {error}")


if __name__ == "__main__":
    main()
