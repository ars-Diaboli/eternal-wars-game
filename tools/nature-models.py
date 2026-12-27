#!/usr/bin/env python3
"""The nature models' intake (ADR-554): the trees, dead trees, shrubs, obstacles, remains, hamlet buildings, farmyard props and walkable clutter of the
supplied Godot packs into the shared models folders, under this project's names, their pictures beside them.

    python tools/nature-models.py <folder>            # <folder> holds the packs unzipped (each Godot_<Pack>.zip into a folder of its own)
    python tools/nature-models.py <folder> --check    # writes nothing; exits 1 when a model or picture would change

Each pack's GLB is written to `models/nature/` (trees, dead trees, shrubs, obstacles, remains, buildings, farmyard props) or `models/clutter/`
(walkable clutter):

- named by what it is: `tree_<species>`, `deadtree_<name>` (the packs' `dead_` / `dead2_` dropped), `shrub_<species>`, `obstacle_<name>`,
  `building_<name>`, `rural_<name>`, `clutter_<name>` (a ground in the packs' names dropped: `swamp_`, `shallow-water_`, `shallow_water_`, `shallows_`, `tundra_`,
  `cursed-lands_`, `sand_`, `beach_`, `wasteland_`, `rocky-ground_`, and in the nature folder the theme `blight_`;
  the grounds are in `scenery-models.csv`, not the name);
- its embedded pictures taken out into the folder's `textures/` as PNG, named after the model, its material and the picture's use
  (`tree_european_beech_leaves_albedo.png`); a picture with the same bytes as one written already is shared, not written twice;
- the obstacles' collision hull (`Block-convcolonly`) left out: the map blocks by tiles, not by shapes;
- each new picture given a `.import` (compressed for the GPU with mipmaps; a normal map as a normal map) that Godot completes on import;
- the pack's notes (its footprint and bounds JSON, its index CSV, its readme) kept in `tools/model-packs/<pack>/`, where
  `tools/scenery-rows.py` reads the outlines (ADR-565).

`tools/simplify-models.py` then simplifies the models heavier than their size on the map calls for (a model it simplified from this
pack's file counts as unchanged here), and `tools/model-textures.py` scales pictures over 1024 px and makes the light set.
For the fitted tree packs use Python 3.10+, NumPy, SciPy and Pillow. Set MESHOPTIMIZER to the
library used by geometry-catalog.py. The fitted obstacles come from habitat_obstacles.py (ADR-788).
"""

from __future__ import annotations

import argparse
import hashlib
import json
import struct
import sys
from pathlib import Path

import material_library as library
import nature_foliage
import timber_finishes
import tree_finishes
from obstacle_fit import CARVINGS, GROVE, OBSTACLES, WEATHERED_PROPS

ROOT = Path(__file__).resolve().parent.parent / "src" / "Godot" / "EternalWars.Godot.Assets" / "models"
PACK_DATA = Path(__file__).resolve().parent / "model-packs"
# A pack's own notes, kept for later (ADR-565): its outlines and bounds, its index of sizes and triangles, its readme.
PACK_NOTES = ("*.json", "*_index.csv", "README*.txt")
NATURE = ROOT / "nature"
CLUTTER = ROOT / "clutter"
HULL = "Block-convcolonly"

