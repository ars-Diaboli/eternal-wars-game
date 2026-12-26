"""Repaint living trees without changing their source packs, shape or cutout masks.

    python tools/tree_finishes.py --stage .shots/trees

The UVs wrap once around the stem and repeat roughly every four metres in V.
Keep the source pack images intact. Oak and maple use catalog finishes, so
their mesh files never need to be rewritten. Only painting requires SciPy,
NumPy and Pillow. The nature intake can call bind with the standard library.
"""
import argparse
from pathlib import Path
import runpy


NATURE = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/models/nature"
CATALOG = {"tree_pedunculate_oak", "tree_norway_maple"}
CHANNELS = ("albedo", "normal", "orm")
# Seed, dry ridges (sRGB), exposed inner bark, growth divisions about/along
# the bole, depth of the fissures, lichen coverage. A zero division count
# denotes young smooth bark with horizontal lenticels.
RECIPES = {
    "tree_eastern_white_pine": (250, (105, 97, 88), (111, 73, 52), 13, 4, 1.08, .85),
    "tree_engelmann_spruce": (251, (99, 89, 80), (114, 80, 57), 21, 13, .85, 1.1),
    "tree_eurasian_aspen": (252, (158, 161, 139), (84, 89, 72), 0, 0, .61, .8),
    "tree_italian_cypress": (256, (108, 95, 78), (102, 69, 49), 23, 3, .89, .67),
    "tree_italian_stone_pine": (257, (105, 93, 82), (124, 81, 51), 10, 6, 1.2, .56),
    "tree_norway_maple": (265, (116, 111, 97), (106, 80, 57), 20, 6, .86, 1.15),
    "tree_pedunculate_oak": (266, (103, 93, 79), (93, 68, 51), 14, 5, 1.23, 1.17),
    "tree_red_pine": (270, (127, 98, 79), (155, 80, 48), 14, 11, 1, .64),
    "tree_rowan": (271, (104, 100, 86), (83, 69, 58), 0, 0, .56, 1.24),
    "tree_scots_pine": (273, (125, 97, 75), (163, 91, 45), 11, 7, 1.13, .94),
    "tree_silver_birch": (274, (222, 219, 205), (88, 76, 61), 0, 0, .78, .68),
    "tree_white_willow": (282, (109, 95, 76), (108, 76, 46), 17, 4, 1.17, 1.24),
    "tree_windswept_pine": (284, (117, 110, 97), (114, 75, 58), 11, 6, 1.09, 1.08),
}


def crown_map(name, source=False):
    family = "leaves" if name in CATALOG or name in {
        "tree_eurasian_aspen", "tree_rowan", "tree_silver_birch", "tree_white_willow"
    } else "needles"
    return f"{name}{'' if source else '_canopy'}_{family}_albedo"


def bind(name, document):
    """Apply the bark and canopy finishes without changing the crown's mask settings."""
    if name not in RECIPES or name in CATALOG:
        return
    bark, crown = document["materials"]
    pbr = bark["pbrMetallicRoughness"]
    images, textures = document["images"], document["textures"]
    if (bark["name"] != name.removeprefix("tree_") + "_bark"
            or pbr["baseColorTexture"] != {"index": 0} or textures[0] != {"source": 0}
            or crown["pbrMetallicRoughness"]["baseColorTexture"] != {"index": 1}
            or textures[1] != {"source": 1} or crown.get("alphaMode") != "MASK"):
        raise ValueError(f"{name}: unexpected bark or crown bindings")
    maps = []
    for channel in CHANNELS:
        stem = f"{name}_bark_relief_{channel}"
        maps.append({"uri": f"textures/{stem}.png", "name": stem})
    if images[0] != maps[0]:
        if (images[0]["uri"] != f"textures/{name}_bark_albedo.png"
                or len(images) != 2 or len(textures) != 2):
            raise ValueError(f"{name}: unexpected source images")
        images[0] = maps[0]
        images.extend(maps[1:])
        textures.extend([{"source": 2}, {"source": 3}])
    if images[2:] != maps[1:] or textures[2:] != [{"source": 2}, {"source": 3}]:
        raise ValueError(f"{name}: unexpected bark relief maps")
    if images[1]["uri"] not in (f"textures/{crown_map(name, source)}.png" for source in (False, True)):
        raise ValueError(f"{name}: unexpected crown")
    images[1] = {"uri": f"textures/{crown_map(name)}.png", "name": crown_map(name)}
    bark["normalTexture"] = {"index": 2, "scale": .84}
    pbr.update(roughnessFactor=1, metallicRoughnessTexture={"index": 3})


