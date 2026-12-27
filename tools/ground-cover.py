"""Bake walkable meshes with vertex tint and shared 256 px albedos (NumPy, Pillow and MESHOPTIMIZER).
The source models and both texture sets stay intact. Run after changing a
clutter mesh, its albedo, or the shared gravel bindings in ScreeArt.
"""
import argparse
import csv
import re
import runpy
from pathlib import Path

import numpy as np
from PIL import Image

import cover_materials as cover
import cover_geometry

GLB = runpy.run_path(str(Path(__file__).with_name("simplify-models.py")))
MODELS = GLB["MODELS"]
PACK = MODELS / "ground_cover.glb"
BINDINGS = GLB["REPO"] / "src/Core/EternalWars.Core.Domain/Presentation/ScreeArt.cs"
CATALOG = GLB["REPO"] / "src/Core/data/scenery-models.csv"


def sources():
    for path in sorted((MODELS / "clutter").glob("*.glb")):
        yield path.stem, path, None, None
    # Five pieces share much larger scenery. Fit after turning, just like LoadScree.
    pattern = r'"(clutter_\w+)" => new\("([^"]+)", (\d+), ([.\d]+)f, ([.\d]+)f, ([.\d]+)f\) \{ Mesh = "(\w+)"'
    for name, texture, turn, w, h, d, mesh in re.findall(pattern, BINDINGS.read_text(encoding="utf-8")):
        yield name, MODELS / "scenery" / (mesh + ".glb"), texture, (int(turn), [float(w), float(h), float(d)])


