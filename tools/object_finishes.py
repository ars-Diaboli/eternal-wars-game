"""Shared quarry finishes for the site and mine workshops. Check by default, regenerate with --write."""
import argparse
import json
from pathlib import Path
import re
import struct

OBJECTS = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/models/objects"
ROOT = "res://shared/models/objects"
WORKSHOPS = {"Eternal Wars site-models": "site", "Eternal Wars mine-models": "mine"}
SLOTS = ("Alloy", "Timber", "Weathered")
# Sites using the same wood, forged metal and masonry quadrants as the wagon.
IRONWORK = {"object_border_guard_" + colour for colour in ("red", "green", "blue", "black")} | {
    "object_quest_guard", "object_prison"}
CHANNELS = ("stone", "normal", "orm", "grain")

# Match ObjectMaterials.Atlas. The obelisk is assembled by the mine workshop.
LANDMARKS = {
    "object_artifact-merchant", "object_astrologers-tower", "object_buff_rally-flag",
    "object_buff_stables", "object_buff_temple", "object_cartographer_surface",
    "object_cartographer_underground", "object_den-of-thieves", "object_hill-fort",
    "object_loot_lean-to", "object_loot_warriors-tomb", "object_observatory",
    "object_refugee-camp", "object_sacrificial-altar", "object_sanctuary",
    "object_seer-hut", "object_shrine_1", "object_shrine_2",
    "object_shrine_3", "object_sign", "object_sphinx",
    "object_training_dream-teacher", "object_training_gazebo", "object_training_learning-stone",
    "object_training_library", "object_training_marletto-tower", "object_training_star-axis",
    "object_training_training-grounds", "object_university", "object_war-academy",
    "object_war-machine-factory", "object_witch-hut",
}
PASSAGES = {
    f"object_{kind}_{colour}"
    for kind in ("border_gate", "keymaster", "magi_window", "magi_eye")
    for colour in ("red", "green", "blue", "black")
} | {
    "object_quest_gate", "object_garrison", "object_garrison_vertical", "object_combat-place",
    "object_gate_subterranean", "object_town-gate", "object_monolith_two-way",
    "object_monolith_entrance", "object_monolith_exit",
}
MASONRY = {"Weathered": (.25, .25), "Earth": (.75, .25), "Leaf": (.75, .25),
           "Timber": (.25, .75), "Bark": (.25, .75), "Alloy": (.75, .75)}


def quadrant_uv(points, normals, slots, uv, centres):
    """Project connected faces together and leave a gutter between atlas tiles."""
    import numpy as np
    axis = np.argmax(abs(normals), axis=1)[:, None]
    projected = np.stack((np.where(axis == 0, points[..., 2], points[..., 0]),
                          np.where(axis == 1, points[..., 2], -points[..., 1])), axis=-1)
    for slot, centre in centres.items():
        mask = slots == slot
        if not mask.any():
            continue
        faces = projected[mask]
        if slot == "Bark":
            faces = faces[..., ::-1]  # understory has horizontal fissures
        lo, hi = faces.min(axis=(0, 1)), faces.max(axis=(0, 1))
        uv[mask] = centre + (faces-(lo+hi)*.5)*(.44/max(hi-lo))


def deposit_uv(name, points, normals, slots, uv):
    """Mirror ObjectMaterials.Atlas. Leave animation tags and crystalline facets alone."""
    if name == "object_deposit_lumber":
        quadrant_uv(points, normals, slots, uv, {"Weathered": (.75, .75), "Timber": (.25, .25),
                                                "timber": (.25, .25)})
    elif name.startswith("object_deposit_") or name in {
            "object_mine_crystal", "object_mine_abandoned_crystal",
            "object_mine_sulfur", "object_mine_abandoned_sulfur"}:
        quadrant_uv(points, normals, slots, uv, {"Weathered": (.25, .25), "matte": (.75, .25),
                                                "metal": (.75, .75)})
    elif name.startswith("object_mine_"):
        # The wagon atlas has oak, wrought iron and stone. Map the stock and
        # the structure together before adding the district suffix.
        quadrant_uv(points, normals, slots, uv, {"Timber": (.25, .25), "timber": (.25, .25),
                                                "Alloy": (.75, .25), "metal": (.75, .25),
                                                "Weathered": (.75, .75), "matte": (.75, .75)})


def material(workshop, slot):
    """Keep the original GLB self-contained for viewers outside Godot."""
    alloy = slot == "Alloy"
    pbr = dict(baseColorTexture=dict(index=3 if slot == "Timber" else 0), metallicRoughnessTexture=dict(index=2),
               metallicFactor=.57 if alloy else .01, roughnessFactor=.48 if alloy else .94)
    scale = {"site": .48, "mine": .51}[workshop]
    return dict(name=slot, pbrMetallicRoughness=pbr, normalTexture=dict(index=1, scale=scale),
                occlusionTexture=dict(index=2))


