"""Build the town-screen plots. Pass the models/towns output directory and optionally --town."""
import argparse
import csv
import importlib
from pathlib import Path
import re

import numpy as np

import object_finishes
import site_art as art
from town_lights import map_sources


WORKSHOP = importlib.import_module("site-models")
LAYOUTS = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/scenes/towns"
DATA = Path(__file__).resolve().parents[1] / "src/Core/data"
QUARTERS = {"haven": "dawn", "academy": "dawn", "necropolis": "ashen", "dungeon": "ashen",
            "stronghold": "fire", "inferno": "fire", "sylvan": "forest", "swamp-bestiary": "forest"}


def reflected_light(p, ns, colors, slots, solid):
    """Bake the falloff of firelight and stained glass onto adjacent non-emissive surfaces."""
    lit = np.isin(slots, ("Glow", "Flame", "Crystal"))
    if not lit.any() or not solid.any():
        return
    # Pool the panes of each window. Weight by emitting area so tessellation adds no light.
    panes = p[lit]
    centres = panes.mean(axis=1)
    area = np.linalg.norm(np.cross(panes[:, 1]-panes[:, 0], panes[:, 2]-panes[:, 0]), axis=1)*.5
    rgb = colors[lit].mean(axis=1)
    cells, cell = np.unique(np.floor(centres / 1.5), axis=0, return_inverse=True)
    energy = np.zeros((len(cells), 7))
    np.add.at(energy, cell.ravel(), np.column_stack((centres, rgb, np.ones(len(area))))*area[:, None])
    points = p[solid].reshape(-1, 3)
    normals = ns[solid].repeat(3, axis=0)
    bounce = np.zeros_like(points)
    for source in energy[np.argsort(-energy[:, 6])[:16]]:
        intensity = source[6]
        centre, light = np.split(source[:6]/intensity, 2)
        delta = centre-points
        d2 = np.einsum("ij,ij->i", delta, delta)
        cosine = np.einsum("ij,ij->i", normals, delta)/np.sqrt(.1+d2)
        strength = min(1., intensity*3)*np.maximum(0, .36+cosine)/(1+2.2*d2)
        # Preserve the source tint on jambs and roof soffits, even in shadow.
        bounce += strength[:, None]*np.clip(light, 0, 1)**1.55
    spill = 1 - np.exp(-.84*bounce.reshape(-1, 3, 3))
    colors[solid] += spill*(.21+.34*colors[solid])


def finish(town, p, ns, colors, slots, uv):
    """Weather the same materials differently on a wet pier, a glacier and an ash field."""
    x, y, z = np.moveaxis(p, 2, 0)
    rain = .5 + .28*np.sin(7*x + 4*z + .28*y) + .22*np.cos(9*z - 3*x + .45*y)
    tide = np.clip(1.05 - y*.86 + .58*(rain-.5), 0, 1)
    masonry = np.isin(slots, ("Weathered", "Earth"))
    wood = np.isin(slots, ("Timber", "Bark"))
    solid = masonry | wood
    up = np.clip(ns[:, 1, None], 0, 1)
    tone = 1.03 + .10*up - .34*tide + .12*(rain-.5)*(1-up)
    colors[solid] *= tone[solid, :, None]
    # Exposed stone dries pale. Timber stays dark at the sill, particularly in wet forests.
    damp = np.clip(.62 - .24*y + .21*rain, 0, 1)
    colors[wood] *= (1-.32*damp[wood, :, None])
    reflected_light(p, ns, colors, slots, solid)
    if town == "academy":
        # Leave vertical faces, glazing and the steep pitches free of snow.
        frost = np.clip((up-.68)*2.5, 0, .72) * (.55 + .45*rain)
        colors[masonry] += frost[masonry, :, None] * ([.82, .88, .94] - colors[masonry])
    else:
        stain = {"sylvan": (-.23, .05, -.24), "swamp-bestiary": (-.24, .08, -.25),
                 "inferno": (.04, -.19, -.22), "stronghold": (.12, -.04, -.19),
                 "necropolis": (-.08, -.04, .02)}.get(town, (-.1, .015, -.14))
        colors[solid] *= 1 + (tide*rain)[solid, :, None] * stain

    slots[wood] = "Timber"
    slots[np.isin(slots, ("Leaf", "Earth", "Fungus"))] = "Weathered"
    uv *= .22
    # Face projection keeps mortar level around corners. A plank top needs two
    # horizontal axes, otherwise the normal map collapses to a line on decks.
    axis = np.argmax(abs(ns), axis=1)
    wall = solid & (axis != 1)
    across = np.where((axis == 0)[:, None], -z, x)
    uv[wall, :, 0] = across[wall] * .34
    uv[wall, :, 1] = -y[wall] * .34
    uv[wood & wall, :, 1] *= .52
    deck = wood & ~wall
    uv[deck, :, 0] = z[deck] * .38
    uv[deck, :, 1] = x[deck] * .2
    map_sources(p, slots, uv)
    slots[np.isin(slots, ("Flame", "Crystal"))] = "Glow"