def crown(name):
    """Retain the original branch tips and leaf outlines, adding pigment, wear and contact shade."""
    import numpy as np
    from PIL import Image
    from scipy.ndimage import gaussian_filter, sobel

    stem = crown_map(name, True)
    with Image.open(NATURE / "textures" / (stem + ".png")) as card:
        image = np.array(card.convert("RGBA"))
    colour = image[:, :, :3].astype("f")
    green = colour[:, :, 1]
    alpha = image[:, :, 3].astype("f") / 255
    rng = np.random.default_rng(815 + RECIPES[name][0])

    def field(radius):
        scale = gaussian_filter(rng.standard_normal(alpha.shape).astype("f"), radius)
        return scale / scale.std()

    # Bleach the exposed tips and vary the age of leaves across each spray.
    inner = gaussian_filter(alpha, 26)
    age = field(16)*.55 + field(4)*.24
    sun = np.clip(1 - inner + .16*age, 0, 1)
    needles = "needles" in stem
    detail = green - gaussian_filter(green, 2.4)
    if needles:
        grain = .12*detail + 3*field(.6)
    else:
        # A fine shadow just beneath overlapping blades breaks up flat facets.
        edge = np.hypot(sobel(green, 0), sobel(green, 1))
        overlap = gaussian_filter(np.minimum(1, edge/95), 1.4)
        grain = 4*field(.62) + 2.8*field(2) + 9 - 18*overlap + .16*detail
    tone = (.87 + .18*sun + .046*age) if needles else (.79 + .23*sun + .064*age)
    # Preserve the rowan's red fruit and the brown twigs interleaved with the foliage.
    leaf = np.clip((green - colour[:, :, 0] + 1)/14, 0, 1)
    value = colour*tone[..., None] + grain[..., None]
    value += np.stack((5*age + 8*sun, -4 + 3*sun, 8 - 3*age), axis=2)
    image[:, :, :3] = np.clip(colour + (value-colour)*leaf[..., None], 0, 255).astype("u1")
    return Image.fromarray(image)


