"""Weathered woodland, cemetery masonry and silk for obstacle_parts.Patch."""
from math import ceil
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from obstacle_materials import ASSETS, NATURE, image, unit


def _silk():
    """Sagging bridge threads, incomplete catching spiral and loose guy lines.

    The cropped sheet has a 4.2% gutter on every side. Run the anchor threads
    past those bounds. Bundle a few strands at the supports so they survive
    the 0.38 cutoff when the whole sheet is only a few dozen pixels wide.
    """
    rng = np.random.default_rng(57641)
    u = rng.uniform
    sheet = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    brush = ImageDraw.Draw(sheet)

    def thread(a, b, weight, sag, *, pull=0, opacity=225):
        steps = max(6, int(np.linalg.norm(b-a)/6))
        t = np.linspace(0, 1, steps)[:, None]
        path = a + t*(b-a) + (4*t*(1-t))*np.array([pull, sag])
        path += rng.normal(0, .28, path.shape)
        tone = int(u(175, 238))
        colour = (tone-7, tone-3, tone+1, opacity)
        brush.line([tuple(2*p) for p in path], colour, max(1, round(2*weight)), joint="curve")
        # Specks of moisture at uneven intervals along the finer strands.
        if weight < 2 and rng.random() < .42:
            p, q = 2*path[rng.integers(1, len(path)-1)]
            r = u(1.7, 3.4)
            brush.ellipse((p-r, q-r, p+r, q+r), (241, 238, 232, 241))

    hub = np.array([202., 205.])
    corners = np.array([(12, 12), (295, 66), (502, 14), (512, 338),
                        (505, 502), (155, 423), (8, 496), (8, 193)], float)
    rays = []
    for a, b in zip(corners, np.roll(corners, -1, axis=0)):
        count = ceil(np.linalg.norm(b-a)/92)
        sag = u(16, 39)
        for i in range(count):
            t = (i + (u(-.24, .24) if i else 0))/count
            edge = a + t*(b-a) + (hub-(a+b)/2)*4*t*(1-t)*sag/230
            rays.append((edge, not i))
        # A fan of detached filaments at the anchor, no opaque frame.
        for _ in range(4):
            thread(a+rng.normal(0, 4, 2), a+(b-a)*u(.38, 1.), u(.8, 1.8),
                   u(5, 23), pull=u(-9, 9), opacity=int(u(129, 222)))

    # Each web radius bends gently under its own weight. Adjacent runs of
    # the spiral share their attachment points even across the torn sectors.
    anchors = []
    for i, (end, main) in enumerate(rays):
        start = hub + rng.normal(0, 6, 2)
        t = np.array([0, .083, .16, .25, .35, .43, .52, .61, .69, .78, .89, 1.])
        t[1:-1] += u(-.026, .026, len(t)-2)
        t = t[:, None]
        knots = start + t*(end-start) + 4*t*(1-t)*[u(-6, 6), u(0, 15)]
        anchors.append(knots)
        for a, b in zip(knots, knots[1:]):
            thread(a, b, u(2.6, 4.3) if main else u(1.3, 2.7), .4)
        if main:
            for _ in range(3 if i % 2 else 5):
                thread(start, end+rng.normal(0, 5, 2), u(.8, 1.9), u(-2, 17),
                       pull=u(-7, 7), opacity=int(u(154, 250)))
    for i, current in enumerate(anchors):
        adjacent = anchors[i-1]
        for j in range(1, len(current)):
            if (5 <= i <= 8 and 4 < j < 11) or rng.random() < .14:
                continue
            a, b = adjacent[j], current[j]
            slack = np.linalg.norm(b-a)*u(.025, .14)
            thread(a, b, u(1.1, 2.6), slack, pull=u(-3, 3))
            if rng.random() < .45:
                thread(a, current[j-1], u(.65, 1.5), 1.3*slack, opacity=187)
            if rng.random() < .29:
                thread(a, b, u(1., 1.9), slack+u(2, 7), pull=u(-4, 4), opacity=192)
    # Condensed silk on the outer turns and a stronger bridge slung between
    # the top corners keep individual radial lines connected in the mips.
    for i, current in enumerate(anchors):
        for j in (5, 9):
            if (5 <= i <= 8) or (j == 9 and 11 <= i <= 14):
                continue
            a, b = anchors[i-1][j], current[j]
            slack = np.linalg.norm(b-a)*.11
            for _ in range(6):
                thread(a+rng.normal(0, 3, 2), b+rng.normal(0, 3, 2),
                       u(1.2, 2.4), slack+u(-3, 4), pull=u(-4, 4))
    for _ in range(15):
        thread(corners[0]+rng.normal(0, 5, 2), corners[2]+rng.normal(0, 5, 2),
               u(1.3, 2.4), u(49, 71), pull=u(-14, 14))
    for i in (0, 3, 6, 13, 19):
        a = anchors[i][-1]
        for _ in range(24):
            target = anchors[i-rng.integers(1, 4)][rng.integers(5, 11)]
            thread(a+rng.normal(0, 5, 2), target, u(.65, 1.49),
                   u(-2, 22), pull=u(-18, 19), opacity=192)
    return sheet.resize((512, 512), Image.Resampling.LANCZOS)


