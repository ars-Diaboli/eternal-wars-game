"""Read-only static model audit. Run from repository root with Python 3.10+ and Pillow."""
import argparse
import csv
import hashlib
import json
import re
import struct
import subprocess
from collections import Counter, defaultdict
from pathlib import Path
from urllib.parse import unquote

from PIL import Image
import material_library as library
import nature_foliage

CATALOG = library.Catalog()

ROOT = Path("src/Godot/EternalWars.Godot.Assets/models")
FOLDERS = ("nature", "clutter", "objects", "scenery")
CHANNELS = {"baseColorTexture": "sRGB:albedo+A", "normalTexture": "linear:normal",
            "metallicRoughnessTexture": "linear:G-roughness,B-metallic",
            "occlusionTexture": "linear:R-AO", "emissiveTexture": "sRGB:emission"}
PILOT = {"deadtree_" + n for n in ("gnarled_oak", "shattered_chestnut", "split_ash", "charred_oak")}


def digest(data):
    return hashlib.sha256(data).hexdigest()


def image_hash(path):
    with Image.open(path) as image:
        rgba = image.convert("RGBA")
        return image.size, digest(rgba.tobytes()), rgba.getchannel("A").getextrema()


def uv_bounds(data, doc, uv):
    if not uv:
        return [None, None]
    if "min" in uv and "max" in uv:
        return [uv["min"], uv["max"]]
    if uv["componentType"] != 5126 or "sparse" in uv:
        raise ValueError("Unsupported UV accessor")
    view = doc["bufferViews"][uv["bufferView"]]
    start = 28 + struct.unpack_from("<I", data, 12)[0] + view.get("byteOffset", 0) + uv.get("byteOffset", 0)
    stride = view.get("byteStride", 8)
    u, v = zip(*(struct.unpack_from("<ff", data, start + i * stride) for i in range(uv["count"])))
    return [[min(u), min(v)], [max(u), max(v)]]


def read_usage(file):
    bindings, use = {}, defaultdict(Counter)
    for line in file.read_text(encoding="utf-8-sig").splitlines():
        if line.startswith("binding\t"):
            _, name, mesh, texture, count, emission = line.split("\t")
            bindings[name] = (mesh, texture, int(count), emission)
        elif ".ewmap.json\t" in line:
            scene, x, y, level, name = line.split("\t")
            mesh, _, count, _ = bindings[name]
            use[mesh][scene] += count
    if not bindings:
        raise ValueError("Missing material-usage.cs output")
    return bindings, use


def overrides(name, mesh, texture, emission):
    # SceneryModels.Walls and SceneryModels.Rocks, including the three cypress layers.
    if not texture or name == mesh and not texture.startswith("textures/"):
        return
    if texture.startswith("textures/"):
        yield texture[9:], CHANNELS["baseColorTexture"]
        if emission:
            yield emission.removeprefix("textures/"), CHANNELS["emissiveTexture"]
    elif mesh == "obstacle_bald_cypress":
        for layer in ("backwater", "bark", "foliage"):
            yield f"{name}_{layer}_albedo.png", CHANNELS["baseColorTexture"]
    else:
        yield texture + "_albedo.png", CHANNELS["baseColorTexture"]
        yield texture + "_normal.png", CHANNELS["normalTexture"]
        yield texture + "_orm.png", CHANNELS["metallicRoughnessTexture"]
        if texture.startswith("scenery_rock_"):
            yield texture + "_orm.png", CHANNELS["occlusionTexture"]
            if texture.endswith("_fire"):
                yield texture + "_emissive.png", CHANNELS["emissiveTexture"]


