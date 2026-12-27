#!/usr/bin/env python3
"""The models' two texture sets (ADR-552): every textured glTF model under the shared models folders in a full set and a light set.

    python tools/model-textures.py            # writes what is missing or out of date, and says what it wrote
    python tools/model-textures.py --check    # writes nothing; exits 1 when a set is out of date (a model added or changed)
    python tools/model-textures.py --guards-only  # refresh both world paints directly from the UI portraits

The full set is the models where they are, `models/<folder>/<name>.glb`, their pictures at most 1024 px a side: a larger picture is
scaled down in place, a smaller one is kept. The light set is `models/<folder>/256/<name>.glb`, its pictures at most 256 px a side:

- guards keep one mesh with a Paint slot. The UI portrait supplies both world sets with their own import settings;
- nature, scenery and clutter scenes with the tier import script keep their original GLB and both sets of external images;
- a model referencing pictures beside it (`textures/<picture>.png`, as the scenery's and the objects' do) is copied byte for byte, so its
  pictures are found in `256/textures/` (git keeps one copy of the same file), and each picture is written there scaled down;
- a model with its pictures inside the file is written again with them scaled down, everything else (meshes, materials, nodes) as it was;
- a model with no picture over 256 px has no light copy (the game then draws the full one), and a light file no model asks for is removed.

Pictures keep their format and channels. Normal maps are scaled as vectors and made unit length again; a colour picture with alpha is
scaled premultiplied, and one cut out by alpha (glTF `MASK`) keeps the share of its texels over the cut-off, so leaves do not thin out.
New light files inherit full import settings except for guard paint, which has its own settings per tier.
Godot assigns new IDs and paths on import. Running the tool again changes nothing. Needs Python 3.10+ and Pillow.
"""

from __future__ import annotations

import argparse
import csv
import io
import json
import math
import re
import struct
import sys
from pathlib import Path

from PIL import Image
import nature_foliage

FULL = 1024
LIGHT = 256
LIGHT_FOLDER = str(LIGHT)
ROOT = Path(__file__).resolve().parent.parent / "src" / "Godot" / "EternalWars.Godot.Assets" / "models"

GLB_MAGIC = b"glTF"
JSON_CHUNK = 0x4E4F534A
BIN_CHUNK = 0x004E4942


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


