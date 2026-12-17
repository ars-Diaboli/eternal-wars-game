#!/usr/bin/env python3
"""The models' simplification (ADR-563): a nature, clutter or map-object model with more triangles than its size on the map calls for is
simplified with gltfpack (meshoptimizer), within an error limit, so its shape keeps.

    python tools/simplify-models.py            # simplifies the models over their targets in place
    python tools/simplify-models.py --check    # writes nothing; exits 1 when a model would change
    python tools/simplify-models.py --report   # also lists each model looked at, kept or not
    python tools/simplify-models.py --keep .compare/originals   # copies each model it changes there first, to check it after

Needs Python 3.10+ and gltfpack on the PATH (`npm install -g gltfpack`). A model's target (`target`) is by what it is and, for an obstacle,
by the cells its scenery row blocks (`scenery.csv`); a target is a goal, not a cap: the simplifier stops at the error limit (half a
percent of the model's size, its normals, colours and texture coordinates weighed too; at 1 % cactus spines, roof tufts and seed heads went), so a model whose shape would suffer keeps
more triangles. What it would spoil is left alone: a model with a cut-out material (leaf cards: fewer cards make a coarser crown) and the
models in `KEPT`. A mesh whose triangles share almost no vertices (hard edges and texture seams everywhere) is tried again across those
seams, unless it is clutter: across seams grass blades fold into shards, where a blade's edges, being seams,
otherwise keep. These limits were set by rendering each model beside its original (ADR-563).

A simplified model carries in its `asset.extras` the hash of the file it was made from, so running this again changes nothing, and
`tools/nature-models.py` takes such a model for its pack's own. Run it after the intake and before `tools/model-textures.py` (which copies
each model into the light set) and the apps' import.
"""

from __future__ import annotations

import argparse
import csv
import hashlib
import json
import shutil
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
MODELS = REPO / "src" / "Godot" / "EternalWars.Godot.Assets" / "models"
CATALOG = REPO / "src" / "Core" / "data" / "scenery-models.csv"
SCENERY = REPO / "src" / "Core" / "data" / "scenery.csv"

ERROR = 0.005         # gltfpack's -se: the most a vertex may move, as a share of the model's extent
WORTH = 1.1           # a model within a tenth over its target is left as it is
SEAMED = 1.8          # vertices per triangle over which a mesh is all hard edges and seams, tried again across them

# Models kept as they were made: their grass blades, one or two triangles wide, shorten at any error limit that saves triangles.
KEPT = {"clutter_rubble_heath", "clutter_pebble_crescent"}

JSON_CHUNK = 0x4E4F534A
BIN_CHUNK = 0x004E4942


def target(folder: str, role: str, cells: int | None) -> int | None:
    """The triangles a model should hold at most, or None for a model left alone."""
    if folder == "objects":
        return 8_000  # a map object stands on one tile
    if folder == "clutter":
        return 2_000 if role == "clutter" else None  # drawn about half a tile wide, thousands of times
    if folder != "nature":
        return None
    if role == "obstacle":
        if cells is None:
            return 10_000
        return 8_000 if cells <= 1 else 10_000 if cells == 2 else 12_000 if cells <= 4 else 16_000 if cells <= 9 else 20_000
    return {"tree": 10_000, "deadtree": 8_000, "shrub": 6_000}.get(role)


def read_glb(data: bytes) -> tuple[dict, bytes]:
    if data[:4] != b"glTF":
        raise ValueError("not a GLB")
    offset, document, binary = 12, None, b""
    while offset < len(data):
        length, kind = struct.unpack_from("<II", data, offset)
        chunk = data[offset + 8 : offset + 8 + length]
        if kind == JSON_CHUNK:
            document = json.loads(chunk)
        elif kind == BIN_CHUNK:
            binary = chunk
        offset += 8 + length
    if document is None:
        raise ValueError("a GLB without its JSON")
    return document, binary


