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


def make_levels(surface, simplify, args):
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
    first, second = args.error1, args.error2
    if name.endswith("_tundra"):
        first, second = min(first, 0.0015), min(second, 0.0025)
    elif "tumble_snare" in name:
        # A detached stem crossed the two-pixel limit at the near switch.
        first, second = min(first, 0.00015), min(second, 0.0006)
    elif "rust_window" in name:
        first, second = min(first, 0.0007), min(second, 0.0012)

    # Interleave attributes for meshopt. Godot can omit either channel.
    streams, weights = [], []
    for name, width, weight in (("normals", 3, args.normal_weight), ("uv", 2, args.uv_weight)):
        stream = surface[name]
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
        target = 3 * max(1, len(indices) // (3 * divisor))
        count = simplify(
            dest, source, len(indices), xyz, vertices, 3 * stride,
            attributes, len(weights) * stride, priorities, len(weights), None,
            target, error, PERMISSIVE if args.permissive else 0, None,
        )
        if count % 3 or count > len(indices):
            raise ValueError("invalid meshoptimizer output")
        if count and count < len(indices) and (not levels or count < len(levels[-1])):
            # If only the looser error allows a reduction, keep it in the second slot.
            if divisor == 4 and not levels:
                levels.append(indices)
            levels.append(dest[:count])
    return levels


def process(path, simplify, args):
    source = json.loads(path.read_text(encoding="utf-8"))
    surfaces = source["surfaces"]
    output = []
    for i, surface in enumerate(surfaces):
        levels = make_levels(surface, simplify, args)
        output.append(levels)
        counts = [len(surface["indices"]) // 3] + [len(level) // 3 for level in levels]
        print(f"{path.stem}[{i}] {surface['material']}    {' -> '.join(map(str, counts))} triangles")
    data = {"signature": source["signature"], "surfaces": output}
    path.with_suffix(".lod.json").write_text(json.dumps(data, separators=(",", ":")), encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--library", type=Path, required=True, help="meshoptimizer shared library")
    parser.add_argument("--error1", type=float, default=0.003, help="relative error limit at 50%%")
    parser.add_argument("--error2", type=float, default=0.008, help="relative error limit at 25%%")
    parser.add_argument("--normal-weight", type=float, default=0.5)
    parser.add_argument("--uv-weight", type=float, default=10.0)
    parser.add_argument("--permissive", action="store_true", help="allow collapses across attribute seams")
    args = parser.parse_args()
    if not 0 <= args.error1 <= args.error2 <= 1:
        parser.error("require 0 <= error1 <= error2 <= 1")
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
        except (OSError, ValueError, KeyError, TypeError, OverflowError) as error:
            parser.error(f"{path}: {error}")


if __name__ == "__main__":
    main()
