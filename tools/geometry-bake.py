#!/usr/bin/env python3
"""Stage a lower-poly large rock and transfer its original shading into a private normal map.

    python tools/geometry-bake.py .shots/rock-bake/full --library path/to/meshoptimizer.dll

Python 3.10+, NumPy, SciPy, Pillow and meshoptimizer 1.1. The input is the original Blender
export, with one surface and a non-overlapping UV atlas. Both runtime sizes use the
same geometry. The output directory must be new. No files are installed in the game.
"""

import argparse
import ctypes as ct
import hashlib
import runpy
import shutil
import subprocess
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.spatial import ConvexHull

TOOLS = Path(__file__).resolve().parent
TEXTURES = runpy.run_path(str(TOOLS / "model-textures.py"))
SIMPLIFY = runpy.run_path(str(TOOLS / "geometry-simplify.py"))
SOURCE = TEXTURES["ROOT"] / "scenery" / "scenery_rock_large_rock.glb"
BAKED = "textures/scenery_rock_large_baked_normal.png"
ORIGINAL = "348386be"


def read_mesh(document, binary):
    """The one static, non-interleaved Blender export this pilot was checked against."""
    primitive, = document["meshes"][0]["primitives"]
    if (len(document["meshes"]) != 1 or len(document["accessors"]) != 5
            or primitive["attributes"] != {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2, "TANGENT": 3}
            or primitive["indices"] != 4 or primitive.get("mode", 4) != 4):
        raise ValueError("unexpected rock primitive layout")
    arrays = []
    for accessor, expected in zip(document["accessors"], ("VEC3", "VEC3", "VEC2", "VEC4", "SCALAR")):
        view = document["bufferViews"][accessor["bufferView"]]
        index = expected == "SCALAR"
        if (accessor["componentType"] != (5123 if index else 5126) or accessor["type"] != expected
                or accessor.get("byteOffset", 0) or "byteStride" in view or "sparse" in accessor):
            raise ValueError("unexpected rock accessor layout")
        dtype = "<u2" if index else "<f4"
        width = 1 if index else int(expected[-1])
        array = np.frombuffer(binary, dtype, accessor["count"] * width, view.get("byteOffset", 0))
        arrays.append(array.reshape(-1, 3 if index else width))
    if any(len(a) != len(arrays[0]) for a in arrays[1:4]) or arrays[4].max() >= len(arrays[0]):
        raise ValueError("inconsistent attributes or invalid indices")
    if not np.all((arrays[2] >= 0) & (arrays[2] <= 1)):
        raise ValueError("the atlas must fit inside the unit UV square")
    return arrays


def compact(document, arrays, triangles):
    """Keep retained positions, UVs and tangent frames byte-for-byte, including split seams."""
    used, remap = np.unique(triangles.ravel(), return_inverse=True)
    data = [a[used] for a in arrays[:4]] + [remap.astype("<u2")]
    binary = bytearray()
    for a, accessor in zip(data, document["accessors"]):
        view = document["bufferViews"][accessor["bufferView"]]
        view.update(byteOffset=len(binary), byteLength=a.nbytes)
        accessor["count"] = len(a)
        binary.extend(a.tobytes())
    for op, key in ((np.min, "min"), (np.max, "max")):
        if not np.array_equal(op(data[0], axis=0), op(arrays[0], axis=0)):
            raise ValueError("simplification changed the fitted bounds")
        document["accessors"][0][key] = op(data[0], axis=0).tolist()
    document["buffers"][0]["byteLength"] = len(binary)
    return TEXTURES["write_glb"](document, binary)


def cross2(a, b):
    return a[..., 0] * b[..., 1] - a[..., 1] * b[..., 0]


def uv_areas(uv, triangles):
    a, b, c = uv[triangles].transpose(1, 0, 2)
    return cross2(b - a, c - a)