def read_model(path, data, bind):
    if data[:4] != b"glTF":
        raise ValueError(f"Bad GLB or unresolved LFS pointer: {path}")
    doc = json.loads(data[20:20 + struct.unpack_from("<I", data, 12)[0]])
    images = []
    for image in doc.get("images", []):
        if "uri" not in image or image["uri"].startswith("data:"):
            raise ValueError(f"Extract embedded image before audit: {path}")
        images.append((path.parent / unquote(image["uri"])).resolve().relative_to(ROOT.resolve()).as_posix())
    model = path.relative_to(ROOT).as_posix()
    tiered = path.parent.name in ("nature", "clutter", "scenery") and "nature_tiers.gd" in path.with_suffix(".glb.import").read_text(encoding="utf-8")
    for i, mesh in enumerate(doc["meshes"]):
        for j, p in enumerate(mesh["primitives"]):
            key = f"{model}#{i}.{j}"
            attrs = p["attributes"]
            mat = doc["materials"][p["material"]] if "material" in p else {}
            fields = mat | mat.get("pbrMetallicRoughness", {})
            acc = doc["accessors"]
            count = acc[p.get("indices", attrs["POSITION"])]["count"]
            issues, maps = [], {}
            if mat.get("name", "").startswith("ew_"):
                slot = CATALOG.bindings[path.stem][j]
                if mat["name"] != "ew_" + slot["slot"]:
                    raise ValueError(f"Stale layout on {key}")
                row = CATALOG.finishes[slot["finish"]]
                # The single geometry resource is consumed at both tiers. Count the
                # full maps here and expose light consumers separately in files.csv.
                if row["recipe"] in library.CUTOUT:
                    mat = mat | {"alphaMode": "MASK", "alphaCutoff": 0.39}
                for tier in ("", "256/"):
                    finish = library.finish_file(ROOT, tier, row["id"])
                    if finish.read_text(encoding="utf-8") != library.resource(tier, row):
                        raise ValueError(f"Stale finish: {finish}")
                    for channel, suffix in (("baseColorTexture", "albedo"), ("normalTexture", "normal"),
                                            ("metallicRoughnessTexture", "orm")):
                        if row[suffix] == "-":
                            continue
                        image = f"nature/{tier}textures/{row[suffix]}.png"
                        bind(image, key, CHANNELS[channel])
                        if not tier:
                            maps[CHANNELS[channel]] = image
                            images.append(image)
            for channel, role in CHANNELS.items():
                if channel not in fields:
                    continue
                ref = fields[channel]
                image = images[doc["textures"][ref["index"]]["source"]]
                maps[role] = image
                bind(image, key, role)
                if tiered:
                    light = Path(image).name
                    if path.parent.name == "nature":
                        light = nature_foliage.light_name(path.stem, light)
                    bind(f"{path.parent.name}/256/textures/{light}", key, role)
                uv = "TEXCOORD_" + str(ref.get("texCoord", 0))
                if uv not in attrs:
                    issues.append("missing-uv")
                elif uv != "TEXCOORD_0" or "extensions" in ref:
                    issues.append("check-uv-transform")
            if CHANNELS["normalTexture"] in maps and "TANGENT" not in attrs:
                issues.append("verify-import-tangents")
            if "NORMAL" not in attrs or p.get("mode", 4) != 4 or count % 3:
                issues.append("geometry")
            if "COLOR_0" in attrs or "occlusionTexture" in mat:
                issues.append("check-baked-lighting")
            uv0 = acc[attrs["TEXCOORD_0"]] if "TEXCOORD_0" in attrs else {}
            bounds = uv_bounds(data, doc, uv0)
            if all(bounds) and (min(bounds[0]) < -0.001 or max(bounds[1]) > 1.001):
                issues.append("wrap-before-atlas")
            if all(bounds) and any(a == b for a, b in zip(*bounds)):
                issues.append("collapsed-uv-axis")
            if mat.get("alphaMode", "OPAQUE") != "OPAQUE":
                issues.append("check-cutout")
            yield dict(surface=key, model=model, slot=mat.get("name", ""), triangles=count // 3,
                       attributes=sorted(attrs), uv_bounds=bounds, maps=maps, material=mat,
                       flags=sorted(set(issues)), images=images)


def source(name, folder, textured):
    if folder == "objects" and name.startswith(("object_mine", "object_deposit", "object_obelisk", "object_abandoned")):
        return "mine-models.py"
    if folder == "clutter" and not textured:
        return "ground-scatter.py"
    if folder == "scenery" and not name.startswith("scenery_rock_"):
        return "landmarks.py / landscapes.py"
    if name in PILOT:
        return "model-packs/deadwood" + ("_ii" if name.endswith(("ash", "chestnut")) else "")
    if name in ("obstacle_branch_tangle", "obstacle_earth_root_plate"):
        return "model-packs/woodland_obstacles" + ("_ii" if name.endswith("plate") else "")
    return folder + "/CREDITS.md"