def read(path, texture, fit):
    doc, blob = GLB["read_glb"](path.read_bytes())
    mesh, = doc["meshes"]
    part, = mesh["primitives"]
    material, = doc["materials"]
    if material.get("alphaMode", "OPAQUE") != "OPAQUE":
        raise ValueError(f"{path}: cutouts require a separate mesh")

    def array(index):
        info = doc["accessors"][index]
        view = doc["bufferViews"][info["bufferView"]]
        dtype = np.dtype({5121: "u1", 5123: "<u2", 5126: "<f4"}[info["componentType"]])
        width = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[info["type"]]
        offset = view.get("byteOffset", 0) + info.get("byteOffset", 0)
        stride = view.get("byteStride", dtype.itemsize * width)
        data = np.ndarray((info["count"], width), dtype, blob, offset, (stride, dtype.itemsize))
        return data / 255. if info.get("normalized") else data

    attrs = part["attributes"]
    points = array(attrs["POSITION"]).astype(float)
    normals = array(attrs["NORMAL"]).astype(float)
    colours = array(attrs["COLOR_0"])[:, :3].astype(float)
    indices = array(part["indices"]) if "indices" in part else np.arange(len(points))
    importance = colours
    uv = albedo = None
    if "TEXCOORD_0" in attrs:
        uv = array(attrs["TEXCOORD_0"])
        tex = material["pbrMetallicRoughness"]["baseColorTexture"]["index"]
        uri = texture or doc["images"][doc["textures"][tex]["source"]]["uri"]
        with Image.open(path.parent / uri) as image:
            albedo = path.parent / uri if max(image.size) <= 256 else path.parent / "256" / uri
            # Keep the original importance weights for thinning disconnected parts.
            # The shipped vertex colours must not multiply the albedo a second time.
            image.thumbnail((128, 128))
            u, v = ((uv % 1 * image.size).astype(int) % image.size).T
            importance = colours * (np.asarray(image.convert("RGB"))[v, u] / 255.) ** 2.2
        albedo = albedo.relative_to(MODELS).as_posix()
    if fit:
        turn, extent = fit
        for _ in range(turn // 90):
            for a in (points, normals):
                a[:, 0], a[:, 2] = a[:, 2].copy(), -a[:, 0]
        scale = extent / np.ptp(points, axis=0)
        points *= scale
        normals /= scale
    return points, normals, colours, uv, albedo, importance, indices.reshape(-1, 3)


def unit(vectors):
    return vectors / np.maximum(1e-14, np.linalg.norm(vectors, axis=-1, keepdims=True))


def budgets(pos, links, colours, target):
    # A packed flower head or rock may have hundreds of disconnected leaves or
    # chips. Thin out whole small parts first so stems do not turn into shards.
    groups, size = cover.components(pos, links)
    lo = np.full((len(size), 3), np.inf)
    hi = -lo
    np.minimum.at(lo, groups, pos[links].min(1))
    np.maximum.at(hi, groups, pos[links].max(1))
    span = np.linalg.norm(hi - lo, axis=1)
    # Weight a broad surface above a single blade, retain bright petals, and
    # break ties between identical repeated leaves without favouring one side.
    a, b, c = pos[links].transpose(1, 0, 2)
    area = np.bincount(groups, np.linalg.norm(np.cross(b - a, c - a), axis=1))
    bright = np.bincount(groups, colours.mean(1).max(1)) / size
    weight = (.38 * span + np.sqrt(area)) * (1 + np.minimum(.9, bright * 1.8))
    weight *= .72 + .56 * (np.arange(len(size)) * .61803399 % 1)
    # Keep the large structural parts under moss and flowers. Give coloured
    # blossoms priority over the surrounding green foliage.
    paint = colours.mean(1)
    petal = np.maximum(paint[:, 2], paint[:, 0]) - paint[:, 1]
    weight *= 1 + np.minimum(4, np.bincount(groups, np.maximum(0, petal - .06)) / size * 15)
    weight *= np.clip(size / 12., .2, 4.) ** .36
    floor = np.minimum(size, 9)
    low, high = 0., size.max() / weight.max() * target
    for _ in range(32):
        factor = (low + high) / 2
        desired = np.minimum(size, (weight * factor).round())
        if np.where(desired < floor, 0, desired).sum() > target:
            high = factor
        else:
            low = factor
    desired = np.minimum(size, (weight * low).round())
    return groups, np.where(desired < floor, 0, desired).astype(int), lo, hi


def reduce_mesh(points, normals, colours, uv, albedo, importance, faces, target=940):
    # Weld texture seams for edge costs only. Keep the corner colours and
    # split normals of surviving faces, including opposite sides of leaves.
    pos, weld = np.unique(points.round(6), axis=0, return_inverse=True)
    links = weld[faces]
    reduced = len(links) > target
    if reduced:
        groups, goals, source_lo, source_hi = budgets(pos, links, importance[faces], target)
        valid = goals[groups] > 0
        faces, links, groups = faces[valid], links[valid], groups[valid]
        while True:
            excess = np.bincount(groups, minlength=len(goals)) - goals
            if excess.max() <= 0:
                break
            active = links[excess[groups] > 0]
            edges = np.sort(np.vstack([active[:, [0, 1]], active[:, [1, 2]], active[:, [2, 0]]]), axis=1)
            edges, use = np.unique(edges, axis=0, return_counts=True)
            a, b = edges.T
            from_group = np.empty(len(pos), dtype=int)
            from_group[links.ravel()] = groups.repeat(3)
            # Prefer short edges on flat surfaces. Protect the circumference
            # of stalks and the rims of leaves.
            smooth = np.zeros_like(pos)
            np.add.at(smooth, links.ravel(), normals[faces.ravel()])
            smooth = unit(smooth)
            bend = np.sum((smooth[a] - smooth[b]) ** 2, axis=1)
            length = np.sum((pos[a] - pos[b]) ** 2, axis=1)
            cost = length * (.025 + bend) * np.where(use == 1, 6., 1.)
            order = np.argsort(cost, kind="stable")
            first = np.full(len(pos), len(edges))
            np.minimum.at(first, edges[order], np.arange(len(order))[:, None])
            choices = order[first[a[order]] == first[b[order]]]
            # Contract disjoint edges in parallel, cheapest first at both endpoints.
            ids = from_group[a[choices]]
            start = np.full(len(goals), len(ids))
            rank = np.argsort(np.argsort(ids, kind="stable"))
            np.minimum.at(start, ids, rank)
            keep, drop = edges[choices[2 * (rank - start[ids]) < excess[ids]]].T
            pos[keep] = (pos[keep] + pos[drop]) * .5
            remap = np.arange(len(pos))
            remap[drop] = keep
            links = remap[links]
            valid = (links != np.roll(links, 1, axis=1)).all(axis=1)
            faces, links, groups = faces[valid], links[valid], groups[valid]

    corner, order, idx = np.unique(faces.ravel(), return_index=True, return_inverse=True)
    vertices = pos[links.ravel()[order]]
    if reduced:
        # Restore the span of each surviving part. This keeps the reduced
        # stalks attached to one another and their seed heads.
        parts = groups.repeat(3)[order]
        lo = np.full((len(goals), 3), np.inf)
        hi = -lo
        np.minimum.at(lo, parts, vertices)
        np.maximum.at(hi, parts, vertices)
        lo, hi = lo[parts], hi[parts]
        a, b = source_lo[parts], source_hi[parts]
        vertices = (vertices - (lo + hi) / 2) * np.clip((b - a) / np.maximum(hi - lo, 1e-8), .85, 2.5) + (a + b) / 2
    vertices -= (vertices.max(0) + vertices.min(0)) / 2
    vertices[:, 1] -= vertices[:, 1].min()
    return vertices, unit(normals[corner]), colours[corner], uv[corner] if uv is not None else None, albedo, idx.reshape(-1, 3)


def bake(name, source):
    base = reduce_mesh(*source)
    spec = cover_geometry.FIT[name]
    if spec["source"] == "keep":
        return base
    if spec["source"] not in ("source", "blades", "flowers", "pads", "rings", "whorl", "base"):
        raise ValueError(f"{name}: unknown cover profile {spec['source']}")
    raw = (reduce_mesh(*source, target=len(source[-1]))
           if spec["source"] in ("source", "blades", "flowers", "pads") else base)
    mesh = cover_geometry.fit(spec, base, raw)
    if len(mesh[-1]) > int(spec["intake"]):
        raise ValueError(f"{name}: review the travel fit after changing source geometry")
    return mesh


def pack(models):
    data = bytearray()
    doc = dict(asset=dict(version="2.0", generator="Eternal Wars ground cover"),
               scene=0, scenes=[dict(nodes=list(range(len(models))))], nodes=[], meshes=[],
               materials=[], accessors=[], bufferViews=[])
    materials = {}
    roughness = {cover.uri(key): values[0] for key, values in cover.SURFACES.items()}

    def material(albedo):
        if albedo not in materials:
            pbr = dict(metallicFactor=0, roughnessFactor=roughness.get(albedo, .9))
            if albedo not in roughness:
                with Image.open(MODELS / albedo) as image:
                    if max(image.size) > 256:
                        raise ValueError(f"{albedo}: ground cover needs a 256 px or smaller albedo")
            images = doc.setdefault("images", [])
            index = len(images)
            images.append(dict(uri=albedo))
            doc.setdefault("textures", []).append(dict(source=index))
            pbr["baseColorTexture"] = dict(index=index)
            label = "Ground cover " + Path(albedo).stem
            materials[albedo] = len(doc["materials"])
            doc["materials"].append(dict(name=label, doubleSided=True, pbrMetallicRoughness=pbr))
        return materials[albedo]

    def store(values, kind, code=5126, **extra):
        index = len(doc["accessors"])
        doc["accessors"].append(dict(bufferView=index, count=len(values), type=kind, componentType=code, **extra))
        doc["bufferViews"].append(dict(buffer=0, byteOffset=len(data), byteLength=values.nbytes))
        data.extend(values.tobytes())
        data.extend(bytes(-len(data) % 4))
        return index

    for name, (points, normals, colours, uv, albedo, faces) in models.items():
        if uv is None:
            colours, uv, albedo = cover.finish(name, points, normals, colours, faces)
        p = points.astype("<f4")
        if not 0 < len(faces) < 1000 or not all(np.isfinite(a).all() for a in (p, normals, colours)):
            raise ValueError(f"{name}: invalid geometry or triangle count")
        rgba = np.column_stack((colours, np.ones(len(p))))
        attrs = dict(POSITION=store(p, "VEC3", min=p.min(0).tolist(), max=p.max(0).tolist()),
                     NORMAL=store(normals.astype("<f4"), "VEC3"),
                     COLOR_0=store(np.clip(rgba * 255, 0, 255).round().astype("u1"), "VEC4", 5121, normalized=True))
        if not np.isfinite(uv).all() or uv.shape != (len(p), 2):
            raise ValueError(f"{name}: invalid texture coordinates")
        attrs["TEXCOORD_0"] = store(uv.astype("<f4"), "VEC2")
        indices = store(faces.ravel().astype("<u2"), "SCALAR", 5123)
        doc["nodes"].append(dict(name=name, mesh=len(doc["meshes"])))
        doc["meshes"].append(dict(name=name, primitives=[dict(attributes=attrs, indices=indices, material=material(albedo))]))
    doc["buffers"] = [dict(byteLength=len(data))]
    return GLB["write_glb"](doc, bytes(data))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=PACK)
    parser.add_argument("--textures", type=Path, help="override the output clutter/textures folder when staging")
    parser.add_argument("--check", action="store_true", help="verify the pack and its generated albedos without writing")
    parser.add_argument("--report", action="store_true", help="show triangle counts per model")
    args = parser.parse_args()
    models = {}
    before = 0
    for name, path, texture, fit in sources():
        if name in models:
            raise ValueError(f"{name}: duplicate model")
        source = read(path, texture, fit)
        before += len(source[-1])
        models[name] = bake(name, source)
        if args.report:
            print(f"{name}: {len(source[-1])} -> {len(models[name][-1])}")
    with CATALOG.open(encoding="utf-8-sig", newline="") as catalog:
        required = {row["model"] for row in csv.DictReader(catalog) if row["role"] == "clutter"}
    missing = (required | {"clutter_bones", "clutter_pebbles"}) - models.keys()
    if missing:
        raise ValueError(f"Missing ground cover: {sorted(missing)}")
    blob = pack(models)
    counts = [len(mesh[-1]) for mesh in models.values()]
    print(f"{len(models)} models, {before:,} -> {sum(counts):,} triangles, maximum {max(counts)}")
    def output(path, data):
        if args.check:
            if not path.exists() or data != path.read_bytes():
                raise SystemExit(f"Regenerate {path}")
        else:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)

    textures = args.textures or args.out.parent / "clutter/textures"
    for key, pixels in cover.textures(MODELS):
        output(textures / cover.filename(key), pixels)
    output(args.out, blob)


if __name__ == "__main__":
    main()
