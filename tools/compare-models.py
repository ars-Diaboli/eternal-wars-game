#!/usr/bin/env python3
"""Each simplified model rendered beside its original, for checking by eye (ADR-563, ADR-565): the triangle goals are soft, and a model
whose shape suffers keeps its triangles.

    python tools/simplify-models.py --keep .compare/originals           # simplify, keeping the originals
    python tools/compare-models.py --godot <Godot .NET console exe>     # renders every kept original beside its model
    python tools/compare-models.py --godot <exe> obstacle_rust_window   # only these (file names without .glb)

Works in `.compare/` (git ignores it): `viewer/` is a copy of `tools/model-compare/` (a bare Godot project and its `compare.gd`) with
each model, its original as `<name>__orig.glb` and the pictures they use; `shots/<name>.jpg` shows the original on the left and the model
on the right, framed close up, where play-distance smoke shots hide the losses; `sheets/sheetNN.jpg` puts eight shots to a page with
their triangle counts (needs Pillow). Opens a Godot window while it renders. Known casualties of a looser limit: thin grass blades,
leaf cards, cactus spines, roof tufts, seed heads. Needs Python 3.10+.
"""

from __future__ import annotations

import argparse
import importlib.util
import os
import shutil
import subprocess
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
MODELS = REPO / "src" / "Godot" / "EternalWars.Godot.Assets" / "models"
TEMPLATE = REPO / "tools" / "model-compare"


def simplifier():
    """tools/simplify-models.py, for reading a GLB and counting its triangles."""
    spec = importlib.util.spec_from_file_location("simplify_models", REPO / "tools" / "simplify-models.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def triangles(tool, path: Path) -> int:
    document, _ = tool.read_glb(path.read_bytes())
    return tool.counts(document)[0]


def sheets(shots: Path, out: Path, pairs: list[tuple[str, int, int]]) -> int:
    try:
        from PIL import Image, ImageDraw
    except ImportError:
        print("Pillow is missing: no sheets (pip install Pillow); the shots are in", shots, file=sys.stderr)
        return 0
    out.mkdir(parents=True, exist_ok=True)
    for old in out.glob("sheet*.jpg"):
        old.unlink()
    count = 0
    for start in range(0, len(pairs), 8):
        sheet = Image.new("RGB", (1600, 1200), (40, 40, 40))
        draw = ImageDraw.Draw(sheet)
        for k, (name, before, after) in enumerate(pairs[start : start + 8]):
            shot = Image.open(shots / f"{name}.jpg").crop((0, 100, 1600, 800)).resize((800, 350))
            x, y = (k % 2) * 800, (k // 2) * 300
            sheet.paste(shot.crop((0, 25, 800, 325)), (x, y))
            draw.text((x + 6, y + 4), f"{name}  {before:,} -> {after:,}", fill=(255, 255, 0))
            draw.line([(x + 400, y + 20), (x + 400, y + 300)], fill=(90, 90, 90))
        sheet.save(out / f"sheet{start // 8:02}.jpg", quality=88)
        count += 1
    return count


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("--godot", type=Path, default=os.environ.get("GODOT"), required="GODOT" not in os.environ,
                        help="the Godot .NET console executable; default the GODOT variable")
    parser.add_argument("--originals", type=Path, default=REPO / ".compare" / "originals",
                        help="the originals, as simplify-models.py --keep wrote them (<folder>/<name>.glb); default .compare/originals")
    parser.add_argument("--out", type=Path, default=REPO / ".compare", help="the work folder (default .compare)")
    parser.add_argument("models", nargs="*", help="only these models (file names without .glb)")
    arguments = parser.parse_args()

    originals = sorted(arguments.originals.glob("*/*.glb"))
    if arguments.models:
        originals = [o for o in originals if o.stem in arguments.models]
    if not originals:
        print(f"no originals in {arguments.originals}", file=sys.stderr)
        return 1

    viewer, shots = arguments.out / "viewer", arguments.out / "shots"
    shutil.rmtree(viewer / "models", ignore_errors=True)
    viewer.mkdir(parents=True, exist_ok=True)
    for name in ("project.godot", "compare.gd"):
        shutil.copyfile(TEMPLATE / name, viewer / name)
    shutil.rmtree(shots, ignore_errors=True)
    shots.mkdir(parents=True)

    tool = simplifier()
    listed, pairs = [], []
    for original in originals:
        folder = original.parent.name
        model = MODELS / folder / original.name
        if not model.exists():
            print(f"skip   {folder}/{original.name}: no such model now", file=sys.stderr)
            continue
        target = viewer / "models" / folder
        (target / "textures").mkdir(parents=True, exist_ok=True)
        shutil.copyfile(model, target / original.name)
        shutil.copyfile(original, target / f"{original.stem}__orig.glb")
        document, _ = tool.read_glb(model.read_bytes())
        for image in document.get("images", []):
            uri = image.get("uri")
            if uri and not (target / uri).exists():
                shutil.copyfile(MODELS / folder / uri, target / uri)
        listed.append(f"{folder}/{original.name}")
        pairs.append((original.stem, triangles(tool, original), triangles(tool, model)))
    (arguments.out / "list.txt").write_text("\n".join(listed) + "\n", encoding="utf-8")

    godot = str(arguments.godot)
    subprocess.run([godot, "--headless", "--path", str(viewer), "--import"], stdin=subprocess.DEVNULL,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=False)
    subprocess.run([godot, "--audio-driver", "Dummy", "--path", str(viewer), "--resolution", "1600x800", "-s", "compare.gd", "--",
                    str(shots.resolve()), str((arguments.out / "list.txt").resolve())],
                   stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=False)
    made = {p.stem for p in shots.glob("*.jpg")}
    missing = [name for name, _, _ in pairs if name not in made]
    count = sheets(shots, arguments.out / "sheets", [p for p in pairs if p[0] in made])
    print(f"{len(made)} shot(s) in {shots}, {count} sheet(s) in {arguments.out / 'sheets'}")
    if missing:
        print("not rendered: " + ", ".join(missing), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