def export(folder, name, cap):
    p, ns, colors, slots, uv = WORKSHOP.surfaces()
    if not np.isfinite(p).all() or not 0 < len(p) <= cap:
        raise ValueError(f"{folder.name}/{name}: check geometry ({len(p)} triangles)")
    finish(folder.name, p, ns, colors, slots, uv)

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
    if town == "haven" and plot == "town-hall":
        # The market arcade and council chambers have their own fitted details.
        import town_haven_hall
        town_haven_hall.draw(level)
        return None
    if plot in ("mage-guild", "war-lodge", "stables", "hall-of-records", "shell-wall", "undead-transformer"):
        import town_wonders
        town_wonders.draw(town, plot, level)
        return "guild"
    elif plot in ("marketplace", "tavern", "blacksmith", "caravan"):
        import town_trades
        town_trades.draw(town, plot, level)
        return "trade"
    elif plot.startswith(("school-", "growth-")):
        import town_schools
        town_schools.draw(town, plot, level)
        return "guild"
    elif plot == "fort" and level == 1:
        import town_forts
        town_forts.build(town)
    elif plot in ("fort", "grail"):
        import town_citadels
        town_citadels.draw(town, plot, level)
    elif plot.startswith("dwelling-") or (plot == "town-hall" and level > 1):
        importlib.import_module(f"town_{QUARTERS[town]}_quarters").draw(town, plot, level)
        return "quarters"
    else:
        import town_masonry
        module = importlib.import_module("town_" + town.removeprefix("swamp-"))
        module.BUILDINGS[plot]()
        town_masonry.courses(town, plot == "town-hall")
    return "citadel"


def plot_caps(town):
    """Fit the undecorated silhouette at 1440p. Never use extra trim to earn a larger band."""
    scene = (LAYOUTS / f"{town}.tscn").read_text(encoding="utf-8")
    markers = {key: np.fromstring(pose, sep=",") for key, pose in re.findall(
        r'\[node name="plot_([^"]+)" type="Marker3D" parent="Town"\]\ntransform = Transform3D\(([^)]+)\)', scene)}
    pivot = np.mean([p[9:] for p in markers.values()], axis=0)
    camera = re.search(r'\[node name="Camera" [^\]]+\]\ntransform = Transform3D\(([^)]+)\)([^\[]+)', scene)
    view = np.fromstring(camera[1], sep=",")
    fov = float(re.search(r'^fov = (.+)$', camera[2], re.M)[1])
    focal = 720 / np.tan(np.radians(fov / 2))

    def cap(plot):
        # Match TownView.Project in geometry-audit.cs at both extremes of the orbit.
        pose = markers[plot.replace(".", "_")]
        points = np.concatenate([poly for poly, *_ in art.faces]) @ pose[:9].reshape(3, 3).T + pose[9:]
        sizes = []
        for angle in np.radians([-25, 0, 25]):
            c, s = np.cos(angle), np.sin(angle)
            rotated = (points - pivot) @ [[c, 0, -s], [0, 1, 0], [s, 0, c]] + pivot
            eye = (rotated - view[9:]) @ view[:9].reshape(3, 3)
            span = np.ptp(eye[:, :2] * focal / -eye[:, 2:], axis=0)
            sizes.append(np.sqrt(span[0] * span[1]))
        band = np.searchsorted([12, 20, 32, 48, 72, 110, 160], np.mean(sizes), side="right")
        return (256, 640, 1500, 3000, 6000, 24000, 36000, 48000)[band]
    return cap


def target(plot, level):
    """Reserve room for the rest of the town and repeated depth and shadow draws."""
    if plot == "fort":
        return 42000 + 2000 * level
    if plot == "town-hall":
        return 34000 + 2000 * level
    if plot in ("mage-guild", "war-lodge"):
        return 36000
    if plot.startswith(("school-", "growth-")):
        return 29000
    if plot.startswith("dwelling-"):
        return 27000 + 2000 * level
    return 33000


def build(root, town, selected=None):
    plots = catalogue(town)
    cap_for = plot_caps(town)
    folder = root / town
    folder.mkdir(parents=True, exist_ok=True)
    print(town)
    for plot in selected or plots:
        for level in sorted(plots[plot]):
            workshop = draw(town, plot, level)
            cap = cap_for(plot)
            if workshop is not None:
                room = min(cap, target(plot, level)) - sum(len(poly) - 2 for poly, *_ in art.faces)
                importlib.import_module(f"town_{workshop}_craft").draw(town, plot, level, room)
            export(folder, f"{plot}_{level}", cap)


if __name__ == "__main__":
    towns = sorted(scene.stem for scene in LAYOUTS.glob("*.tscn"))
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--town", choices=towns, action="append")
    parser.add_argument("--plot", action="append", help="Only generate this plot and its upgrades")
    args = parser.parse_args()
    for faction in args.town or towns:
        build(args.folder, faction, args.plot)
