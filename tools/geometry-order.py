#!/usr/bin/env python3
"""Audit packed Godot surfaces and stage safe LOD triangle permutations.

Run through geometry-order.ps1. The main and shadow passes have different
vertices. Never share a remap between them or across material boundaries.
"""

import argparse
import base64
import csv
import json
import math
import struct
from pathlib import Path

from geometry_locality import Locality


def decode(encoded):
    return base64.b64decode(encoded, validate=True)


def unpack(encoded, kind):
    data = decode(encoded)
    if not data or len(data) % (3 * struct.calcsize(kind)):
        raise ValueError("expected complete XYZ points or triangle triples")
    return list(struct.unpack(f"<{len(data) // struct.calcsize(kind)}{kind}", data))


def records(streams, count):
    raw = [decode(s) for s in streams]
    if not raw or any(not s or len(s) % count for s in raw):
        raise ValueError("invalid packed vertex stream length")
    fields = [(s, len(s) // count) for s in raw]
    return [b"".join(s[i * size:(i + 1) * size] for s, size in fields) for i in range(count)]


def cleaned(indices, mapping, points):
    """Try exact welding and zero-area removal off-line, including post-quantization collapses."""
    result = []
    for i in range(0, len(indices), 3):
        a, b, c = (mapping[k] for k in indices[i:i + 3])
        x, y, z = points[a]
        u, v, w = points[b]
        r, s, t = points[c]
        u, v, w, r, s, t = u - x, v - y, w - z, r - x, s - y, t - z
        if u * s != v * r or u * t != w * r or v * t != w * s:
            result.extend((a, b, c))
    return result


def choose(metrics, explore=False):
    """Keep fetch and both cache models at least as good. Allow 0.25% raster noise."""
    base = metrics["stock"]
    allowed = [name for name, trial in metrics.items()
               if all(trial[k] <= base[k] for k in ("cache16", "cache32", "fetch_bytes"))
               and trial["overdraw"] <= base["overdraw"] * 1.0025]
    # Small modeled wins often cost more on disk. Require a clear reduction
    # under both cache assumptions, except in the wider measurement pass.
    if not explore:
        allowed = [k for k in allowed if k == "stock" or (
            metrics[k]["cache16"] <= 0.95 * base["cache16"]
            and metrics[k]["cache32"] <= 0.98 * base["cache32"])]
    # Prefer the overdraw order only if it saves 1% and stays within
    # 1% of the best transformed count.
    best = min(allowed, key=lambda k: metrics[k]["cache16"])
    if ("opaque" in allowed and metrics["opaque"]["cache16"] <= 1.01 * metrics[best]["cache16"]
            and metrics["opaque"]["overdraw"] < 0.99 * base["overdraw"]):
        return "opaque"
    if metrics[best]["cache16"] >= base["cache16"] * 0.99:
        return "stock"
    return best


def triangles(indices):
    return sorted(zip(*[iter(indices)] * 3))


def audit(lib, data, surface, changes, explore):
    positions = unpack(surface["positions"], "f")
    points = list(zip(*[iter(positions)] * 3))
    count = len(points)
    packed = records(surface["streams"], count)
    stride = len(packed[0])
    unique = {}
    weld = [unique.setdefault(record, len(unique)) for record in packed]
    welded_xyz = [None] * len(unique)
    for index, vertex in zip(weld, points):
        if welded_xyz[index] is not None and welded_xyz[index] != vertex:
            raise ValueError("identical packed records decoded to different positions")
        welded_xyz[index] = vertex
    flat = [x for point in welded_xyz for x in point]
    role, slot = surface["role"], surface["surface"]
    levels, rows = [], []
    for level, (edge, encoded) in enumerate(surface["levels"]):
        source = unpack(encoded, "H")
        if not math.isfinite(edge) or (level == 0) != (edge == 0) or max(source) >= count:
            raise ValueError("invalid surface index or threshold")
        trial = {"stock": source, "cache": lib.cache(source, positions)}
        if surface["opaque"]:
            trial["opaque"] = lib.overdraw(trial["cache"], positions, 1.02)
        metrics = {k: lib.measure(indices, positions, stride) for k, indices in trial.items()}
        # LOD0 belongs to the imported GLB. The control keeps all importer levels.
        choice = choose(metrics, explore) if data["authored"] and level and surface["opaque"] else "stock"
        selected = trial[choice]
        if selected != source:
            if triangles(source) != triangles(selected):
                raise ValueError("changed oriented triangle multiset")
            changes[f"{role}/{slot}/{level - 1}"] = base64.b64encode(
                struct.pack(f"<{len(selected)}H", *selected)).decode("ascii")
        levels.append(selected)

        # Full-stream alternatives remain diagnostic. The runtime shares the
        # importer's original vertex streams with LOD0 and both texture tiers.
        compact = cleaned(source, weld, welded_xyz)
        stats = lib.measure(lib.cache(compact, flat), flat, stride)
        row = dict(model=data["model"], role=role, surface=slot, material=surface["material"],
                   level=level, edge=edge, vertices=count, stride=stride, duplicates=count - len(unique),
                   triangles=len(source) // 3, degenerate=(len(source) - len(compact)) // 3,
                   compact16=stats["cache16"], compact32=stats["cache32"], selected=choice)
        for variant in ("stock", "cache", "opaque"):
            for key, value in metrics.get(variant, {}).items():
                if key != "overdraw" or surface["opaque"]:
                    row[variant + "_" + key] = round(value, 6)
        rows.append(row)

    # One shared permutation, coarsest level first. Check each attribute byte
    # and every referenced vertex before reporting the estimated fetch cost.
    order = lib.fetch_order([i for level in reversed(levels) for i in level], positions)
    if sorted(order) != list(range(count)):
        raise ValueError("invalid fetch permutation")
    reordered = [None] * count
    xyz = [None] * count
    for old, new in enumerate(order):
        reordered[new], xyz[new] = packed[old], points[old]
    remapped_xyz = [x for point in xyz for x in point]
    for row, indices in zip(rows, levels):
        remapped = [order[i] for i in indices]
        if any(packed[a] != reordered[b] for a, b in zip(indices, remapped)):
            raise ValueError("fetch permutation changed attributes")
        row["remapped_fetch_bytes"] = lib.measure(remapped, remapped_xyz, stride)["fetch_bytes"]
    return rows


def run(folder, lib, explore):
    rows = []
    for path in sorted(folder.glob("*.buffers.json")):
        data = json.loads(path.read_text(encoding="utf-8"))
        if path.name != data["model"] + ".buffers.json":
            raise ValueError("unexpected model name")
        changes = {}
        for surface in data["surfaces"]:
            rows.extend(audit(lib, data, surface, changes, explore))
        if data["authored"]:
            order = path.with_suffix("").with_suffix(".order.json")
            order.write_text(json.dumps(changes, separators=(",", ":")), encoding="utf-8")
        print(f"{data['model']}: {len(changes)} reordered buffers")
    if not rows:
        raise ValueError("no inspected surfaces")
    fields = dict.fromkeys(k for row in rows for k in row)
    with (folder / "locality.csv").open("w", encoding="utf-8", newline="") as file:
        writer = csv.DictWriter(file, fieldnames=fields, lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def compare_frames(folder):
    """Keep the live FPS readout separate from the stable scene comparison."""
    import numpy as np
    from PIL import Image

    with (folder / "pixels.csv").open("w", encoding="utf-8", newline="") as file:
        writer = csv.writer(file, lineterminator="\n")
        writer.writerow(["view", "distance", "frame_max", "frame_above_2", "scene_max", "scene_above_2"])
        for view in ("high", "default", "low"):
            for distance in (6, 16, 40):
                images = []
                for mode in ("stock", "candidate"):
                    with Image.open(folder / view / f"{mode}-{distance}.png") as image:
                        if image.size != ((1920, 1080) if view == "default" else (2560, 1440)):
                            raise ValueError(f"unexpected {view} capture size")
                        images.append(np.asarray(image.convert("RGB"), dtype=np.int16))
                delta = np.abs(images[0] - images[1]).max(axis=2)
                frame = [delta.max(), (delta > 2).sum()]
                delta[52:82, :80] = 0
                writer.writerow([view, distance, *frame, delta.max(), (delta > 2).sum()])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    modes = parser.add_mutually_exclusive_group(required=True)
    modes.add_argument("--library", type=Path)
    modes.add_argument("--frames", action="store_true", help="compare paired captures using Pillow and NumPy")
    parser.add_argument("--explore", action="store_true", help="include marginal cache and overdraw savings")
    args = parser.parse_args()
    try:
        if args.frames:
            compare_frames(args.folder)
        else:
            run(args.folder, Locality(args.library), args.explore)
    except (ImportError, ValueError, KeyError, TypeError, OSError, AttributeError) as error:
        parser.error(str(error))