def write_glb(document: dict, binary: bytes) -> bytes:
    text = json.dumps(document, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    text += b" " * (-len(text) % 4)
    binary += b"\0" * (-len(binary) % 4)
    chunks = struct.pack("<II", len(text), JSON_CHUNK) + text
    if binary:
        chunks += struct.pack("<II", len(binary), BIN_CHUNK) + binary
    return struct.pack("<4sII", GLB_MAGIC, 2, 12 + len(chunks)) + chunks


def roles(document: dict) -> dict[int, set[str]]:
    """What each image is used as: 'normal', 'cutout' (a MASK material's colour), 'colour' or 'data'."""
    texture_source = [t.get("source") for t in document.get("textures", [])]
    found: dict[int, set[str]] = {}

    def mark(reference: dict | None, role: str) -> None:
        if reference is not None and 0 <= reference.get("index", -1) < len(texture_source):
            source = texture_source[reference["index"]]
            if source is not None:
                found.setdefault(source, set()).add(role)

    for material in document.get("materials", []):
        pbr = material.get("pbrMetallicRoughness", {})
        mode = material.get("alphaMode", "OPAQUE")
        mark(pbr.get("baseColorTexture"), "cutout" if mode == "MASK" else "colour")
        mark(pbr.get("metallicRoughnessTexture"), "data")
        mark(material.get("normalTexture"), "normal")
        mark(material.get("occlusionTexture"), "data")
        mark(material.get("emissiveTexture"), "colour")
    return found


def cutoff(document: dict) -> float:
    values = [m.get("alphaCutoff", 0.5) for m in document.get("materials", []) if m.get("alphaMode") == "MASK"]
    return min(values) if values else 0.5


def target_size(size: tuple[int, int], limit: int) -> tuple[int, int]:
    width, height = size
    longest = max(width, height)
    if longest <= limit:
        return size
    scale = limit / longest
    return max(1, round(width * scale)), max(1, round(height * scale))


def scaled(image: Image.Image, size: tuple[int, int], role: set[str], alpha_cut: float) -> Image.Image:
    """`image` at `size`, scaled as what it is used for."""
    if "normal" in role:
        return scaled_normal(image, size)
    if image.mode in ("RGBA", "LA") and role & {"colour", "cutout"}:
        premultiplied = image.convert("RGBA").convert("RGBa")
        result = premultiplied.resize(size, Image.Resampling.LANCZOS).convert("RGBA")
        if "cutout" in role:
            result.putalpha(kept_coverage(image.getchannel("A"), size, alpha_cut))
        return result.convert(image.mode)
    return image.resize(size, Image.Resampling.LANCZOS)


def scaled_normal(image: Image.Image, size: tuple[int, int]) -> Image.Image:
    """A tangent-space normal map scaled as vectors (an average of unit vectors is shorter), each made unit length again."""
    rgb = image.convert("RGB").resize(size, Image.Resampling.BOX)
    channels = rgb.tobytes()
    out = bytearray(len(channels))
    for i in range(0, len(channels), 3):
        x, y, z = (channels[i + k] / 127.5 - 1 for k in range(3))
        length = math.sqrt(x * x + y * y + z * z)
        if z <= 0 or length == 0:  # no normal (an atlas's unused corner): kept as averaged
            out[i : i + 3] = channels[i : i + 3]
            continue
        for k, c in enumerate((x, y, z)):
            out[i + k] = max(0, min(255, round((c / length + 1) * 127.5)))
    rgb = Image.frombytes("RGB", size, bytes(out))
    if image.mode == "RGBA":
        rgb.putalpha(image.getchannel("A").resize(size, Image.Resampling.BOX))
    return rgb


def kept_coverage(alpha: Image.Image, size: tuple[int, int], cut: float) -> Image.Image:
    """The alpha scaled to `size` and lifted so the same share of texels stays over the cut-off as in the original."""
    threshold = round(cut * 255)
    wanted = sum(alpha.histogram()[threshold:]) / (alpha.width * alpha.height)
    small = alpha.resize(size, Image.Resampling.LANCZOS)
    counts = small.histogram()

    def share(factor: float) -> float:
        return sum(n for a, n in enumerate(counts) if min(255, round(a * factor)) >= threshold) / (small.width * small.height)

    low, high = 0.0, 8.0
    for _ in range(24):
        middle = (low + high) / 2
        if share(middle) < wanted:
            low = middle
        else:
            high = middle
    factor = high if abs(share(high) - wanted) <= abs(share(low) - wanted) else low
    return small.point(lambda a: min(255, round(a * factor)))


def encoded(image: Image.Image, format_name: str) -> bytes:
    out = io.BytesIO()
    if format_name == "JPEG":
        image.convert("RGB").save(out, "JPEG", quality=90, optimize=True)
    else:
        image.save(out, "PNG", optimize=True)
    return out.getvalue()


def resized_bytes(data: bytes, limit: int, role: set[str], alpha_cut: float) -> bytes | None:
    """The picture in `data` at most `limit` px a side, or None when it is that small already."""
    with Image.open(io.BytesIO(data)) as source:
        format_name = source.format or "PNG"
        size = target_size(source.size, limit)
        if size == source.size:
            return None
        source.load()
        return encoded(scaled(source, size, role, alpha_cut), format_name)


class Run:
    def __init__(self, check: bool) -> None:
        self.check = check
        self.root = ROOT
        self.catalog = None
        self.changes: dict[str, None] = {}  # in order, each once (a shared picture is asked for by several models)
        self.wanted_light: set[Path] = set()
        self.shared_light: dict[Path, bytes] = {}
        self.pictures: dict[tuple[Path, int, frozenset[str], float], bytes | None] = {}

    def resized_picture(self, picture: Path, limit: int, role: set[str], cut: float) -> bytes | None:
        """`resized_bytes` of a picture beside the models, worked out once for the pictures several models share."""
        key = (picture, limit, frozenset(role), cut)
        if key not in self.pictures:
            self.pictures[key] = resized_bytes(picture.read_bytes(), limit, role, cut)
        return self.pictures[key]

    def change(self, line: str) -> None:
        self.changes[line] = None

    def put(self, path: Path, data: bytes) -> None:
        self.wanted_light.add(path)
        if path.exists() and path.read_bytes() == data:
            return
        self.change(f"write  {path.relative_to(self.root)}")
        if not self.check:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)

    def import_file(self, source: Path, target: Path) -> None:
        """A `.import` for `target` with `source`'s importer and settings, when `target` has none yet."""
        self.wanted_light.add(target.with_name(target.name + ".import"))
        own, theirs = target.with_name(target.name + ".import"), source.with_name(source.name + ".import")
        if own.exists() or not theirs.exists():
            return
        lines = theirs.read_text(encoding="utf-8").splitlines()
        head = [line for line in lines if line.startswith(("importer=", "type="))]
        params = lines[lines.index("[params]") :] if "[params]" in lines else []
        self.change(f"write  {own.relative_to(self.root)}")
        if not self.check:
            own.write_text("\n".join(["[remap]", "", *head, "", *params]) + "\n", encoding="utf-8", newline="\n")

    def guard_import(self, paint: Path, full: bool) -> None:
        """Only seed missing world sidecars. Keep Godot's UIDs, paths and other settings."""
        sidecar = paint.with_suffix(".png.import")
        settings = ["compress/mode=2" if full else "compress/mode=0",
                    "compress/high_quality=true" if full else "compress/high_quality=false",
                    "mipmaps/generate=true"]
        if sidecar.exists():
            lines = sidecar.read_text(encoding="utf-8").splitlines()
            if not all(setting in lines for setting in settings):
                raise ValueError(f"{sidecar}: expected {', '.join(settings)}")
            self.wanted_light.add(sidecar)
            return
        lines = ["[remap]", "", 'importer="texture"', 'type="CompressedTexture2D"', "", "[params]", *settings]
        self.put(sidecar, ("\n".join(lines) + "\n").encode())

    def guard_paint(self, creature: str) -> None:
        """Derive both outputs from one painting, even when checking stale or absent full paint."""
        if not re.fullmatch(r"[a-z0-9.-]+", creature):
            raise ValueError(f"Invalid creature ID {creature!r}")
        directory = self.root / "creatures"
        portrait = self.root.parent / "textures/ui/creatures" / f"icon_creature_{creature}.png"
        data = portrait.read_bytes()
        with Image.open(io.BytesIO(data)) as image:
            if image.format != "PNG" or image.mode != "RGBA" or image.size != (512, 512):
                raise ValueError(f"{portrait}: expected a 512 × 512 RGBA portrait")
            light = encoded(scaled(image, (LIGHT, LIGHT), {"colour"}, 0.5), "PNG")
        for folder, pixels in ((directory, data), (directory / LIGHT_FOLDER, light)):
            paint = folder / "textures" / portrait.name
            self.guard_import(paint, folder == directory)
            self.put(paint, pixels)

    def guard_paints(self) -> None:
        # The UI also contains portraits without a corresponding creature.
        with (self.root.parents[2] / "Core/data/creatures.csv").open(encoding="utf-8-sig", newline="") as source:
            for row in csv.DictReader(source):
                self.guard_paint(row["id"])

    def model(self, path: Path) -> None:
        data = path.read_bytes()
        document, binary = read_glb(data)
        if path.parent.name == "creatures" and path.stem.startswith("guard_"):
            if document.get("images") or document.get("textures"):
                raise ValueError(f"{path.name}: guard paint must be bound by the view")
            return
        if any(m.get("name", "").startswith("ew_") for m in document.get("materials", [])):
            import material_library as library
            if self.catalog is None:
                self.catalog = library.Catalog()
            if path.parent.name != "nature" or path.stem not in self.catalog.meshes:
                raise ValueError(f"Undeclared converted mesh {path}")
        images = document.get("images", [])
        shared = self.shares_geometry(path)
        if shared and (not images or any("uri" not in image for image in images)):
            raise ValueError(f"{path.name}: shared nature geometry requires external textures")
        if not images:
            return
        used = roles(document)
        cut = cutoff(document)

        # The full set: pictures over FULL scaled down where they are.
        external, embedded_full = {}, {}
        for index, image in enumerate(images):
            role = used.get(index, {"colour"})
            if "uri" in image:
                if image["uri"].startswith("data:"):
                    raise ValueError(f"{path.name}: data URIs are not handled; keep pictures beside the model or inside it")
                picture = path.parent / image["uri"].replace("%20", " ")
                external[index] = picture
                smaller = self.resized_picture(picture, FULL, role, cut)
                if smaller is not None:
                    self.put_full(picture, smaller)
            else:
                view = document["bufferViews"][image["bufferView"]]
                start = view.get("byteOffset", 0)
                smaller = resized_bytes(binary[start : start + view["byteLength"]], FULL, role, cut)
                if smaller is not None:
                    embedded_full[index] = smaller
        if embedded_full:
            document, binary = replaced_images(document, binary, embedded_full)
            data = write_glb(document, binary)
            self.put_full(path, data)

        # A tier import resolves every slot in the selected folder, including small maps.
        light = path.parent / LIGHT_FOLDER / path.name
        light_pictures: dict[Path, bytes] = {}
        embedded_light = {}
        for index, image in enumerate(images):
            role = used.get(index, {"colour"})
            if index in external:
                source = external[index]
                smaller = self.resized_picture(source, LIGHT, role, cut)
                if smaller is not None:
                    light_pictures[source] = smaller
            else:
                view = document["bufferViews"][image["bufferView"]]
                start = view.get("byteOffset", 0)
                smaller = resized_bytes(binary[start : start + view["byteLength"]], LIGHT, role, cut)
                if smaller is not None:
                    embedded_light[index] = smaller
        if not shared and not light_pictures and not embedded_light:
            return
        for source in external.values():
            target = light.parent / source.relative_to(path.parent)
            data_light = light_pictures.get(source) or source.read_bytes()
            if shared and path.parent.name == "nature":
                if source.name != nature_foliage.full_name(source.name):
                    raise ValueError(f"{path.name}: retired full map {source.name}")
                target = target.with_name(nature_foliage.light_name(path.stem, source.name))
                # Willow and birch normals differ at source resolution. Refuse a future
                # change that would write two different downscales to their shared path.
                if target.name in nature_foliage.LIGHT.values() and self.shared_light.setdefault(target, data_light) != data_light:
                    raise ValueError(f"{path.name}: incompatible light maps for {target.name}")
            self.put(target, data_light)
            self.import_file(source, target)
        if shared:
            return
        if embedded_light:
            light_document, light_binary = replaced_images(document, binary, embedded_light)
            self.put(light, write_glb(light_document, light_binary))
        else:
            self.put(light, data)  # the full file's bytes: its pictures are found beside it, in the light folder
        self.import_file(path, light)

    @staticmethod
    def shares_geometry(path: Path) -> bool:
        sidecar = path.with_suffix(".glb.import")
        return sidecar.exists() and 'import_script/path="res://shared/models/nature_tiers.gd"' in sidecar.read_text(encoding="utf-8").splitlines()

    def finishes(self, folder: Path, catalog=None) -> None:
        """Register all finish dependencies before light cleanup, including variant-only maps."""
        import material_library as library

        catalog = catalog or self.catalog or library.Catalog()
        root = folder.parent
        for name in sorted(catalog.meshes):
            document, binary = read_glb((folder / (name + ".glb")).read_bytes())
            library.validate(document, binary, catalog.bindings[name], True)
            if (folder / LIGHT_FOLDER / (name + ".glb")).exists():
                raise ValueError(f"{name}: converted trees must use a single GLB")
        for tier in ("", LIGHT_FOLDER + "/"):
            directory = root / "materials" / tier / "finishes"
            unknown = {f.stem for f in directory.glob("*.tres")} - catalog.finishes.keys()
            if unknown:
                raise ValueError(f"Undeclared finishes: {sorted(unknown)}")
            for name, row in catalog.finishes.items():
                path = library.finish_file(root, tier, name)
                text = library.resource(tier, row)
                if not path.exists() or path.read_text(encoding="utf-8") != text:
                    self.put(path, text.encode("utf-8"))
        for filename in sorted(catalog.maps):
            source = folder / "textures" / filename
            target = folder / LIGHT_FOLDER / "textures" / filename
            channel = source.stem.rsplit("_", 1)[1]
            role = {"normal": "normal", "orm": "data", "albedo": "colour"}[channel]
            if filename in catalog.cutouts:
                role = "cutout"
            for image in (source, target):
                sidecar = Path(str(image) + ".import")
                if image == target and not sidecar.exists():
                    continue
                params = sidecar.read_text(encoding="utf-8").splitlines()
                if f"compress/normal_map={int(role == 'normal')}" not in params or "mipmaps/generate=true" not in params:
                    raise ValueError(f"Wrong normal or mipmap settings on {image}")
            with Image.open(source) as image:
                if max(image.size) > FULL:
                    raise ValueError(f"Oversize finish map {source}")
            self.put(target, self.resized_picture(source, LIGHT, {role}, 0.39 if role == "cutout" else 0.5) or source.read_bytes())
            self.import_file(source, target)

    def rock_materials(self, folder: Path) -> None:
        """Include alternate colour and relief maps bound by TerrainArt and ScreeArt."""
        patterns = ["scenery_rock_*.png", "*_albedo.png", "outcrop_*.png", "adit_*.png",
                    "spring_fire*.png", "terrace_*.png", "wave_*.png", "wall_*.png"] if folder.name == "scenery" else [
            "obstacle_salt_ridge_badlands_*.png", "obstacle_lichen_crown_tundra_*.png",
            "obstacle_moss_matriarch_*.png", "clutter_ochre_gravel_sand_*.png",
            "obstacle_river_shingle_rock_*.png", "obstacle_obsidian_scree_rock_*.png",
            "obstacle_sandstone_steps_rock_albedo.png"]  # LandscapeRemnants uses the light albedo.
        for source in sorted({p for pattern in patterns for p in (folder / "textures").glob(pattern)}):
            # TerrainArt swaps albedos at runtime, so the GLB only references the first finish.
            if folder.name == "scenery" and not source.name.startswith("scenery_rock_"):
                with Image.open(source) as image:
                    if max(image.size) <= LIGHT:
                        continue
            target = folder / LIGHT_FOLDER / "textures" / source.name
            if target in self.wanted_light:
                continue
            channel = source.stem.rsplit("_", 1)[1]
            role = {"normal": "normal", "orm": "data"}.get(channel, "colour")
            if source.name == "obstacle_moss_matriarch_foliage_albedo.png":
                # ScreeArt swaps only the albedo on bald cypress. Match its cutout coverage.
                model, _ = read_glb((folder / "obstacle_bald_cypress.glb").read_bytes())
                self.put(target, self.resized_picture(source, LIGHT, {"cutout"}, cutoff(model)) or source.read_bytes())
                self.import_file(source, target)
                continue
            if source.name.startswith("tree_"):
                self.put(target, self.resized_picture(source, LIGHT, {"cutout"}, 0.39) or source.read_bytes())
                self.import_file(source, target)
                continue
            full = self.resized_picture(source, FULL, {role}, 0.5)
            if full is not None:
                self.put_full(source, full)
            self.put(target, self.resized_picture(source, LIGHT, {role}, 0.5) or source.read_bytes())
            self.import_file(source, target)

    def put_full(self, path: Path, data: bytes) -> None:
        if path.read_bytes() == data:
            return
        self.change(f"scale  {path.relative_to(self.root)} (over {FULL} px)")
        if not self.check:
            path.write_bytes(data)

    def remove_stale(self, folder: Path) -> None:
        light = folder / LIGHT_FOLDER
        if not light.is_dir():
            return
        for file in sorted(light.rglob("*"), reverse=True):
            if file.is_file() and file not in self.wanted_light:
                self.change(f"remove {file.relative_to(self.root)}")
                if not self.check:
                    file.unlink()
            elif file.is_dir() and not self.check and not any(file.iterdir()):
                file.rmdir()
        if not self.check and light.is_dir() and not any(light.iterdir()):
            light.rmdir()


