#!/usr/bin/env python3
"""The nature catalog's rows for newly taken-in models (ADR-554, ADR-565): each obstacle's footprint worked out from its pack's outline,
and its rows appended to `src/Core/data/scenery-models.csv` and `scenery.csv`.

    python tools/scenery-rows.py <spec.csv>              # appends the spec's rows to both catalog files
    python tools/scenery-rows.py <spec.csv> --check      # writes nothing; prints the rows it would add
    python tools/scenery-rows.py --footprints <pack> [--scale 0.2]   # each model of a pack and its footprint at that scale

The spec is a CSV with the header `model,kind,name,terrains,facing,scale,seat,dresses,footprint`, one line a model, under this project's
names (`tools/nature-models.py` gives them):
- an obstacle: its `kind` (scrub, outcrop, butte…; the row id is `scenery.<kind>.<name with dashes>`), its `name` as the editor shows it,
  two `terrains` or more (`wasteland; sand`), `facing` (`front` or empty), its `scale` (as its pack's size calls for: about 0.32 for
  pieces of 2–5 m, 0.2 for 8–14 m) and `seat` (`waterline` or empty); its `footprint` is left empty to be worked out from the outline, or
  given (`BB/B.`) to override it;
- a clutter piece: `kind` `clutter`, what it `dresses` (`tuft`, `flower`, `pebbles`, `litter`, `reed`…, `; ` between two) and its
  `terrains`; the rest empty.

A footprint is the cells the model's outline covers two fifths of at least, at the drawn size (the scale times
`SceneryModels.LargeGrowth`, 1.18), on a grid of the outline's width and depth centred on the model's origin; an outline
under two fifths of every cell blocks its whole rectangle. The outline is the pack's suggested blocked outline (`blocked_xz_m` in
`grid_footprints.json`), else its collision outline (`polygon_xz_m`), else its visual bounds (`bounds_xz_m`), as kept in
`tools/model-packs/<pack>/` by the intake. The tool refuses a model already in the catalog, one with no GLB, a row id already used and
an obstacle or clutter piece with fewer than two grounds. Needs Python 3.10+.
"""

from __future__ import annotations

import argparse
import csv
import importlib.util
import json
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
DATA = REPO / "src" / "Core" / "data"
CATALOG = DATA / "scenery-models.csv"
SCENERY = DATA / "scenery.csv"
MODELS = REPO / "src" / "Godot" / "EternalWars.Godot.Assets" / "models"
PACK_DATA = REPO / "tools" / "model-packs"
GROWTH = 1.18  # SceneryModels.LargeGrowth
SPEC_HEADER = ["model", "kind", "name", "terrains", "facing", "scale", "seat", "dresses", "footprint"]