def write_glb(document: dict, binary: bytes) -> bytes:
    text = json.dumps(document, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    text += b" " * (-len(text) % 4)
    binary += b"\0" * (-len(binary) % 4)
    out = struct.pack("<II", len(text), JSON_CHUNK) + text
    if binary:
        out += struct.pack("<II", len(binary), BIN_CHUNK) + binary
    return struct.pack("<4sII", b"glTF", 2, 12 + len(out)) + out


def counts(document: dict) -> tuple[int, int]:
    """The triangles and vertices the model draws (each mesh as often as nodes use it)."""
    accessors = document.get("accessors", [])
    triangles = vertices = 0
    for node in document.get("nodes", []):
        if "mesh" not in node:
            continue
        for primitive in document["meshes"][int(node["mesh"])]["primitives"]:
            if int(primitive.get("mode", 4)) != 4:
                continue
            position = accessors[int(primitive["attributes"]["POSITION"])]
            vertices += int(position["count"])
            indices = accessors[int(primitive["indices"])]["count"] if "indices" in primitive else position["count"]
            triangles += int(indices) // 3
    return triangles, vertices


def simplified_from(data: bytes) -> str | None:
    """The hash of the file a simplified model was made from, or None for one not simplified."""
    document, _ = read_glb(data)
    return document.get("asset", {}).get("extras", {}).get("simplifiedFrom")


def cut_out(document: dict) -> bool:
    """Whether a material of the model cuts its picture out by alpha (leaf cards)."""
    return any(material.get("alphaMode", "OPAQUE") != "OPAQUE" for material in document.get("materials", []))


def gltfpack(data: bytes, ratio: float, permissive: bool) -> bytes:
    with tempfile.TemporaryDirectory() as folder:
        source, result = Path(folder) / "in.glb", Path(folder) / "out.glb"
        source.write_bytes(data)
        # -noq: plain attributes (no quantization extension); -tr: the pictures stay where the model points (beside it, ADR-554);
        # -sv: normals, colours and texture coordinates weigh in the error.
        command = ["gltfpack", "-i", str(source), "-o", str(result), "-si", f"{ratio:.4f}", "-se", str(ERROR), "-sv", "-noq", "-tr"]
        if permissive:
            command.append("-sp")
        done = subprocess.run(command, capture_output=True, text=True, shell=sys.platform == "win32")
        if done.returncode != 0 or not result.exists():
            raise RuntimeError(f"gltfpack failed: {done.stderr.strip() or done.stdout.strip()}")
        return result.read_bytes()


def simplify(data: bytes, goal: int, clutter: bool) -> tuple[bytes, int, bool] | None:
    """
    The model simplified toward its goal with its source's hash, its triangles and whether across seams (never for clutter);
    None when not worth it.
    """
    document, _ = read_glb(data)
    triangles, vertices = counts(document)
    ratio = min(1.0, goal / triangles)
    out = gltfpack(data, ratio, permissive=False)
    after, _ = counts(read_glb(out)[0])
    permissive = False
    if not clutter and after > goal * WORTH and vertices > triangles * SEAMED:
        wider = gltfpack(data, ratio, permissive=True)
        wider_after, _ = counts(read_glb(wider)[0])
        if wider_after < after:
            out, after, permissive = wider, wider_after, True
    if after > triangles * 0.9:
        return None  # not a tenth less: the original stays
    document, binary = read_glb(out)
    document.setdefault("asset", {}).setdefault("extras", {})["simplifiedFrom"] = hashlib.sha1(data).hexdigest()
    return write_glb(document, binary), after, permissive


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("--check", action="store_true", help="write nothing; exit 1 when a model would change")
    parser.add_argument("--report", action="store_true", help="list every model looked at")
    parser.add_argument("--keep", type=Path, metavar="DIR", help="copy each model it changes to DIR/<folder>/ first (for tools/compare-models.py)")
    parser.add_argument("models", nargs="*", help="only these models (file names without .glb)")
    arguments = parser.parse_args()
    if shutil.which("gltfpack") is None:
        print("gltfpack is not on the PATH: npm install -g gltfpack", file=sys.stderr)
        return 2

    with CATALOG.open(encoding="utf-8") as file:
        catalog = {row["model"]: row for row in csv.DictReader(file)}
    with SCENERY.open(encoding="utf-8") as file:
        footprints = {row["id"]: row["footprint"] for row in csv.DictReader(file)}

    changes = before_total = after_total = 0
    for folder in ("nature", "clutter", "objects"):
        for path in sorted((MODELS / folder).glob("*.glb")):
            if arguments.models and path.stem not in arguments.models:
                continue
            entry = catalog.get(path.stem, {})
            footprint = footprints.get(entry.get("row", ""), "")
            cells = footprint.count("B") or None
            goal = target(folder, entry.get("role", ""), cells)
            data = path.read_bytes()
            if goal is None or simplified_from(data) is not None:
                continue
            document, _ = read_glb(data)
            if "convertedFrom" in document.get("asset", {}).get("extras", {}):
                continue  # Simplified at intake before slot conversion. Never simplify the bound output.
            triangles, _ = counts(document)
            if triangles <= goal * WORTH:
                continue
            if path.stem in KEPT or cut_out(document):
                if arguments.report:
                    print(f"kept   {folder}/{path.name}: {triangles:,} triangles (goal {goal:,}; "
                          f"{'its grass blades' if path.stem in KEPT else 'its leaf cards'} would suffer)")
                continue
            result = simplify(data, goal, clutter=folder == "clutter")
            if result is None:
                if arguments.report:
                    print(f"kept   {folder}/{path.name}: {triangles:,} triangles (goal {goal:,}; the error limit allows no tenth less)")
                continue
            out, after, permissive = result
            changes += 1
            before_total += triangles
            after_total += after
            print(f"{'would ' if arguments.check else ''}write  {folder}/{path.name}: {triangles:,} -> {after:,} triangles "
                  f"(goal {goal:,}{', across seams' if permissive else ''})")
            if not arguments.check:
                if arguments.keep:
                    (arguments.keep / folder).mkdir(parents=True, exist_ok=True)
                    shutil.copyfile(path, arguments.keep / folder / path.name)
                path.write_bytes(out)
    print(f"{changes} models simplified, {before_total:,} -> {after_total:,} triangles")
    return 1 if arguments.check and changes else 0


if __name__ == "__main__":
    sys.exit(main())