def replaced_images(document: dict, binary: bytes, pictures: dict[int, bytes]) -> tuple[dict, bytes]:
    """The document and its binary with the pictures of `pictures` (by image index) in place of those inside it; other views kept as they were."""
    document = json.loads(json.dumps(document))
    replaced_views = {document["images"][index]["bufferView"]: data for index, data in pictures.items()}
    out = bytearray()
    for number, view in enumerate(document["bufferViews"]):
        if view.get("buffer", 0) != 0:
            continue
        start = view.get("byteOffset", 0)
        chunk = replaced_views.get(number, binary[start : start + view["byteLength"]])
        out += b"\0" * (-len(out) % 4)
        view["byteOffset"] = len(out)
        view["byteLength"] = len(chunk)
        out += chunk
    if document.get("buffers"):
        document["buffers"][0]["byteLength"] = len(out)
    return document, bytes(out)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("--check", action="store_true", help="write nothing; exit 1 when a set is out of date")
    parser.add_argument("--guards-only", action="store_true", help="only process creature portraits and world paint")
    arguments = parser.parse_args()
    run = Run(arguments.check)
    run.guard_paints()
    folders = [] if arguments.guards_only else sorted({p.parent for p in ROOT.rglob("*.glb") if p.parent.name != LIGHT_FOLDER})
    for folder in folders:
        for model in sorted(folder.glob("*.glb")):
            run.model(model)
        if folder.name == "nature":
            run.finishes(folder)
        if folder.name in ("scenery", "nature", "clutter"):
            run.rock_materials(folder)
        run.remove_stale(folder)
    for line in run.changes:
        print(line)
    if arguments.check:
        print(f"{len(run.changes)} change(s) needed" if run.changes else "the texture sets are up to date")
        return 1 if run.changes else 0
    print(f"{len(run.changes)} file(s) changed" if run.changes else "nothing to change")
    return 0


if __name__ == "__main__":
    sys.exit(main())