def reduce_mesh(arrays, simplify, target):
    pos, normal, uv, _, original = arrays
    if not 0 < target < len(original):
        raise ValueError("choose a positive triangle count below the original")
    if np.any(uv_areas(uv.astype(float), original) >= 0):
        raise ValueError("expected the original rock UV winding")

    # Preserve the UV island outlines, convex hull and ground contact rim.
    edges = np.stack((original, np.roll(original, -1, axis=1)), axis=2).reshape(-1, 2)
    edges, counts = np.unique(np.sort(edges, axis=1), return_counts=True, axis=0)
    locks = np.zeros(len(pos), dtype=np.uint8)
    locks[edges[counts == 1]] = 1
    locks[ConvexHull(pos).vertices] = 1
    ground = pos[:, 1] == pos[:, 1].min()
    rim = edges[ground[edges].sum(axis=1) == 1]
    locks[rim[ground[rim]]] = 1

    floats = SIMPLIFY["floats"]
    xyz = floats(pos.ravel())
    attributes = floats(np.column_stack((normal, uv)).ravel())
    weights = floats([0.1] * 3 + [20.0] * 2)
    source = (ct.c_uint * original.size)(*original.ravel())
    output = (ct.c_uint * original.size)()
    error = ct.c_float()
    # An otherwise legal collapse can fold a UV triangle. Lock its original one-ring
    # and retry from the original mesh until every island keeps its winding.
    while True:
        count = simplify(output, source, original.size, xyz, len(pos), 12, attributes, 20, weights, 5,
                         locks.ctypes.data_as(ct.POINTER(ct.c_ubyte)), target * 3, 0.01, 0, ct.byref(error))
        if count != target * 3:
            raise ValueError(f"{count // 3} triangles at the error limit. Try a higher even target")
        triangles = np.asarray(output)[:count].reshape(-1, 3).copy()
        bad = triangles[uv_areas(uv.astype(float), triangles) >= 0]
        if not len(bad):
            break
        previous = locks.sum()
        locks[original[np.isin(original, bad).any(axis=1)]] = 1
        if locks.sum() == previous:
            raise ValueError("could not eliminate UV folds")
    if not np.isin(np.flatnonzero(locks), triangles).all():
        raise ValueError("lost a protected vertex")
    print(f"Triangles {len(original)} -> {len(triangles)}, vertices {len(pos)} -> {len(np.unique(triangles))}, "
          f"relative simplification error {error.value:.6f}")
    return triangles


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def atlas_frames(arrays, triangles, size):
    """Interpolate the source tangent frame at each covered texel centre."""
    _, normals, uv, tangents, _ = arrays
    bitangents = np.cross(normals, tangents[:, :3]) * tangents[:, 3:4]
    frames = np.stack((tangents[:, :3], bitangents, normals), axis=2)
    atlas = np.zeros((size, size, 3, 3), dtype=np.float32)
    coverage = np.zeros((size, size), dtype=np.uint8)
    for start in range(0, len(triangles), 512):
        batch = triangles[start:start + 512]
        points = uv[batch].astype(float) * size
        lo = np.ceil(points.min(axis=1) - 0.5).astype(int)
        hi = np.floor(points.max(axis=1) - 0.5).astype(int)
        dims = np.maximum(hi - lo + 1, 0)
        counts = dims[:, 0] * dims[:, 1]
        face = np.repeat(np.arange(len(batch)), counts)
        offset = np.arange(len(face)) - np.repeat(counts.cumsum() - counts, counts)
        x = lo[face, 0] + offset % dims[face, 0]
        y = lo[face, 1] + offset // dims[face, 0]
        a, b, c = points[face].transpose(1, 0, 2)
        delta = np.stack((x, y), axis=1) + 0.5 - a
        area = cross2(b - a, c - a)
        v = cross2(delta, c - a) / area
        w = cross2(b - a, delta) / area
        weights = np.stack((1 - v - w, v, w), axis=1)
        inside = weights.min(axis=1) >= 0
        y, x = y[inside], x[inside]
        np.add.at(coverage, (y, x), 1)
        atlas[y, x] = np.einsum("ni,nijk->njk", weights[inside], frames[batch[face[inside]]])
    if coverage.max() != 1:
        raise ValueError("overlapping or empty UV atlas")
    return atlas, coverage.astype(bool)


def decoded(rgb, strength):
    # Forward+ recovers positive Z from RG and mixes with the surface normal.
    xy = rgb[:, :2].astype(float) / 127.5 - 1
    z = np.sqrt(np.maximum(0, 1 - np.sum(xy * xy, axis=1)))
    return np.column_stack((strength * xy, 1 - strength + strength * z))


def project(frame, vectors):
    return unit(np.einsum("nij,nj->ni", frame, vectors))