def write_table(out, name, rows):
    if not rows:
        return
    with (out / (name + ".csv")).open("w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=list(rows[0]))
        writer.writeheader()
        for row in rows:
            writer.writerow({k: json.dumps(v, sort_keys=True) if isinstance(v, (list, dict)) else v
                             for k, v in row.items()})


def audit(usage, out, working=False):
    bindings, use = read_usage(usage)
    tests = Path("tests/EternalWars.Core.Tests/Domain/SceneryArtTests.cs").read_text()
    protected = set(re.findall(r'InlineData\("([^"]+)"\)', tests.split("ReviewedOriginalsUseTheirOwnMeshes")[0]))
    lfs = {s[67:]: s[:64] for s in subprocess.check_output(
        ["git", "lfs", "ls-files", "-l"], text=True).splitlines()}
    paths = sorted(p for folder in FOLDERS for p in (ROOT / folder).rglob("*")
                   if p.suffix in (".png", ".glb"))
    refs, roles, files = defaultdict(set), defaultdict(set), {}
    surfaces, models, errors = [], {}, []

    def bind(image, consumer, role):
        refs[image].add(consumer)
        roles[image].add(role)

    for path in paths:
        key = path.relative_to(ROOT).as_posix()
        data = path.read_bytes()
        sha = digest(data)
        verified = sha == lfs.get(path.as_posix())
        if working and not verified and key in {f"nature/{name}.glb" for name in CATALOG.meshes}:
            # Only declared converted files can differ before they are staged.
            if key and path.as_posix() in lfs and data[:4] == b"glTF":
                verified = "working-copy"
        if not verified:
            errors.append("LFS mismatch " + key)
        sidecar = Path(str(path) + ".import")
        settings = sidecar.read_text() if sidecar.exists() else ""
        if not settings:
            errors.append("missing import " + key)
        destinations = re.findall(r'^path(?:\.\w+)?="res://([^"]+)"', settings, re.M)
        row = dict(path=key, tier="light" if "/256/" in key else "full", bytes=len(data),
                   sha256=sha, lfs=verified, dimensions="", rgba="", alpha_range="", import_hash=digest(settings.encode()),
                   settings=dict(re.findall(r"^([\w/]+)=(.*)$", settings, re.M)), export_resources=destinations)
        files[key] = row
        if path.suffix == ".glb":
            parts = list(read_model(path, data, bind))
            surfaces.extend(parts)
            models[key] = parts
            for image in set(parts[0]["images"]) - {im for part in parts for im in part["maps"].values()}:
                bind(image, key + "#unused-image", "unresolved-image")
        else:
            row["dimensions"], row["rgba"], row["alpha_range"] = image_hash(path)

    overrides_used = []
    for name, (mesh, texture, count, emission) in bindings.items():
        for filename, role in overrides(name, mesh, texture, emission):
            folder = "scenery" if texture.startswith("textures/") or name.startswith("scenery_") else (
                "clutter" if name.startswith("clutter_") else "nature")
            full = f"{folder}/textures/{filename}"
            light = f"{folder}/256/textures/{filename}"
            for tier, key in [("full", full), ("light", light if light in files and filename != "rift_emission.png" else full)]:
                bind(key, "override:" + name, role)
                overrides_used.append(dict(variant=name, mesh=mesh, tier=tier, role=role, path=key))
    for name, slots in CATALOG.bindings.items():
        if name == slots[0]["mesh"]:
            continue
        for slot in slots:
            row = CATALOG.finishes[slot["finish"]]
            for tier, prefix in (("full", ""), ("light", "256/")):
                for channel, field in zip(library.CHANNELS, ("baseColorTexture", "normalTexture", "metallicRoughnessTexture")):
                    if row[channel] == "-":
                        continue
                    key = f"nature/{prefix}textures/{row[channel]}.png"
                    bind(key, "override:" + name, CHANNELS[field])
                    overrides_used.append(dict(variant=name, mesh=slot["mesh"], tier=tier, role=CHANNELS[field], path=key))
    errors.extend("missing dependency " + key for key in refs.keys() - files.keys())
    duplicates, exact = defaultdict(list), defaultdict(list)
    for key, row in files.items():
        row.update(roles=sorted(roles[key]), consumers=sorted(refs[key]))
        exact[row["sha256"]].append(key)
        if row["rgba"] and refs[key]:
            # Never merge differing compression, normal swizzles, mip or alpha import policies.
            params = tuple(sorted((k, v) for k, v in row["settings"].items() if "/" in k))
            duplicates[(row["tier"], row["dimensions"], row["rgba"], tuple(row["roles"]), params)].append(key)
    for row in files.values():
        row.update(identical_files=exact[row["sha256"]], equivalent_pixels=[],
                   unreferenced_candidate=bool(row["rgba"] and not row["consumers"]))
    for group in duplicates.values():
        if len(group) > 1:
            for key in group:
                files[key]["equivalent_pixels"] = group

    ranked = []
    for key, parts in models.items():
        name = Path(key).stem
        images = set(parts[0]["images"])
        owned = {p["surface"] for p in parts}
        retire = {im for im in images if refs[im] and refs[im] <= owned}
        triangles = sum(part["triangles"] for part in parts)
        limit = 2000 if key.startswith("clutter/") else 8000 if key.startswith("nature/") else 20000
        for part in parts:
            flags = part["flags"]
            paint = part["maps"].get(CHANNELS["baseColorTexture"])
            if paint and "check-cutout" in flags and files[paint]["alpha_range"] == (255, 255):
                flags.append("opaque-cutout-review")
            if len(parts) > 3:
                flags.append("many-surfaces")
            if triangles > limit:
                flags.append("high-triangle-review")
            if "wrap-before-atlas" in flags and "check-cutout" in flags:
                flags.append("needs-atlas-remap")
            maps = set(part["maps"].values())
            if name in protected:
                category = "protected"
            elif "geometry" in flags:
                category = "geometry repair"
            elif set(flags) & {"missing-uv", "check-uv-transform", "collapsed-uv-axis", "needs-atlas-remap"}:
                category = "needs re-UV/rebake"
            elif any(files[m]["equivalent_pixels"] for m in maps):
                category = "exact duplicate"
            elif maps and all(len(refs[m]) > 1 for m in maps):
                category = "already shared"
            elif "check-cutout" in flags or len(parts) > 3:
                category = "atlas candidate"
            elif maps and name.startswith(("deadtree_", "scenery_rock_", "tree_")):
                category = "compatible tile"
                flags.append("verify-seams-and-scale")
            else:
                category = "bespoke"
            part["classification"] = category
        if files[key]["tier"] == "light":
            continue
        categories = sorted({p["classification"] for p in parts})
        flags = sorted({f for p in parts for f in p["flags"]})
        # Exposure is placement-weighted source geometry, not visible GPU primitives.
        instances = sum(use[name].values())
        effort = max({"exact duplicate": 1, "compatible tile": 2, "atlas candidate": 3,
                      "needs re-UV/rebake": 4, "geometry repair": 4}.get(c, 5) for c in categories)
        removable = sum(files[im]["bytes"] for im in retire)
        # One canonical copy per group, restricted to paths whose last consumer is this model.
        redundant = sum(files[im]["bytes"] for im in retire if files[im]["equivalent_pixels"]
                        and files[im]["equivalent_pixels"][0] != im)
        priority = (removable / 1048576 + instances * triangles / 100000) / effort
        visual = bool(set(flags) & {"opaque-cutout-review", "missing-uv", "collapsed-uv-axis", "geometry"})
        ranked.append(dict(model=name, folder=key.split("/")[0], classifications=categories, flags=flags,
                           visual_review=visual,
                           triangles=triangles, surfaces=len(parts), glb_bytes=files[key]["bytes"],
                           image_bytes=sum(files[im]["bytes"] for im in images), exclusive_bytes=removable,
                           redundant_bytes=redundant, placements=instances, by_map=use[name],
                           weighted_triangles=instances * triangles, effort=effort, priority=round(priority, 4),
                           source=source(name, key.split("/")[0], images)))
    ranked.sort(key=lambda r: ("protected" in r["classifications"], not r["visual_review"], -r["priority"], r["model"]))
    out.mkdir(exist_ok=True, parents=True)
    write_table(out, "files", list(files.values()))
    write_table(out, "surfaces", surfaces)
    write_table(out, "models", ranked)
    write_table(out, "overrides", overrides_used)
    print(len(files), "files;", len(ranked), "models;", len(surfaces), "surfaces including light")
    if errors:
        raise SystemExit("\n".join(errors))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("usage", type=Path, help="TSV from dotnet run --file tools/material-usage.cs")
    parser.add_argument("--out", type=Path, default=Path(".perf/materials/audit"))
    parser.add_argument("--working-deadwood", "--working-converted", action="store_true", help="label unstaged pilot hashes separately")
    options = parser.parse_args()
    audit(options.usage, options.out, options.working_deadwood)