# The packs' model folders: where their models go and the prefix their names take.
PACKS: dict[str, tuple[Path, str]] = {
    "broadleaf_01": (NATURE, "tree_"),
    "conifers": (NATURE, "tree_"),
    "conifers_02": (NATURE, "tree_"),
    "woodland": (NATURE, "tree_"),
    "highlands": (NATURE, "tree_"),
    "dryland_trees": (NATURE, "tree_"),
    "equatorial_trees": (NATURE, "tree_"),
    "southeast_asia_trees": (NATURE, "tree_"),
    "tropical_trees": (NATURE, "tree_"),
    "world_trees": (NATURE, "tree_"),
    "deadwood": (NATURE, "deadtree_"),
    "deadwood_ii": (NATURE, "deadtree_"),
    "northern_understory": (NATURE, "shrub_"),
    "temperate_understory": (NATURE, "shrub_"),
    "desert_obstacles": (NATURE, ""),
    "desert_obstacles_ii": (NATURE, ""),
    "stone_obstacles": (NATURE, ""),
    "stone_obstacles_ii": (NATURE, ""),
    "stone_obstacles_iii": (NATURE, ""),
    "stone_obstacles_iv": (NATURE, ""),
    "wetland_obstacles": (NATURE, ""),
    "wetland_obstacles_ii": (NATURE, ""),
    "woodland_obstacles": (NATURE, ""),
    "woodland_obstacles_ii": (NATURE, ""),
    "creature_remains": (NATURE, ""),
    "giant_skeletons": (NATURE, ""),
    "medieval_hamlet": (NATURE, ""),
    "medieval_hamlet_ii": (NATURE, ""),
    "medieval_hamlet_iii": (NATURE, ""),
    "medieval_hamlet_iv": (NATURE, ""),
    "rural_equipment": (NATURE, ""),
    "rural_equipment_ii": (NATURE, ""),
    "drowned_reaches": (NATURE, ""),
    "shallow_backwater": (NATURE, ""),
    "shallow_backwater_ii": (NATURE, ""),
    "tundra_fells": (NATURE, ""),
    "tundra_outcrops": (NATURE, ""),
    "tundra_treeline": (NATURE, ""),
    "amber_wadi": (NATURE, ""),
    "blackbriar_vale": (NATURE, ""),
    "brine_cove": (NATURE, ""),
    "knell_fen": (NATURE, ""),
    "pall_wood": (NATURE, ""),
    "salt_reach": (NATURE, ""),
    "thornfall": (NATURE, ""),
    "vesper_moor": (NATURE, ""),
    "ash_divide": (NATURE, ""),
    "dry_arroyo": (NATURE, ""),
    "frost_cirque": (NATURE, ""),
    "grey_arete": (NATURE, ""),
    "red_scarp": (NATURE, ""),
    "silk_hollow": (NATURE, ""),
    "sunstone": (NATURE, ""),
    "widow_vale": (NATURE, ""),
    "walkable_clutter": (CLUTTER, ""),
    "walkable_clutter_02": (CLUTTER, ""),
    "swamp": (CLUTTER, ""),
    "shallow_water": (CLUTTER, ""),
    "woodland_clutter": (CLUTTER, ""),
    "woodland_clutter_ii": (CLUTTER, ""),
    "tundra_heath": (CLUTTER, ""),
    "tundra_stones": (CLUTTER, ""),
    "ashen_hollow": (CLUTTER, ""),
    "riffle_and_fen": (CLUTTER, ""),
    "sirocco": (CLUTTER, ""),
    "tide_line": (CLUTTER, ""),
    "high_tarn": (CLUTTER, ""),
    "red_gully": (CLUTTER, ""),
}

# Names two packs share, told apart: (pack folder, source name) -> name.
RENAMED = {
    ("woodland_clutter_ii", "clutter_wood_sorrel"): "clutter_sorrel_litter",
    ("tundra_outcrops", "obstacle_tundra_basalt_pipes"): "obstacle_basalt_stack",
    ("blackbriar_vale", "obstacle_cursed-lands_dry_well"): "obstacle_bramble_well",
    ("blackbriar_vale", "obstacle_cursed-lands_hollow_elder"): "obstacle_blighted_elder",
    ("brine_cove", "obstacle_beach_willow_creels"): "obstacle_lobster_creels",
    ("red_scarp", "obstacle_wasteland_hookthorn"): "obstacle_hookthorn_brake",
    ("high_tarn", "clutter_rocky-ground_blue_fescue"): "clutter_alpine_fescue",
    ("high_tarn", "clutter_rocky-ground_creeping_juniper"): "clutter_juniper_mat",
    ("high_tarn", "clutter_rocky-ground_stonecrop"): "clutter_goldmoss",
}