def intake():
    """tools/nature-models.py, for its pack table and its names."""
    spec = importlib.util.spec_from_file_location("nature_models", REPO / "tools" / "nature-models.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def outlines() -> dict[str, tuple[str, list[list[float]]]]:
    """Each model's outline under this project's name: (its pack, the outline's points in metres)."""
    names = intake()
    found: dict[str, tuple[str, list[list[float]]]] = {}
    for folder in sorted(p for p in PACK_DATA.iterdir() if p.is_dir()):
        if folder.name not in names.PACKS:
            continue
        for file in ("grid_footprints.json", "collision_footprints.json"):
            if not (folder / file).exists():
                continue
            for source, entry in json.loads((folder / file).read_text(encoding="utf-8")).items():
                points = entry.get("blocked_xz_m") or entry.get("polygon_xz_m") or entry.get("bounds_xz_m")
                if points:
                    found.setdefault(names.target_name(folder.name, source), (folder.name, points))
    return found


def inside(polygon: list[list[float]], x: float, z: float) -> bool:
    hit = False
    for (x1, z1), (x2, z2) in zip(polygon, polygon[1:] + polygon[:1]):
        if (z1 > z) != (z2 > z) and x < (x2 - x1) * (z - z1) / (z2 - z1) + x1:
            hit = not hit
    return hit


def footprint(polygon: list[list[float]], scale: float) -> str:
    """The cells the outline covers two fifths of at least, at the drawn size (see the module's notes)."""
    d = scale * GROWTH
    xs, zs = [p[0] for p in polygon], [p[1] for p in polygon]
    w, h = max(1, round((max(xs) - min(xs)) * d)), max(1, round((max(zs) - min(zs)) * d))
    grid = []
    for j in range(h):
        row = ""
        for i in range(w):
            covered = 0
            for a in range(5):
                for b in range(5):
                    x = (i - (w - 1) / 2 + (a - 2) / 5) / d
                    z = (j - (h - 1) / 2 + (b - 2) / 5) / d
                    covered += inside(polygon, x, z)
            row += "B" if covered >= 10 else "."
        grid.append(row)
    if "B" not in "".join(grid):
        grid = ["B" * w] * h
    return "/".join(grid)


def row_id(kind: str, model: str) -> str:
    return f"scenery.{kind}.{model.split('_', 1)[1].replace('_', '-')}"


def append(path: Path, lines: list[str]) -> None:
    """Adds lines at the end of a catalog file, keeping its line endings."""
    raw = path.read_bytes().decode("utf-8")
    newline = "\r\n" if "\r\n" in raw else "\n"
    if not raw.endswith(newline):
        raw += newline
    path.write_bytes((raw + newline.join(lines) + newline).encode("utf-8"))


def show(pack: str, scale: float) -> int:
    found = {name: points for name, (owner, points) in outlines().items() if owner == pack}
    if not found:
        print(f"no outlines for {pack} in {PACK_DATA.relative_to(REPO)}", file=sys.stderr)
        return 1
    for name, points in sorted(found.items()):
        cells = footprint(points, scale)
        print(f"{name:40} {cells:20} {cells.count('B')} cell(s)")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("spec", nargs="?", type=Path, help="the spec CSV (see the module's notes)")
    parser.add_argument("--check", action="store_true", help="write nothing; print the rows")
    parser.add_argument("--footprints", metavar="PACK", help="print a pack's footprints instead (its folder in tools/model-packs)")
    parser.add_argument("--scale", type=float, default=0.32, help="the scale --footprints draws at (default 0.32)")
    arguments = parser.parse_args()
    if arguments.footprints:
        return show(arguments.footprints, arguments.scale)
    if arguments.spec is None:
        parser.error("give a spec, or --footprints")

    with CATALOG.open(encoding="utf-8") as file:
        models = {row["model"] for row in csv.DictReader(file)}
    with SCENERY.open(encoding="utf-8") as file:
        ids = {row["id"] for row in csv.DictReader(file)}
    with arguments.spec.open(encoding="utf-8") as file:
        reader = csv.DictReader(file)
        if reader.fieldnames != SPEC_HEADER:
            parser.error(f"the spec's header must be {','.join(SPEC_HEADER)}")
        spec = list(reader)

    known = outlines()
    model_lines, scenery_lines, problems = [], [], []
    for entry in spec:
        model, kind = entry["model"], entry["kind"]
        terrains = [t.strip() for t in entry["terrains"].split(";") if t.strip()]
        folder = "clutter" if kind == "clutter" else "nature"
        if model in models:
            problems.append(f"{model}: already in the catalog")
        if not (MODELS / folder / f"{model}.glb").exists():
            problems.append(f"{model}: no models/{folder}/{model}.glb")
        if len(terrains) < 2:
            problems.append(f"{model}: lists {len(terrains)} ground(s), two or more wanted")
        if kind == "clutter":
            model_lines.append(f"{model},clutter,,{entry['dresses']},{'; '.join(terrains)},,10,,,")
            continue
        rid = row_id(kind, model)
        if rid in ids:
            problems.append(f"{model}: row {rid} exists")
        cells = entry["footprint"]
        if not cells:
            if model not in known:
                problems.append(f"{model}: no outline in {PACK_DATA.relative_to(REPO)}; give its footprint")
                continue
            cells = footprint(known[model][1], float(entry["scale"]))
        model_lines.append(f"{model},obstacle,{rid},,,{entry['facing']},10,{entry['scale']},{entry['seat']},")
        scenery_lines.append(f"{rid},{entry['name']},{cells},{'; '.join(terrains)},,")
        ids.add(rid)
        models.add(model)

    for line in model_lines:
        print(f"model  {line}")
    for line in scenery_lines:
        print(f"row    {line}")
    if problems:
        for problem in problems:
            print(f"error  {problem}", file=sys.stderr)
        return 1
    if not arguments.check:
        append(CATALOG, model_lines)
        if scenery_lines:
            append(SCENERY, scenery_lines)
    print(f"{len(model_lines)} model(s), {len(scenery_lines)} row(s){' (check: nothing written)' if arguments.check else ''}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