def resource(workshop, slot):
    recipe = material(workshop, slot)
    pbr = recipe["pbrMetallicRoughness"]
    paint = CHANNELS[pbr["baseColorTexture"]["index"]]
    return f'''[gd_resource type="StandardMaterial3D" format=3]

[ext_resource type="Texture2D" path="{ROOT}/textures/object_quarry_{paint}.png" id="1_paint"]
[ext_resource type="Texture2D" path="{ROOT}/textures/object_quarry_orm.png" id="2_orm"]
[ext_resource type="Texture2D" path="{ROOT}/textures/object_quarry_normal.png" id="3_normal"]

[resource]
resource_name = "{slot}"
vertex_color_use_as_albedo = true
albedo_texture = ExtResource("1_paint")
metallic = {pbr["metallicFactor"]}
metallic_texture = ExtResource("2_orm")
metallic_texture_channel = 2
roughness = {pbr["roughnessFactor"]}
roughness_texture = ExtResource("2_orm")
roughness_texture_channel = 1
normal_enabled = true
normal_scale = {recipe["normalTexture"]["scale"]}
normal_texture = ExtResource("3_normal")
ao_enabled = true
ao_texture = ExtResource("2_orm")
metadata/_gltf_primary_texture_coord = 0
'''


def bindings(doc):
    """Only override exact matches from a known workshop, never animated or pickup slots."""
    workshop = WORKSHOPS.get(doc["asset"].get("generator"))
    if not workshop:
        return {}
    result = {}
    for index, source in enumerate(doc["materials"]):
        slot = source["name"]
        if slot not in SLOTS:
            continue
        if slot in result or source != material(workshop, slot):
            raise ValueError(f"Unexpected {slot} recipe")
        for i in (0, 1, 2, 3) if slot == "Timber" else (0, 1, 2):
            if (doc["textures"][i] != {"source": i} or
                    doc["images"][i]["uri"] != f"textures/object_quarry_{CHANNELS[i]}.png"):
                raise ValueError(f"Unexpected {slot} texture or sampler")
        users = [p for mesh in doc["meshes"] for p in mesh["primitives"] if p.get("material") == index]
        if not users or any(not {"NORMAL", "TEXCOORD_0", "COLOR_0"} <= p["attributes"].keys() for p in users):
            raise ValueError(f"Missing {slot} vertex attributes")
        path = f"{ROOT}/finishes/{workshop}_{slot.lower()}.tres"
        result[slot] = {"use_external/enabled": True, "use_external/fallback_path": path, "use_external/path": path}
    if not result:
        raise ValueError("No workshop finishes")
    return result


def sidecar(text, slots):
    # Godot writes this dictionary without indentation. Reject unrelated custom overrides.
    block = re.search(r"^_subresources=(\{.*?\})(?=\ngltf/)", text, re.M | re.S)
    if not block:
        raise ValueError("Missing import settings")
    existing = json.loads(block[1])
    if existing:
        if set(existing) != {"materials"} or not existing["materials"].keys() <= set(SLOTS):
            raise ValueError("Custom subresources")
        for item in existing["materials"].values():
            if (set(item) != {"use_external/enabled", "use_external/path", "use_external/fallback_path"}
                    or not item["use_external/enabled"]
                    or item["use_external/path"] != item["use_external/fallback_path"]
                    or not item["use_external/path"].startswith(ROOT + "/finishes/")):
                raise ValueError("Custom material binding")
    generated = json.dumps({"materials": slots}, sort_keys=True, indent=0)
    return text[:block.start(1)] + generated + text[block.end(1):]


def check(write=False):
    outputs = {}
    for family in WORKSHOPS.values():
        for slot in SLOTS:
            outputs[OBJECTS / "finishes" / f"{family}_{slot.lower()}.tres"] = resource(family, slot)
    surfaces = scenes = 0
    for model in sorted(OBJECTS.glob("*.glb")):
        with model.open("rb") as stream:
            header = stream.read(20)
            if header[:4] != b"glTF":
                raise ValueError(f"Fetch Git LFS content for {model.name}")
            doc = json.loads(stream.read(struct.unpack_from("<I", header, 12)[0]))
        path = model.with_suffix(".glb.import")
        text = path.read_text(encoding="utf-8")
        try:
            slots = bindings(doc)
            if slots:
                outputs[path] = sidecar(text, slots)
                scenes += 1
                surfaces += len(slots)
            elif ROOT + "/finishes/" in text:
                raise ValueError("Unexpected shared finish")
        except ValueError as exc:
            raise ValueError(f"{model.name} — {exc}") from exc
    if not scenes:
        raise ValueError("No workshop models found")
    for path, content in outputs.items():
        if path.exists() and path.read_text(encoding="utf-8") == content:
            continue
        if not write:
            raise ValueError(f"Stale {path.name}. Run tools/object_finishes.py --write")
        path.parent.mkdir(exist_ok=True)
        path.write_text(content, encoding="utf-8", newline="\n")
    print(f"{scenes} objects, {surfaces} structural surfaces, {len(outputs)-scenes} shared finishes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true", help="Update finish resources and Godot material overrides")
    check(parser.parse_args().write)