GLB_MAGIC = b"glTF"
JSON_CHUNK = 0x4E4F534A
BIN_CHUNK = 0x004E4942

ALBEDO_IMPORT = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=2
compress/high_quality=false
compress/lossy_quality=0.7
compress/uastc_level=0
compress/rdo_quality_loss=0.0
compress/hdr_compression=1
compress/normal_map={normal}
compress/channel_pack=0
mipmaps/generate=true
mipmaps/limit=-1
roughness/mode=0
roughness/src_normal=""
process/channel_remap/red=0
process/channel_remap/green=1
process/channel_remap/blue=2
process/channel_remap/alpha=3
process/fix_alpha_border=true
process/premult_alpha=false
process/normal_map_invert_y=false
process/hdr_as_srgb=false
process/hdr_clamp_exposure=false
process/size_limit=0
detect_3d/compress_to=0
"""


def read_glb(data: bytes) -> tuple[dict, bytes]:
    magic, version, _ = struct.unpack_from("<4sII", data, 0)
    if magic != GLB_MAGIC or version != 2:
        raise ValueError("not a glTF 2 binary")
    offset, document, binary = 12, None, b""
    while offset < len(data):
        length, kind = struct.unpack_from("<II", data, offset)
        chunk = data[offset + 8 : offset + 8 + length]
        offset += 8 + length
        if kind == JSON_CHUNK:
            document = json.loads(chunk)
        elif kind == BIN_CHUNK:
            binary = chunk
    if document is None:
        raise ValueError("no JSON chunk")
    return document, binary


def simplified_from(data: bytes) -> str | None:
    """The hash of the file a model simplified by `tools/simplify-models.py` was made from, or None for one not simplified."""
    document, _ = read_glb(data)
    return document.get("asset", {}).get("extras", {}).get("simplifiedFrom")


def write_glb(document: dict, binary: bytes) -> bytes:
    text = json.dumps(document, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    text += b" " * (-len(text) % 4)
    body = binary + b"\0" * (-len(binary) % 4)
    chunks = struct.pack("<II", len(text), JSON_CHUNK) + text
    if body:
        chunks += struct.pack("<II", len(body), BIN_CHUNK) + body
    return struct.pack("<4sII", GLB_MAGIC, 2, 12 + len(chunks)) + chunks


def target_name(pack: str, source: str) -> str:
    folder, prefix = PACKS[pack]
    if (pack, source) in RENAMED:
        return RENAMED[(pack, source)]
    name = source
    for dropped in ("dead2_", "dead_"):
        if prefix == "deadtree_" and name.startswith(dropped):
            name = name[len(dropped) :]
    # A ground (or a theme such as blight) in the name would tie the model to it (a clutter_<terrain>_ file is that ground's stony piece): the
    # catalog lists its grounds and its kind.
    grounds = ("swamp_", "shallow-water_", "shallows_", "tundra_", "cursed-lands_", "sand_", "beach_", "wasteland_", "rocky-ground_") if (
        folder == CLUTTER) else ("shallow_water_", "tundra_", "cursed-lands_", "sand_", "beach_", "wasteland_", "rocky-ground_", "blight_")
    for dropped in (f"{prefix or name.split('_')[0] + '_'}{ground}" for ground in grounds):
        if name.startswith(dropped):
            name = dropped[: dropped.index("_") + 1] + name[len(dropped) :]
    return prefix + name


def without_hull(document: dict) -> dict:
    """The document without the collision hull's node (and its mesh, if no other node draws it)."""
    nodes = document.get("nodes", [])
    hulls = {i for i, node in enumerate(nodes) if node.get("name") == HULL}
    if not hulls:
        return document
    keep = [i for i in range(len(nodes)) if i not in hulls]
    renumber = {old: new for new, old in enumerate(keep)}
    hull_meshes = {nodes[i]["mesh"] for i in hulls if "mesh" in nodes[i]}
    kept_meshes = {nodes[i]["mesh"] for i in keep if "mesh" in nodes[i]}
    document["nodes"] = [nodes[i] for i in keep]
    for node in document["nodes"]:
        if "children" in node:
            node["children"] = [renumber[c] for c in node["children"] if c in renumber]
            if not node["children"]:
                del node["children"]
    for scene in document.get("scenes", []):
        scene["nodes"] = [renumber[n] for n in scene.get("nodes", []) if n in renumber]
    dropped = sorted(hull_meshes - kept_meshes)
    if dropped:
        mesh_renumber = {}
        meshes = []
        for index, mesh in enumerate(document["meshes"]):
            if index not in dropped:
                mesh_renumber[index] = len(meshes)
                meshes.append(mesh)
        document["meshes"] = meshes
        for node in document["nodes"]:
            if "mesh" in node:
                node["mesh"] = mesh_renumber[node["mesh"]]
    return document


