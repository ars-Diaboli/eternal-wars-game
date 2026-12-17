"""Shared finish catalog and post-simplification slot conversion (ADR-585)."""
import csv
import hashlib
import math
from pathlib import Path
import re
import runpy
import struct

from material_relief import grade

CUTOUT = {"canopy", "understory"}
NORMAL_SCALE = {"wood": 0.84, "bark": 0.84, "understory": 0.55, "granite": 0.62,
                "basalt": 0.65, "desert": 0.77, "moss": 0.77}

REPO = Path(__file__).resolve().parents[1]
DATA = REPO / "src/Core/data"
CHANNELS = ("albedo", "normal", "orm")


def rows(path):
    with path.open(encoding="utf-8-sig") as file:
        for record in csv.DictReader(file):
            if None in record or not all(re.fullmatch(r"[a-zA-Z0-9_-]+", v or "") for v in record.values()):
                raise ValueError(f"{path}: invalid identifier {record}")
            yield record


def protected():
    tests = REPO / "tests/EternalWars.Core.Tests/Domain/SceneryArtTests.cs"
    section = tests.read_text(encoding="utf-8").split("ReviewedOriginalsUseTheirOwnMeshes")[0]
    names = set(re.findall(r'InlineData\("([^"]+)"\)', section))
    if len(names) < 23:
        raise ValueError("Missing protected mesh list")
    return names


class Catalog:
    def __init__(self, data=DATA):
        self.finishes = {}
        self.bindings = {}
        keep = protected()
        for row in rows(data / "material-finishes.csv"):
            name = row["id"]
            if name == "bark_dead":
                row.setdefault("recipe", "wood")  # ADR-585 rollback
            role = row.get("recipe")
            simple = role in ("bark", "canopy") and row["normal"] == row["orm"] == "-"
            if (role not in NORMAL_SCALE and role != "canopy" or name in self.finishes
                    or role == "canopy" and not simple
                    or any(not row[c].endswith("_" + c) for c in (("albedo",) if simple else CHANNELS))):
                raise ValueError(f"Duplicate ID or incorrect channel on {name}")
            self.finishes[name] = row
        for row in rows(data / "material-bindings.csv"):
            name = row["variant"]
            if row["mesh"] in keep or name in keep or row["finish"] not in self.finishes:
                raise ValueError(f"Protected mesh or unknown finish on {name}")
            row["recipe"] = self.finishes[row["finish"]]["recipe"]
            self.bindings.setdefault(name, []).append(row)
        for name, slots in self.bindings.items():
            source = self.bindings.get(slots[0]["mesh"], [])
            layout = lambda entries: [(s["mesh"], s["source"], s["slot"], s["recipe"]) for s in entries]
            if (layout(source) != layout(slots) or len({s["mesh"] for s in slots}) != 1
                    or any(len({s[k] for s in slots}) != len(slots) for k in ("slot", "source"))):
                raise ValueError(f"Inconsistent slot layout on {name}")
        self.meshes = {s[0]["mesh"] for s in self.bindings.values()}
        self.maps = {row[c] + ".png" for row in self.finishes.values() for c in CHANNELS if row[c] != "-"}
        self.cutouts = {r["albedo"] + ".png" for r in self.finishes.values() if r["recipe"] in CUTOUT}
        if self.cutouts.intersection(r["albedo"] + ".png" for r in self.finishes.values() if r["recipe"] not in CUTOUT):
            raise ValueError("An albedo cannot mix masked and opaque filtering")