def paint(name):
    import numpy as np
    from PIL import Image
    from scipy.ndimage import gaussian_filter, map_coordinates

    seed, dry, exposed, columns, rows, depth, growth = RECIPES[name]
    rng = np.random.default_rng(seed)
    size = 1024
    y, x = np.indices((size, size), dtype=np.float32) / size

    def clamp(v):
        return np.clip(v, 0, 1)

    def noise(w, h, u=x, v=y):
        grid = rng.standard_normal((h, w), dtype=np.float32)
        return map_coordinates(grid, (v*h, u*w), mode="grid-wrap", order=1)*1.5

    def blur(a, sigma):
        return gaussian_filter(a, sigma, mode="wrap")

    # Break the vertical growth direction at three scales. Repeat on both axes,
    # including the surface grain sampled from established woodland paints.
    bend = noise(6, 4)
    fringe = noise(165, 128)
    u = x + .016*bend + .005*noise(22, 14) + .0018*noise(79, 43) + .0011*fringe
    v = y + .009*noise(6, 6) + .003*noise(27, 24) + .0007*noise(141, 117)
    stock = "alpine_larch" if columns else "european_beech"
    with Image.open(NATURE / "textures" / f"tree_{stock}_bark_albedo.png") as original:
        base = np.asarray(original.convert("L"), dtype=np.float32)
    detail = base - blur(base, 4)
    grain = map_coordinates(detail, ((v+seed*.13)*1024, (u+seed*.23)*1024),
                            mode="grid-wrap", order=1)
    grain = grain / grain.std() + .52*rng.standard_normal(x.shape, dtype=np.float32)
    ageing = noise(11, 7, u, v)
    fibre = noise(124, 32, u, v) + .52*noise(392, 107, u, v)

    if columns:
        # Deep furrows follow the boundaries between growth plates. Pinch
        # them shut where a layer of younger bark bridges the gap.
        a, b = u*columns, v*rows
        i, j = np.floor(a).astype(int), np.floor(b).astype(int)
        sites = rng.uniform(.04, .96, (rows, columns, 2)).astype("f")
        first = second = np.full_like(a, 10)
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                q = sites[(j+dy) % rows, (i+dx) % columns]
                dist = ((a-i-dx-q[..., 0])**2 + (b-j-dy-q[..., 1])**2).astype("f")
                second = np.minimum(second, np.maximum(first, dist))
                first = np.minimum(first, dist)
        gap = np.maximum(0, np.sqrt(second) - np.sqrt(first) + .014*fringe)
        wear = noise(columns*3, rows*2+5, u, v)
        opening = clamp(.72 + .35*noise(38, 17, u, v) + .18*wear + .11*fringe)
        split = np.exp(-gap*11)*opening
        gutter = np.exp(-gap*4)*(.16+.84*opening)
        # Incomplete secondary checks run along the grain and tear across
        # the scales. They terminate in the lighter exposed cambium.
        check = clamp(-.86 - 1.19*noise(columns*4, rows+6, u, v) - .31*fibre)
        check *= clamp(.65 + .31*ageing + .19*wear)
        flake = clamp(.35 - .37*wear + .13*fibre + .1*fringe)
        cavity = clamp(.86*split + .27*gutter + .62*check)
        peel = clamp(.52*gutter + .49*flake + .22*ageing)
        shade = 10*ageing + 9*wear + 9*fibre + 5*fringe + 5*flake
        height = depth*(.83*wear + .51*fibre + .55*flake - 3.8*gutter - 2.6*split - 1.96*check)
    else:
        # Lenticular pores, scars with a raised lip and curled ribbons of
        # paper bark. Along V, a texel covers about twice the stem distance.
        birch = name == "tree_silver_birch"
        rowan = name == "tree_rowan"
        seam = noise(13, 203, u, v)
        score = clamp((-1.54 - seam - .23*fringe)*1.8)
        scar = np.zeros_like(x)
        lip = np.zeros_like(x)
        for _ in range(13 if birch else 8):
            cx, cy = rng.random(2).tolist()
            width = rng.uniform(.023, .079)
            dx = ((x-cx+.5) % 1-.5)/width
            dy = ((v-cy+.5) % 1-.5)/(width*rng.uniform(.16, .43))
            radius = np.hypot(dx, dy + .5*np.abs(dx)) + .096*fringe + .039*grain
            scar = np.maximum(scar, clamp((.81-radius)*5))
            lip = np.maximum(lip, clamp(1.23 - np.abs(radius-1)*4))
        curling = noise(17, 46, u, v) + .27*fringe + .1*grain
        paper = clamp((curling-1.1)*1.42)
        tear = clamp(1-np.abs(curling-1.4)*3)
        cavity = clamp(.84*scar + (.35 if rowan else .68)*score + .27*tear)
        peel = clamp(.6*paper + .52*lip + .22*ageing)
        shade = 8*bend + 6*ageing + 5*seam + 4*fringe + 10*lip
        if rowan:
            shade += 6*fibre + 32*clamp(seam-1.42)
        height = depth*(.6*ageing + .28*seam + .89*paper + 1.19*lip - 3.2*scar - 1.68*score)

    # Lichen gathers on a damp side of the trunk. Flecks and bloom share
    # the same edges in the three maps.
    damp = noise(5, 3, u, v)
    patch = .48*damp + .54*noise(24, 33) + .32*noise(117, 159) + .20*grain
    lichen = clamp((patch-1.29)*1.84)*growth*(1-.66*cavity)
    tint = np.array(dry, "f") + np.subtract(exposed, dry, dtype="f")*peel[..., None]
    tint += (shade + 8.5*grain - 4*damp)[..., None]
    tint *= (1-.7*cavity)[..., None]
    moss = np.array([139, 145, 111], "f") + (14*grain + 8*ageing)[..., None]
    tint += .68*lichen[..., None]*(moss-tint)
    height += .34*grain + .48*lichen
    surface = blur(height, .95)
    normal = np.stack(((np.roll(surface, 1, 1)-np.roll(surface, -1, 1))*.51,
                       (np.roll(surface, -1, 0)-np.roll(surface, 1, 0))*.29,
                       np.ones_like(x)), axis=2)
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    ao = 255 - 64*cavity - 12*np.maximum(blur(surface, 5)-surface, 0)
    rough = 219 + 21*cavity + 12*lichen - 17*peel - 6*damp + 6*grain
    orm = np.stack((ao, rough, np.zeros_like(x)), axis=2)
    return [Image.fromarray(np.rint(a).clip(0, 255).astype("u1"))
            for a in (tint, 127.5*(1+normal), orm)]


def stage(folder):
    nature = runpy.run_path(str(Path(__file__).with_name("nature-models.py")))
    textures = folder / "textures"
    textures.mkdir(parents=True, exist_ok=True)
    for name in RECIPES:
        if name not in CATALOG:
            source = NATURE / f"{name}.glb"
            document, binary = nature["read_glb"](source.read_bytes())
            bind(name, document)
            (folder / source.name).write_bytes(nature["write_glb"](document, binary))
        for channel, image in zip(CHANNELS, paint(name)):
            image.save(textures / f"{name}_bark_relief_{channel}.png")
        crown(name).save(textures / f"{crown_map(name)}.png")
        print(name, flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", type=Path, required=True, help="Output folder outside src")
    args = parser.parse_args()
    if args.stage.resolve().is_relative_to(NATURE.parents[3]):
        parser.error("Use a staging folder outside src")
    stage(args.stage)