def picture_uses(document: dict) -> dict[int, tuple[str, str]]:
    """For each image: the material's last word (bark, leaves, rock…) and the picture's use (albedo, normal, orm, emissive, occlusion)."""
    textures = document.get("textures", [])
    uses: dict[int, tuple[str, str]] = {}

    def mark(reference: dict | None, material: dict, use: str) -> None:
        if reference is None:
            return
        source = textures[reference["index"]].get("source")
        if source is not None and source not in uses:
            name = material.get("name", "")
            part = name.rsplit("_", 1)[-1].lower() if "_" in name else name.lower()
            uses[source] = (part or "mat", use)

    for material in document.get("materials", []):
        pbr = material.get("pbrMetallicRoughness", {})
        mark(pbr.get("baseColorTexture"), material, "albedo")
        mark(material.get("normalTexture"), material, "normal")
        mark(pbr.get("metallicRoughnessTexture"), material, "orm")
        mark(material.get("occlusionTexture"), material, "occlusion")
        mark(material.get("emissiveTexture"), material, "emissive")
    return uses


class Run:
    def __init__(self, check: bool, replace: bool = False, catalog=None, stage=None) -> None:
        self.catalog = catalog or library.Catalog()
        self.stage = stage
        self.check = check
        self.replace = replace
        self.changes: list[str] = []
        self.by_hash: dict[str, Path] = {}  # a picture's bytes -> the file written for them
        self.models: set[Path] = set()

    def put(self, path: Path, data: bytes) -> None:
        if self.stage is not None:
            path = self.stage / path.relative_to(ROOT)
        if path.exists() and path.read_bytes() == data:
            return
        if path.exists() and not self.replace:
            # Another pack's model (or its picture) already has this name: two packs must not share one file.
            raise ValueError(f"{path.relative_to(ROOT)} exists with other bytes: add the model to RENAMED, or pass --replace for a changed pack")
        self.changes.append(f"write  {path.relative_to(self.stage or ROOT)}")
        if not self.check:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)

    def put_text(self, path: Path, text: str) -> None:
        if self.stage is not None:
            # Preserve stable import IDs and settings when staging an existing resource.
            if path.exists():
                self.put(path, path.read_bytes())
                return
            path = self.stage / path.relative_to(ROOT)
        if path.exists():
            return  # Godot completes an import file (its id and paths); it is not written again
        self.changes.append(f"write  {path.relative_to(self.stage or ROOT)}")
        if not self.check:
            path.write_text(text, encoding="utf-8", newline="\n")

    def notes(self, pack: str, folder: Path) -> None:
        """Keeps the pack's notes beside the folder of its models in tools/model-packs/<pack>/ (the packs themselves stay with the owner)."""
        for pattern in PACK_NOTES:
            for note in sorted(folder.glob(pattern)):
                target = PACK_DATA / pack / note.name
                data = note.read_bytes()
                if target.exists() and target.read_bytes() == data:
                    continue
                self.changes.append(f"write  {target.relative_to(PACK_DATA.parent.parent).as_posix()}")
                if not self.check:
                    target.parent.mkdir(parents=True, exist_ok=True)
                    target.write_bytes(data)

    def model(self, pack: str, source: Path) -> None:
        folder, _ = PACKS[pack]
        name = target_name(pack, source.stem)
        target = folder / f"{name}.glb"
        if target in self.models:
            raise ValueError(f"two models named {target.name}: add one to RENAMED")
        self.models.add(target)
        # Older scenery still borrows whole images from these packs, independent of the fitted mesh.
        shared = name in {"obstacle_bald_cypress", "obstacle_basalt_pipes", "obstacle_chalk_scree",
                          "obstacle_ochre_hoodoos", "obstacle_tilted_slate", "obstacle_sandstone_steps",
                          "obstacle_obsidian_scree"}
        if (name in CARVINGS or name in OBSTACLES and not shared) and name not in self.catalog.meshes:
            return

        document, binary = read_glb(source.read_bytes())
        document = without_hull(document)
        uses = picture_uses(document)
        images = document.get("images", [])
        views_out: dict[int, None] = {}
        for index, image in enumerate(images):
            if "bufferView" not in image:
                raise ValueError(f"{source.name}: picture {index} is not inside the file")
            if name in timber_finishes.MODELS:
                # The new timber atlas replaces the embedded woodland paint.
                views_out[image["bufferView"]] = None
                continue
            view = document["bufferViews"][image["bufferView"]]
            start = view.get("byteOffset", 0)
            data = binary[start : start + view["byteLength"]]
            if image.get("mimeType") != "image/png":
                raise ValueError(f"{source.name}: picture {index} is {image.get('mimeType')}, not PNG")
            part, use = uses.get(index, ("mat", "albedo"))
            digest = hashlib.sha1(data).hexdigest()
            canonical = f"{name}_{part}_{use}.png"
            if name == "obstacle_sandstone_steps" and use != "albedo":
                continue
            if name.startswith("obstacle_") and canonical in nature_foliage.ALIASES:
                canonical = nature_foliage.full_name(canonical)
                existing = folder / "textures" / canonical
                if existing.exists() and existing.read_bytes() != data:
                    raise ValueError(f"{source.name}: review shared foliage before changing {canonical}")
            converted = name in self.catalog.meshes
            # Pack traversal order must not change the normalized hash or a declared finish path.
            picture = None if converted else self.by_hash.get(digest)
            if picture is None:
                picture = folder / "textures" / canonical
                if not converted or canonical in self.catalog.maps:
                    self.by_hash[digest] = picture
                    if converted and not self.check and self.stage is None and (not picture.exists() or picture.read_bytes() != data):
                        raise ValueError(f"Stage changed map {canonical} with material-build.py")
                    self.put(picture, data)
                    self.put_text(picture.with_name(picture.name + ".import"), ALBEDO_IMPORT.format(normal=1 if use == "normal" else 0))
            views_out[image["bufferView"]] = None
            image.pop("bufferView")
            image.pop("mimeType", None)
            image["uri"] = f"textures/{picture.name}"
            image["name"] = picture.stem if converted else image.get("name", picture.stem)

        # These catalog entries bind their own textures to the shared meshes.
        if name in {"clutter_ochre_gravel",
                    "clutter_ash_gravel",
                    "clutter_flint_shingle",
                    "clutter_fossil_bed",
                    "clutter_sandstone_flakes",
                    "obstacle_iron_nodules",
                    "tree_blue_spruce",
                    "tree_black_spruce",
                    "tree_european_larch",
                    "tree_western_redcedar",
                    "tree_norway_spruce",
                    "tree_silver_fir"}:
            return
        # Stage declared rock finishes with the fitted geometry, never the older pack mesh.
        if name in OBSTACLES and name in self.catalog.meshes and self.stage is not None:
            from habitat_obstacles import build, scenery_catalog
            staged = self.stage / target.relative_to(ROOT)
            staged.parent.mkdir(parents=True, exist_ok=True)
            build(staged.parent, OBSTACLES[name], scenery_catalog()[name], self.catalog)
        # Retain shared paint above but keep the fitted replacements from habitat_obstacles.py.
        if name in WEATHERED_PROPS and name not in self.catalog.meshes:
            return  # Keep shared images above. The fitted mesh uses a reviewed source snapshot.
        if name in OBSTACLES or name in {"obstacle_river_shingle", "obstacle_salt_ridge",
                    "obstacle_moss_matriarch", "obstacle_lichen_crown"}:
            return

        # The binary without the pictures' views; the other views moved down to close the gaps.
        out = bytearray()
        renumber: dict[int, int] = {}
        views = []
        for number, view in enumerate(document.get("bufferViews", [])):
            if number in views_out:
                continue
            start = view.get("byteOffset", 0)
            chunk = binary[start : start + view["byteLength"]]
            out += b"\0" * (-len(out) % 4)
            view["byteOffset"] = len(out)
            out += chunk
            renumber[number] = len(views)
            views.append(view)
        document["bufferViews"] = views
        for accessor in document.get("accessors", []):
            if "bufferView" in accessor:
                accessor["bufferView"] = renumber[accessor["bufferView"]]
        if document.get("buffers"):
            document["buffers"][0]["byteLength"] = len(out)
        if name in GROVE:
            import grove_models
            if GROVE[name]["family"] == "snags":
                model = grove_models.snag(name, self.catalog)
                if name in self.catalog.meshes and not self.check and self.stage is None and (
                        not target.exists() or target.read_bytes() != model):
                    raise ValueError(f"Stage changed converted mesh {name} with material-build.py")
                self.put(target, model)
                return
            out = grove_models.shape(name, document, out)
        model = write_glb(document, bytes(out))
        if name in self.catalog.meshes:
            output = library.convert(name, model, self.catalog)
            if name in WEATHERED_PROPS:
                from weathered_props import finish
                output = finish(name, output)
            if not self.check and self.stage is None and (not target.exists() or target.read_bytes() != output):
                raise ValueError(f"Stage changed converted mesh {name} with material-build.py")
            self.put(target, output)
            return
        if target.exists() and simplified_from(target.read_bytes()) == hashlib.sha1(model).hexdigest():
            return  # simplified from exactly this (tools/simplify-models.py, ADR-563): already the pack's model
        if name in timber_finishes.MODELS:
            timber_finishes.apply_finish(document)
            model = write_glb(document, bytes(out))
        elif name in tree_finishes.RECIPES:
            tree_finishes.bind(name, document)
            model = write_glb(document, bytes(out))
        self.put(target, model)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("packs", type=Path, help="the folder the packs were unzipped into")
    parser.add_argument("--check", action="store_true", help="write nothing; exit 1 when something would change")
    parser.add_argument("--replace", action="store_true", help="let a pack's changed model replace the file it wrote before")
    arguments = parser.parse_args()
    run = Run(arguments.check, arguments.replace)
    found = 0
    packs: dict[str, Path] = {}
    for source in sorted(arguments.packs.rglob("*.glb")):
        pack = source.parent.name
        if pack not in PACKS:
            print(f"skip   {source} (not a known pack folder)", file=sys.stderr)
            continue
        run.model(pack, source)
        packs.setdefault(pack, source.parent.parent)
        found += 1
    for pack, folder in sorted(packs.items()):
        run.notes(pack, folder)
    for line in run.changes:
        print(line)
    print(f"{found} models, {len(run.by_hash)} pictures, {len(run.changes)} changes")
    return 1 if arguments.check and run.changes else 0


if __name__ == "__main__":
    sys.exit(main())
