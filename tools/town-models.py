"""Build the town-screen plots. Pass the models/towns output directory and optionally --town."""
import argparse
import csv
import importlib
from pathlib import Path
import re

import numpy as np

import object_finishes
import site_art as art


WORKSHOP = importlib.import_module("site-models")
LAYOUTS = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/scenes/towns"
DATA = Path(__file__).resolve().parents[1] / "src/Core/data"
QUARTERS = {"haven": "dawn", "academy": "dawn", "necropolis": "ashen", "dungeon": "ashen",
            "stronghold": "fire", "inferno": "fire", "sylvan": "forest", "swamp-bestiary": "forest"}


def export(folder, name):
    p, ns, colors, slots, uv = WORKSHOP.surfaces()
    if not np.isfinite(p).all() or not 0 < len(p) <= 20000:
        raise ValueError(f"{folder.name}/{name}: check geometry ({len(p)} triangles)")
    # Town metres. Leave a dark tide line on foundations, run grain up the posts.
    x, y, z = np.moveaxis(p, 2, 0)
    dark = np.clip(1 - y + .24*np.sin(3*x + 5*z), 0, 1)
    colors *= (1.08 - .32*dark + .055*np.sin(x*5 + z*7)*np.cos(y*2))[..., None]
    wood = np.isin(slots, ("Timber", "Bark"))
    slots[wood] = "Timber"
    slots[np.isin(slots, ("Leaf", "Earth", "Fungus"))] = "Weathered"
    uv *= .22
    uv[wood, :, 0] = (x + z)[wood] * .33
    uv[wood, :, 1] = -y[wood] * .18

    # Keep warm windows separate from cool magic in the same tower.
    materials = {}
    glow = slots == "Glow"
    warm = colors[:, 0, 0] > colors[:, 0, 2]
    for slot, mask in (("Ember", glow & warm), ("Glow", glow & ~warm)):
        if mask.any():
            slots[mask] = slot
            emission = np.clip(colors[mask].mean(axis=(0, 1)), 0, 1)
            materials[slot] = dict(name=slot, emissiveFactor=emission.tolist(),
                                   pbrMetallicRoughness=dict(metallicFactor=0, roughnessFactor=.35))
    # Keep vertex paint and PBR factors in external viewers. In Godot, bind the shared
    # materials directly instead of reimporting the quarry textures for each town.
    bindings = {}
    for slot in object_finishes.SLOTS:
        if slot not in slots:
            continue
        pbr = object_finishes.material("site", slot)["pbrMetallicRoughness"]
        materials[slot] = dict(name=slot, pbrMetallicRoughness={k: v for k, v in pbr.items() if k.endswith("Factor")})
        path = f"{object_finishes.ROOT}/finishes/site_{slot.lower()}.tres"
        bindings[slot] = {"use_external/enabled": True, "use_external/path": path,
                          "use_external/fallback_path": path}
    WORKSHOP.write_model(folder, name, p, ns, colors, slots, uv,
                         generator="Eternal Wars town-models", materials=materials)
    settings = folder / (name + ".glb.import")
    if settings.exists():
        old = settings.read_text(encoding="utf-8")
        new = object_finishes.sidecar(old, bindings)
        if old != new:
            settings.write_text(new, encoding="utf-8", newline="\n")


def catalogue(town):
    """Resolve faction overrides, including level-zero removals, then expand dwelling tiers."""
    shared, local = {}, {}
    with (DATA / "buildings.csv").open(encoding="utf-8-sig", newline="") as src:
        for row in csv.DictReader(src):
            if row["town"] in ("", town):
                group = local if row["town"] else shared
                group.setdefault(row["id"], set()).add(int(row["level"]))
    levels = {plot: lv for plot, lv in (shared | local).items() if 0 not in lv}
    plots = {plot: lv for plot, lv in levels.items() if not plot.startswith("dwelling-")}
    with (DATA / "creatures.csv").open(encoding="utf-8-sig", newline="") as src:
        creatures = [c for c in csv.DictReader(src) if c["town"] == town]
    upgrades = {c["upgrade"] for c in creatures}
    for c in creatures:
        if c["id"] not in upgrades:
            plots["dwelling-" + c["id"]] = levels["dwelling-" + c["tier"]] if c["upgrade"] else {1}
    scene = (LAYOUTS / (town + ".tscn")).read_text(encoding="utf-8")
    markers = set(re.findall(r'name="plot_([^"]+)" type="Marker3D"', scene))
    expected = {plot.replace(".", "_") for plot in plots}
    if markers != expected:
        raise ValueError(f"{town}: layout and catalogue disagree on {sorted(markers ^ expected)}")
    return plots


def draw(town, plot, level):
    # Keep the seed stable so an upgrade preserves the underlying masonry and fittings.
    art.reset(town + "/" + plot)
    if plot in ("mage-guild", "war-lodge", "stables", "hall-of-records", "shell-wall", "undead-transformer"):
        import town_wonders
        town_wonders.draw(town, plot, level)
    elif plot in ("marketplace", "tavern", "blacksmith", "caravan"):
        import town_trades
        town_trades.draw(town, plot, level)
    elif plot.startswith(("school-", "growth-")):
        import town_schools
        town_schools.draw(town, plot, level)
    elif plot == "fort" and level == 1:
        import town_forts
        town_forts.build(town)
    elif plot in ("fort", "grail"):
        import town_citadels
        town_citadels.draw(town, plot, level)
    elif plot.startswith("dwelling-") or (plot == "town-hall" and level > 1):
        importlib.import_module(f"town_{QUARTERS[town]}_quarters").draw(town, plot, level)
    else:
        module = importlib.import_module("town_" + town.removeprefix("swamp-"))
        module.BUILDINGS[plot]()


def build(root, town, selected=None):
    plots = catalogue(town)
    folder = root / town
    folder.mkdir(parents=True, exist_ok=True)
    print(town)
    for plot in selected or plots:
        for level in sorted(plots[plot]):
            draw(town, plot, level)
            export(folder, f"{plot}_{level}")


if __name__ == "__main__":
    towns = sorted(scene.stem for scene in LAYOUTS.glob("*.tscn"))
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--town", choices=towns, action="append")
    parser.add_argument("--plot", action="append", help="Only generate this plot and its upgrades")
    args = parser.parse_args()
    for faction in args.town or towns:
        build(args.folder, faction, args.plot)