def _clip(a):
    return np.clip(a, 0, 1)


def _grain(path):
    field = image(path, "L")
    return np.clip((field-field.mean())/max(field.std(), 1), -3, 3)


def _finish(tone, tint, height, roughness, cavity, metal=0):
    """Keep the original vertex colours responsible for the material's value."""
    rgb = tone[..., None] + np.stack(np.broadcast_arrays(*tint), axis=2)
    dy, dx = np.gradient(height)
    normal = 127.5*(1+unit(np.stack((-dx, dy, np.ones_like(dx)), axis=2)))
    orm = np.stack((250-68*_clip(cavity), roughness, np.zeros_like(height)+metal), axis=2)
    return rgb, normal, orm


class _Surfaces:
    def __init__(self):
        self.rng = np.random.default_rng(61592)
        self.y, self.x = (np.indices((512, 512))+.5)/512
        terrain = ASSETS / "textures/terrain"
        objects = ASSETS / "models/objects/textures"
        self.cliff = _grain(terrain / "cliff.png")
        self.flint = _grain(terrain / "rock.png")
        self.sand = _grain(terrain / "rocky_ground.png")
        self.humus = _grain(terrain / "forest_floor.png")
        self.ash = _grain(terrain / "cursed_lands.png")
        self.oak = _grain(NATURE / "tree_pedunculate_oak_bark_relief_albedo.png")
        self.silver = _grain(NATURE / "tree_silver_birch_bark_relief_albedo.png")
        self.timber = _grain(objects / "object_wood.png").T
        self.iron = _grain(objects / "object_iron.png")

    def field(self, w, h=None):
        grain = self.rng.standard_normal((h or w, w), dtype=np.float32)
        tile = Image.fromarray(grain).resize((512, 512), Image.Resampling.BICUBIC)
        return np.asarray(tile)

    def stone(self, church):
        # Fracture the stone along two sets of discontinuous joints. Porous
        # limestone weathers in hollows, darker outcrops in sheared flakes.
        x, y = self.x, self.y
        weather = self.field(11)
        warp = .021*self.field(8) + .005*self.field(31) + .0013*self.sand
        # A few broken seams follow the bedding. The oblique faults start
        # in different directions on either side of the bedding plane.
        joints = (x + (.28 if church else -.71)*y + warp)*18 + 1.2*np.sin(x*11+y*4)
        beds = (y - .12*x + warp*.57)*32
        crack = np.exp(-14*abs(np.sin(joints)))*_clip(.18+.96*weather)
        crack += np.exp(-10*abs(np.sin(beds)))*_clip(.09-.85*weather)
        pores = _clip(1.8*(self.field(187)+.52*self.sand+.36*weather-1.42))
        patina = self.field(6) + .63*self.field(22) + .34*self.ash
        lichen = _clip(1.7*(patina+.18*self.humus-1.08))
        spall = _clip(2.4*(-1.86-.65*patina-.35*weather+.37*self.sand-.85*self.cliff))
        if church:
            face = .63*self.cliff + .49*self.sand + .38*weather
            face += .21*self.field(32, 4) + .13*np.sin(6*beds)
            worn = 1.85*pores + 1.91*crack + 1.28*spall
            light = 222 + 27*face - 34*worn - 34*lichen
            tint = (5-15*lichen, 2, -7-34*lichen)
        else:
            face = .74*self.flint + .44*self.cliff + .34*self.sand + .44*weather
            worn = 1.04*pores + 2.76*crack + .77*spall
            light = 215 + 30*face - 33*worn - 21*lichen
            tint = (.48*weather, -3+3*lichen, .6*patina-22*lichen)
        return _finish(light, tint, .28*face-.42*worn+.21*lichen,
                       207-14*face+17*lichen+8*worn, .45*worn-.17*face)

    def ground(self, church):
        # Turf creeps across the churchyard in damp clumps. Pale grit and
        # patches of dry, grey leaf litter show through in the blight.
        patch = self.field(8) + .5*self.field(35) + .23*self.humus
        moss = _clip(1.35*(patch+.24*self.sand-(.18 if church else .95)))
        dirt = self.humus*.63 + self.sand*.48 + self.ash*.4 + .46*self.field(23)
        grit = _clip(1.5*(dirt + .6*self.field(120) - 1.47))
        earth = (180 if church else 188) + 35*dirt + 29*grit + 23*moss
        growth = (-22*moss, 14*moss-3, -18-42*moss)
        return _finish(earth, growth, .29*dirt+.34*grit+.29*moss,
                       214-13*dirt-19*patch+13*moss, .07-.24*dirt-.13*moss)

    def wood(self, church):
        # In a tube, U wraps around the bole and the long fibres run in V.
        # Narrow checks in sawn timber, open fissures in the dead trees.
        twist = self.field(6, 3)
        warp = self.x + (.009 if church else .021)*twist + .002*self.field(61, 17)
        split = np.exp(-9*abs(np.sin(warp*(69 if church else 42))))
        split *= _clip(.4+.53*self.field(24, 6))
        grain = self.field(98, 11) + .52*self.field(239, 31)
        decay = _clip(-.89+self.field(13, 7)+.42*self.humus+.28*self.sand)
        if church:
            field = .81*self.timber + .44*grain + .31*self.sand
            dry = 200 + 38*field - 89*split - 34*decay
            tint = (7-14*decay, 1, -8-12*decay)
        else:
            field = .88*self.oak + .39*grain + .23*self.ash
            dry = 203 + 41*field - 94*split - 35*decay
            tint = (5-17*decay, -2, -6-10*decay)
        return _finish(dry, tint, .49*field-1.32*split-.37*decay,
                       214-15*field-19*decay, split-.23*field+.24*decay)

    def fibre(self):
        # Pale birch and frayed silk casings share this slot with the pale
        # minerals. Preserve the ivory tint without painting dark eye spots.
        fibre = .55*self.silver + .4*self.field(132, 18) + .39*self.ash
        vein = self.x + .023*self.field(4) + .006*self.field(29, 11)
        split = np.exp(-7*abs(np.sin(68*vein)))*_clip(.2+.46*self.field(18, 5))
        stain = _clip(self.field(12, 9)+.32*self.silver-.78)
        light = 229 + 34*fibre - 78*split - 18*stain
        return _finish(light, (1, -2, -7-15*stain), .28*fibre-.77*split,
                       188-14*fibre+32*stain, .68*split-.2*fibre+.08*stain)

    def fittings(self):
        # Oxidised iron with shallow hammer dents and brighter exposed metal
        # only at the polished high spots. Blue stays zero on the rust.
        hammer = self.field(32)
        scale = .56*self.iron + .51*hammer + .47*self.sand + .3*self.field(126)
        oxide = _clip(1.65*(self.field(9)+.55*self.field(47)+.32*self.ash-.83))
        pit = _clip(-1.39-.35*oxide-scale*.51-self.field(154))
        fleck = _clip(scale+self.field(218)*.47-1.19)*(1-oxide)
        light = 206 + 25*scale - 92*pit - 33*oxide + 24*fleck
        tint = (-5+49*oxide, -9*oxide, 6-54*oxide)
        return _finish(light, tint, .24*scale-.86*pit+.19*oxide,
                       165-15*scale-36*fleck+57*oxide+24*pit,
                       .08+.71*pit-.16*scale, 171*fleck)


def textures(folder):
    folder = Path(folder)
    folder.mkdir(exist_ok=True, parents=True)
    surfaces = _Surfaces()
    for family in ("blight", "sepulchre"):
        church = family == "sepulchre"
        slots = (surfaces.stone(church), surfaces.ground(church), surfaces.wood(church),
                 surfaces.fittings() if church else surfaces.fibre())
        for kind, tiles in zip(("albedo", "normal", "orm"), zip(*slots)):
            atlas = np.vstack((np.hstack(tiles[:2]), np.hstack(tiles[2:])))
            Image.fromarray(atlas.round().clip(0, 255).astype("u1")).save(folder / f"{family}_{kind}.png")
    source = folder / "copse_sprays_albedo.png"
    with Image.open(source if source.exists() else NATURE / source.name) as src:
        sprays = src.convert("RGBA")
    sprays.paste(_silk(), (512, 512))
    sprays.save(folder / "blight_sprays_albedo.png")