def validate(doc, binary, slots, converted):
    if doc.get("animations") or doc.get("skins"):
        raise ValueError("Animated geometry cannot use the static finish path")
    if len(doc["meshes"]) != 1 or sum("mesh" in n for n in doc["nodes"]) != 1:
        raise ValueError("Expected one static mesh part")
    parts = doc["meshes"][0]["primitives"]
    materials = doc["materials"]
    if len(parts) != len(slots) or len(materials) != len(slots):
        raise ValueError("Merged or extra surfaces")
    if converted and (doc.get("images") or doc.get("textures")):
        raise ValueError("Converted GLB still binds images")
    for p, slot in zip(parts, slots):
        expected = "ew_" + slot["slot"] if converted else slot["source"]
        if p.get("mode", 4) != 4 or p.get("material", -1) not in range(len(materials)):
            raise ValueError(f"Missing material or invalid topology on {expected}")
        mat = materials[p["material"]]
        role = slot.get("recipe", "wood")
        masked = not converted and role in CUTOUT
        if (mat["name"] != expected or mat.get("alphaMode", "OPAQUE") != ("MASK" if masked else "OPAQUE")
                or masked and (not mat.get("doubleSided") or abs(mat.get("alphaCutoff", 0.5) - 0.39) > 0.001)):
            raise ValueError(f"Missing, reordered or incompatible slot {expected}")
        attrs = p["attributes"]
        if not {"POSITION", "NORMAL", "TEXCOORD_0"} <= attrs.keys() or ("COLOR_0" in attrs) != (role != "bark"):
            raise ValueError(f"Missing attributes on {expected}")
        uv = doc["accessors"][attrs["TEXCOORD_0"]]
        if (uv["type"] != "VEC2" or uv["componentType"] != 5126 or "sparse" in uv
                or uv["count"] != doc["accessors"][attrs["POSITION"]]["count"]):
            raise ValueError("Invalid UV0 layout")
        view = doc["bufferViews"][uv["bufferView"]]
        offset = uv.get("byteOffset", 0)
        stride = view.get("byteStride", 8)
        if stride < 8 or stride % 4 or offset < 0 or offset % 4 or offset + (uv["count"]-1)*stride + 8 > view["byteLength"]:
            raise ValueError("UV0 exceeds its buffer view")
        start = view.get("byteOffset", 0) + offset
        coords = [struct.unpack_from("<ff", binary, start + i*stride) for i in range(uv["count"])]
        if len(coords) < 3 or any(not all(map(math.isfinite, axis)) or min(axis) == max(axis)
                                  for axis in zip(*coords)):
            raise ValueError("Nonfinite or collapsed UV0")
        for field in (mat, mat.get("pbrMetallicRoughness", {})):
            if any(isinstance(v, dict) and (v.get("texCoord", 0) or v.get("extensions"))
                   for k, v in field.items() if k.endswith("Texture")):
                raise ValueError("Only untransformed UV0 is supported")


def convert(name, normalized, catalog, simplified=None):
    """Use the same simplifier and soft budgets as ordinary intake. Preserve both input hashes."""
    tools = runpy.run_path(str(REPO / "tools/simplify-models.py"))
    slots = catalog.bindings[name]
    if name not in catalog.meshes:
        raise ValueError(f"Not a source mesh: {name}")
    doc, binary = tools["read_glb"](normalized)
    validate(doc, binary, slots, False)
    sha = hashlib.sha1(normalized).hexdigest()
    if simplified is None:
        with tools["CATALOG"].open(encoding="utf-8") as file:
            entry = next(r for r in csv.DictReader(file) if r["model"] == name)
        with tools["SCENERY"].open(encoding="utf-8") as file:
            cells = next((r["footprint"].count("B") or None for r in csv.DictReader(file) if r["id"] == entry["row"]), None)
        goal = tools["target"]("nature", entry["role"], cells)
        if goal and name not in tools["KEPT"] and tools["counts"](doc)[0] > goal * tools["WORTH"]:
            result = tools["simplify"](normalized, goal, clutter=False)
            simplified = result[0] if result else None
    if simplified is not None:
        if tools["simplified_from"](simplified) != sha:
            raise ValueError("Stale simplified input")
        doc, binary = tools["read_glb"](simplified)
        validate(doc, binary, slots, False)
    doc["asset"].setdefault("extras", {}).update(normalizedFrom=sha,
        convertedFrom=hashlib.sha256(simplified or normalized).hexdigest())
    binary = bytearray(binary)
    for p, slot in zip(doc["meshes"][0]["primitives"], slots):
        grade(doc, binary, p, slot["recipe"])
        doc["materials"][p["material"]] = {"name": "ew_" + slot["slot"]}
    for key in ("images", "textures", "samplers"):
        doc.pop(key, None)
    validate(doc, binary, slots, True)
    return tools["write_glb"](doc, binary)


def resource(tier, row):
    path = f"res://shared/models/nature/{tier}textures/"
    role = row["recipe"]
    lines = ['[gd_resource type="StandardMaterial3D" format=3]', '']
    for channel, key in (("albedo", "1_color"), ("orm", "2_data"), ("normal", "3_normal")):
        if row[channel] != "-":
            lines.append(f'[ext_resource type="Texture2D" path="{path}{row[channel]}.png" id="{key}"]')
    lines.extend(["", "[resource]"])
    if role not in ("wood", "bark"):
        lines.append("cull_mode = 2")
    if role in CUTOUT:
        lines.extend(["transparency = 2", "alpha_scissor_threshold = 0.39"])
    if role != "bark":
        lines.append("vertex_color_use_as_albedo = true")
    lines.append('albedo_texture = ExtResource("1_color")')
    if row["normal"] != "-":
        lines.extend(['metallic_texture = ExtResource("2_data")', "metallic_texture_channel = 2",
                      'roughness_texture = ExtResource("2_data")', "roughness_texture_channel = 1",
                      "normal_enabled = true", f"normal_scale = {NORMAL_SCALE[role]}",
                      'normal_texture = ExtResource("3_normal")'])
    else:
        lines.append("roughness = 0.91")
    return "\n".join(lines) + "\n"


def finish_file(root, tier, finish):
    return root / "materials" / tier / "finishes" / (finish + ".tres")