def bake(arrays, triangles, image, strength):
    """Transfer the existing texture and the shape's normal field through their shared UVs."""
    if image.mode != "RGB" or image.size != (1024, 1024) or not 0.5 < strength <= 1:
        raise ValueError("expected an RGB 1024 normal map and the rock's normal scale")
    high, covered = atlas_frames(arrays, arrays[-1], image.width)
    low, reduced = atlas_frames(arrays, triangles, image.width)
    if not np.array_equal(covered, reduced):
        raise ValueError("reduced atlas no longer covers the original UVs")
    pixels = np.array(image)
    high, low = high[covered], low[covered]
    original = decoded(pixels[covered], strength)
    target = project(high, original)

    # Invert the interpolated low-poly TBN, then undo the material's normal strength.
    # Godot 4.8 scene_forward_clustered.glsl L1329–1333 builds normalize(mix(N, TBN * texel, strength)).
    local = unit(np.linalg.solve(low, target[..., None])[..., 0])
    offset = 1 - strength
    z = local[:, 2:3]
    scale = offset * z + np.sqrt(strength**2 - offset**2 * (1 - z**2))
    texture = local * scale
    texture[:, 2] -= offset
    # BC5 stores only positive-Z tangent normals. Keep the original wherever
    # an extreme frame change or 8-bit rounding makes the correction worse.
    candidate = np.clip(np.rint((unit(texture) + 1) * 127.5), 0, 255).astype(np.uint8)
    old_error = np.linalg.norm(project(low, original) - target, axis=1)
    new_error = np.linalg.norm(project(low, decoded(candidate, strength)) - target, axis=1)
    use = (texture[:, 2] >= 0) & (new_error < old_error)
    pixels[covered] = np.where(use[:, None], candidate, pixels[covered])

    def rms_angle(values):
        dots = (project(low, values) * target).sum(axis=1)
        return np.sqrt(np.mean(np.degrees(np.arccos(np.clip(dots, -1, 1))) ** 2))

    before = rms_angle(original)
    after = rms_angle(decoded(pixels[covered], strength))
    print(f"Atlas {covered.sum()} texels, {use.sum()} corrected, {(texture[:, 2] < 0).sum()} outside hemisphere, "
          f"RMS shading error {before:.4f} -> {after:.4f} degrees before resizing")
    if after >= before:
        raise ValueError("rebake did not improve the reduced mesh")
    return Image.fromarray(pixels)


def original_glb():
    """Read the pre-bake LFS asset without switching branches or touching the working tree."""
    root = TOOLS.parent
    path = SOURCE.relative_to(root).as_posix()
    data = subprocess.check_output(["git", "cat-file", "--filters", f"{ORIGINAL}:{path}"], cwd=root)
    if hashlib.sha256(data).hexdigest() != "22d0ec1dcd7bc9b60612c370d1cdbd9ca6161e53d1bdc4d4b4cc1c718f2dbcb1":
        raise ValueError(f"expected original {SOURCE.name} at {ORIGINAL}. Fetch the LFS object or use --source")
    return data


def stage(args):
    source, out = args.source or SOURCE, args.output
    if out.exists():
        raise ValueError("choose a fresh output directory")
    data = source.read_bytes() if args.source else original_glb()
    if args.source and data != (source.parent / "256" / source.name).read_bytes():
        raise ValueError("full and light geometry must match")
    document, binary = TEXTURES["read_glb"](data)
    if "simplifiedFrom" in document["asset"].get("extras", {}):
        raise ValueError("use the original high-detail GLB")
    expected = {f"textures/{SOURCE.stem}_{role}.png" for role in ("normal", "albedo", "orm")}
    if {image["uri"] for image in document["images"]} != expected:
        raise ValueError("expected the large rock's original texture bindings")
    arrays = read_mesh(document, binary)
    triangles = reduce_mesh(arrays, SIMPLIFY["load_simplifier"](args.library), args.triangles)
    normal = document["materials"][0]["normalTexture"]
    image = document["images"][document["textures"][normal["index"]]["source"]]
    original_uri = image["uri"]
    with Image.open(args.normal or source.parent / original_uri) as source_image:
        result = bake(arrays, triangles, source_image, normal["scale"])
    if args.size < result.width:
        result = TEXTURES["scaled_normal"](result, (args.size, args.size))
    light = TEXTURES["scaled_normal"](result, (256, 256))

    document["asset"].setdefault("extras", {})["simplifiedFrom"] = hashlib.sha1(data).hexdigest()
    image["uri"] = BAKED
    model = compact(document, arrays, triangles)
    out.mkdir(parents=True)
    for tier, texture in (("", result), ("256", light)):
        folder = out / tier
        originals = out / "originals" / "scenery" / tier
        (folder / "textures").mkdir(parents=True)
        (originals / "textures").mkdir(parents=True)
        (originals / source.name).write_bytes(data)
        (folder / source.name).write_bytes(model)
        (folder / BAKED).write_bytes(TEXTURES["encoded"](texture, "PNG"))
        for item in document["images"]:
            uri = item["uri"]
            original = original_uri if uri == BAKED else uri
            path = source.parent / tier / original
            shutil.copyfile(path, originals / original)
            if uri != BAKED:
                shutil.copyfile(path, folder / uri)
    print(f"Staged {args.size} and 256 px assets under {out}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("output", type=Path)
    parser.add_argument("--source", type=Path, help=f"original full rock GLB with a matching 256/ copy (default: Git LFS at {ORIGINAL})")
    parser.add_argument("--library", type=Path, required=True, help="meshoptimizer shared library")
    parser.add_argument("--triangles", type=int, default=8000)
    parser.add_argument("--size", type=int, choices=(512, 1024), default=512)
    parser.add_argument("--normal", type=Path, help="use another full-size finish normal for the experiment")
    try:
        stage(parser.parse_args())
    except (OSError, ValueError, subprocess.CalledProcessError, np.linalg.LinAlgError) as error:
        parser.error(str(error))


if __name__ == "__main__":
    main()
