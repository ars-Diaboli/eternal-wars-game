#!/usr/bin/env python3
"""Stage Spruce Bowl with tighter foliage cards for a render comparison.

    python tools/geometry-canopy.py .shots/canopy-stage

Requires NumPy and Pillow. The staged GLB still references the original textures
by their relative paths. Supply those textures alongside it for import.
"""

import argparse
import re
import runpy
from pathlib import Path

import numpy as np
from PIL import Image

TEXTURES = runpy.run_path(str(Path(__file__).with_name("model-textures.py")))
SOURCE = TEXTURES["ROOT"] / "nature" / "obstacle_spruce_bowl.glb"
ROWS = (0.977, 0.47, 0.002)


def margins(path, cutoff, padding):
    """Keep the entire padded texel rectangle for each row passing the mask."""
    with Image.open(path) as image:
        mask = np.asarray(image.getchannel("A")) >= cutoff * 255
    h, w = mask.shape
    rows = np.flatnonzero(mask.any(axis=1))
    if not len(rows):
        raise ValueError(f"empty foliage mask in {path}")
    print(f"{w} x {h} texture, {mask.mean():.2%} passes alpha {cutoff}")
    left = mask[rows].argmax(axis=1)
    right = mask[rows, ::-1].argmax(axis=1)
    return np.column_stack(((rows - padding) / h, (rows + 1 + padding) / h,
                            (left - padding) / w, (right - padding) / w))


def trim(streams, bounds):
    """Keep the bend fixed and taper each end against both tiers' alpha envelopes."""
    uv = streams["TEXCOORD_0"]
    if (not np.allclose(uv[..., 1], np.array(ROWS)[:, None])
            or not np.all(np.sort(uv[..., 0], axis=2) == [0, 1])
            or not np.all(uv[..., 0] == uv[:, :1, :, 0])):
        raise ValueError("unexpected foliage UVs")
    bend = ROWS[1]
    for row, end in ((0, min(ROWS[0], bounds[:, 1].max())), (2, max(ROWS[2], bounds[:, 0].min()))):
        fraction = (end - bend) / (ROWS[row] - bend)
        if not 0 < fraction <= 1:
            raise ValueError("expected foliage on both sides of the bend")
        # A straight edge moves inward linearly from zero at the bend. Its limit
        # comes from the farthest corner of each padded row on this side.
        distance = ((bounds[:, :2] - bend) / (end - bend)).max(axis=1)
        active = distance > 0
        inset = np.maximum(0, bounds[active, 2:]) / np.minimum(1, distance[active, None])
        left, right = inset.min(axis=0)
        if left + right >= 1:
            raise ValueError("collapsed foliage tip")
        print(f"V {end:.6f}, U {left:.6f} to {1 - right:.6f}")
        # Mirrored cards have the opposite U order. Interpolate each endpoint
        # along its side first, then move toward its partner on that same row.
        move = np.where(uv[:, row, :, :1] == 0, left, right)
        for values in streams.values():
            edge = values[:, 1] + fraction * (values[:, row] - values[:, 1])
            values[:, row] = edge + move * (edge[:, ::-1] - edge)
        normals = streams["NORMAL"][:, row]
        normals /= np.linalg.norm(normals, axis=-1, keepdims=True)


def area(positions, indices):
    a, b, c = positions.reshape(-1, 3)[indices].transpose(1, 0, 2)
    return np.linalg.norm(np.cross(b - a, c - a), axis=1).sum() / 2


def stage(output, padding):
    if output.exists():
        raise ValueError("choose a fresh output directory")
    source = SOURCE.read_bytes()
    light = SOURCE.parent / "256"
    if source != (light / SOURCE.name).read_bytes():
        raise ValueError("full and light geometry must match")
    doc, data = TEXTURES["read_glb"](source)
    binary = bytearray(data)
    mesh, = doc["meshes"]
    foliage, = (p for p in mesh["primitives"] if doc["materials"][p["material"]]["name"].endswith("_foliage"))
    material = doc["materials"][foliage["material"]]
    if (material.get("alphaMode") != "MASK" or material.get("alphaCutoff") != 0.38
            or foliage["attributes"] != {"POSITION": 10, "NORMAL": 11, "TEXCOORD_0": 12, "COLOR_0": 13}
            or foliage["indices"] != 14 or foliage.get("mode", 4) != 4):
        raise ValueError("unexpected Spruce Bowl foliage layout")
    texture = material["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    uri = doc["images"][doc["textures"][texture]["source"]]["uri"]
    if not isinstance(uri, str) or not re.fullmatch(r"textures/[a-zA-Z0-9_-]+\.png", uri):
        raise ValueError("unexpected foliage texture path")
    bounds = np.vstack([margins(folder / uri, material["alphaCutoff"], padding)
                        for folder in (SOURCE.parent, light)])

    def array(index, width):
        accessor = doc["accessors"][index]
        view = doc["bufferViews"][accessor["bufferView"]]
        if (accessor["componentType"] != (5123 if width == 1 else 5126)
                or accessor["type"] != ("SCALAR" if width == 1 else f"VEC{width}")
                or accessor.get("byteOffset", 0) or "byteStride" in view or "sparse" in accessor):
            raise ValueError("unexpected foliage accessor")
        return np.frombuffer(binary, "<u2" if width == 1 else "<f4",
                             accessor["count"] * width, view["byteOffset"])

    streams = {}
    for key, index in foliage["attributes"].items():
        width = 2 if key == "TEXCOORD_0" else 3
        streams[key] = array(index, width).reshape(-1, 3, 2, width)
    cards = len(streams["POSITION"])
    if not cards or any(len(stream) != cards for stream in streams.values()):
        raise ValueError("inconsistent foliage attributes")
    indices = array(foliage["indices"], 1).reshape(-1, 3)
    expected = np.arange(cards)[:, None] * 6 + [0, 2, 3, 0, 3, 1, 2, 4, 5, 2, 5, 3]
    if not np.array_equal(indices, expected.reshape(-1, 3)):
        raise ValueError("unexpected foliage card topology")
    before = area(streams["POSITION"], indices)
    trim(streams, bounds)
    after = area(streams["POSITION"], indices)
    for name, stream in streams.items():
        accessor = doc["accessors"][foliage["attributes"][name]]
        accessor["min"] = stream.min(axis=(0, 1, 2)).tolist()
        accessor["max"] = stream.max(axis=(0, 1, 2)).tolist()
    output.mkdir(parents=True)
    (output / SOURCE.name).write_bytes(TEXTURES["write_glb"](doc, binary))
    print(f"{cards} cards, {len(indices)} triangles, surface area {before:.3f} -> {after:.3f} "
          f"({1 - after / before:.2%} reduction). Staged {output / SOURCE.name}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("output", type=Path)
    parser.add_argument("--padding", type=float, default=1, help="extra texels per side at each tier (default 1)")
    args = parser.parse_args()
    if not np.isfinite(args.padding) or args.padding < 0:
        parser.error("padding must be finite and nonnegative")
    try:
        stage(args.output, args.padding)
    except (OSError, KeyError, ValueError) as error:
        parser.error(str(error))


if __name__ == "__main__":
    main()
