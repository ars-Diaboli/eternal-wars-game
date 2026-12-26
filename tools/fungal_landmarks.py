"""Subterranean colonies for landmarks.py. One opaque surface and a shared four-part atlas."""
from math import cos, sin, tau, pi

import numpy as np
from PIL import Image

from habitats import Habitat, ambient, unit
from landscapes import export, mix, rgb, shade


PREFIX = 'scenery_landmark_'
# Keep the vertical clearance of the existing fitted scenery. The intake caps
# are 14k for the three 3x3 sites and 10k for the two-cell-deep sites.
HEIGHT = dict(blind_grove=1.14, cave_pearls=.86, chalice_colony=1.82,
              giant_puffballs=.96, fungal_nursery=1.65, mycelium_throne=1.42,
              spore_chimney=1.51, sulphur_shelves=1.75, toadstool_bridge=1.92)
MODELS = {PREFIX + name for name in HEIGHT}
MAPS = tuple('fungal_bed_' + suffix for suffix in ('albedo', 'normal', 'orm'))


def textures(folder):
    """Relief, moisture and colour follow the same faults, fibres and cap growth."""
    from scipy.ndimage import map_coordinates

    folder.mkdir(exist_ok=True, parents=True)
    rng = np.random.default_rng(7443)
    y, x = np.indices((512, 512)) / 512
    r = np.hypot(x - .5, y - .5)
    a = np.arctan2(y - .5, x - .5)

    def noise(n, u=x, v=y):
        tile = rng.normal(size=(n, n))
        return map_coordinates(tile, (v * n, u * n), order=1, mode='grid-wrap')

    def surface(color, relief, roughness):
        dy, dx = np.gradient(relief)
        normal = unit(np.stack((-dx, dy, np.ones_like(x)), axis=2))
        orm = np.stack((244 + 19 * np.minimum(relief, 0), roughness, np.zeros_like(x)), axis=2)
        return color, 127.5 * (1 + normal), orm

    base = noise(9) + .47 * noise(21)
    dust = noise(103) + .45 * noise(213) + .29 * rng.normal(size=x.shape)
    split = np.exp(-13 * abs(noise(13, x + .012 * base, y + .021 * base) + .13 * dust))
    vein = np.maximum(0, noise(32) + .37 * dust - .59)
    grain = .17 * base + .17 * dust - .46 * split + .25 * vein
    stone = surface((1 + grain[..., None]) * [198, 196, 195] + vein[..., None] * [27, 24, 4],
                    2.4 * grain, 188 + 24 * dust + 29 * base)

    fibre = noise(82, 2 * x + .017 * base, y * .21) + .65 * noise(41, x, y * .24)
    torn = np.maximum(-fibre - .73, 0)
    trunk = surface((1 + (.14 * fibre + .061 * dust + .11 * base)[..., None]) * [214, 203, 188]
                    - torn[..., None] * [26, 41, 47], .23 * fibre - .41 * torn, 181 + 18 * fibre)

    angle = a + .031 * base + .014 * noise(20)
    line = noise(94, angle / pi, r * .34)
    rim = np.sin(102 * r + 2.3 * base + .61 * dust)
    flakes = np.clip(2 * (noise(48) + .42 * dust + .25 * base - 1.03), 0, 1)
    cracks = np.maximum(0, -line - .79) * np.clip((r - .16) * 4, 0, 1)
    pigment = .17 * base + .09 * dust + .078 * line + .067 * rim - .27 * cracks
    cap = surface((1 + pigment[..., None]) * [201, 188, 178] + flakes[..., None] * [43, 61, 70],
                  .53 * flakes + .47 * pigment - .3 * cracks, 122 + 23 * base + 52 * flakes)
    bands = (.5 + .5 * np.cos(76 * a + 1.7 * base + .34 * dust)) ** .37
    gills = surface((.55 + .52 * bands + .05 * dust)[..., None] * [242, 231, 205],
                    1.8 * bands, 192 + 13 * base)
    for name, tiles in zip(MAPS, zip(stone, trunk, cap, gills)):
        atlas = np.vstack((np.hstack(tiles[:2]), np.hstack(tiles[2:])))
        Image.fromarray(atlas.clip(0, 255).astype('u1')).save(folder / (name + '.png'))


class Colony(Habitat):
    """Keep the soil and rock slots from Habitat. Slots 2–6 identify caps,
    gills, calcite, stalks or wood, and lichens. Each slot selects a tint and
    one of four atlas regions, so each colony needs only one material.
    """

    def __init__(self, model, pattern):
        super().__init__(model, pattern)
        self.name = model.removeprefix(PREFIX)
        self.shape = self.name
        self.colors = []
        self.radial = []
        self.rinds = []
        self.ground(self.name == 'cave_pearls')

    def skin(self, rings, colors, slot=5, softness=1, *, radial=None, bottom=False):
        start = len(self.points)
        self.shell(rings, slot, softness, bottom_cap=bottom, top_cap=slot != 3)
        self.colors.append((start, len(self.points), np.repeat(colors, len(rings[0]), axis=0)))
        if radial is not None:
            self.radial.append((start, len(self.points), radial))

    def body(self, x, z, y, h, r, color, lean, n):
        """A twisted, furrowed stalk with a flared base."""
        phase = self.u(0, tau)
        rings, colors = [], []
        for t, width, tint in [(0, 1.51, .52), (.18, 1.19, .81), (.54, .81, 1),
                               (.79, .76, .9), (.96, 1, .84), (1.04, .91, .71)]:
            dx = x + lean[0] * t + .45 * r * sin(pi * t)
            dz = z + lean[1] * t - .32 * r * sin(pi * t)
            ring = []
            for j in range(n):
                a = phase + tau * j / n + .28 * t
                size = width * r * (1 + .11 * sin(5 * a + t) + .072 * sin(2 * a))
                ring.append((dx + size * cos(a), y + h * t, dz + size * sin(a)))
            rings.append(ring)
            colors.append(shade(color, tint))
        self.skin(rings, colors)

    def fungus(self, x, z, r, h, paint, form='parasol', n=25, y=.025, lean=None):
        """Join a scalloped underside to the cap. The lip varies with species and age."""
        u = self.u
        phase = u(0, tau)
        lean = lean or (u(-.34, .34) * r, u(-.34, .34) * r)
        color = rgb(paint)
        stalk = rgb('ebd7b8') if form != 'trumpet' else mix(color, rgb('d6b684'), .54)
        if form != 'shelf':
            self.body(x, z, y, h, r * (.48 if form == 'puff' else .217), stalk, lean, max(7, n // 2))
        x, z, y = x + lean[0], z + lean[1], y + h
        # Radius and height relative to the neck. The outer rim shares
        # a boundary between the pale lamellae and the pigmented surface.
        profiles = {
            'parasol': ([.02, .014, -.14], [(.95, -.04), (.76, .23), (.43, .43), (.19, .48), (.04, .51)]),
            'button': ([.01, -.08, -.14], [(.99, .15), (.84, .59), (.58, .92), (.29, 1.1), (.05, 1.15)]),
            'puff': ([-.16, -.01, .63], [(.98, .95), (.84, 1.29), (.49, 1.48), (.15, 1.61), (.08, 1.42)]),
            'trumpet': ([0, .54, .88], [(.93, .95), (.82, .9), (.52, .56), (.26, .12), (.09, -.12)]),
            'shelf': ([0, -.02, .13], [(.95, .19), (.84, .24), (.69, .21), (.48, .29), (.05, .26)]),
        }
        underside, profile = profiles[form]
        depth = u(.67, .92) if form == 'shelf' else u(.82, 1)
        tilt = u(.12, .29)
        arcs = []
        for j in range(n):
            a = tau * j / n + phase
            wave = .091 * sin(3 * a + phase) + .063 * sin(5 * a) + u(-.045, .045)
            curl = tilt * cos(a + phase) + wave
            chip = u(.11, .26) if form != 'puff' and u(0, 1) < .083 else 0
            arcs.append((cos(a), sin(a), wave, curl, chip))
        rings = []
        for width, height in list(zip((.08, .53, 1), underside)) + profile:
            ring = []
            for c, s, wave, curl, chip in arcs:
                radius = width * (1 + wave * .78 - chip * width ** 9)
                rise = height + curl * width + .51 * chip * width ** 8
                ring.append((x + c * r * radius, y + r * rise, z + s * r * depth * radius))
            rings.append(ring)
        if form == 'puff':
            # A puffball has a closed rind and an apical pore. Unwrap the
            # sloping flanks in one piece to keep the mottling continuous.
            self.rinds.append((len(self.points), n))
            self.skin(rings, [shade(color, t) for t in (.49, .65, .92, 1.09, 1.16, 1.25, .97, .18)], 2)
            return
        projection = x, z, r, depth
        gill = mix(stalk, rgb('ffebbf'), .35)
        lip = mix(color, rgb('ffe7b5'), .68)
        self.skin(rings[:3], [shade(gill, .72), gill, lip], 3, radial=projection, bottom=form == 'shelf')
        tones = [lip, mix(color, lip, .5), color, shade(color, .87), shade(color, .77), shade(color, .85)]
        if form == 'trumpet':
            tones[-3:] = [shade(color, .72), shade(color, .43), shade(color, .17)]
        if form == 'shelf':
            tones[2:] = [shade(color, .91), shade(color, 1.21), shade(color, .8), shade(color, .46)]
        self.skin(rings[2:], tones, 2, radial=projection)

    def buttons(self, x, z, color, size, number=3):
        for j in range(number):
            a = 2.4 * j
            r = size * (.63 ** j)
            self.fungus(x + size * cos(a), z + size * sin(a), r, r * 1.24 + .071,
                        color, 'button', 11, lean=(r * cos(a) * .46, r * sin(a) * .46))

    def lichens(self):
        """Tight patches of grey-green growth at the broken edge of the floor."""
        for i in range(3):
            a = i * 2.4 + self.u(-.51, .51)
            for j in range(5):
                x = .344 * self.w * cos(a) + .11 * cos(2.4 * j)
                z = .344 * self.d * sin(a) + .079 * sin(2.4 * j)
                r = self.u(.051, .133)
                self.chip(x, z, r, r * .79, r * .67, 6, 5, [(0, 1), (.93, .61)], a)

    def crust(self, x, z, y, w, d, h, angle=0, tilt=.05):
        self.fracture(x, z, y, w, d, h, angle=angle, tilt=tilt, lean=w * self.u(-.21, .22))

    def shelves(self, x, z, radius, height, paints, count, size):
        # Inside edges penetrate the supporting column. Grow successive
        # fans on alternating sides and leave parts of the host exposed.
        for j in range(count):
            a = .79 + 2.38 * j
            h = height * (.15 + .72 * (j / count))
            r = size * self.u(.66, 1.09)
            self.fungus(x + cos(a) * radius, z + sin(a) * radius, r, h,
                        paints[j % len(paints)], 'shelf', 23, lean=(.22 * r * cos(a), .22 * r * sin(a)))

    def blind_grove(self):
        for x, z, r, h, pigment in [
                (-.48, -.51, .57, .93, 'ceb28d'), (.57, -.52, .45, .71, 'a66c4f'),
                (.18, .18, .44, .68, 'e2b78a'), (-.77, .35, .34, .54, 'aa7057'),
                (.88, .18, .36, .44, 'c98059'), (-.08, .74, .24, .33, 'cb855f')]:
            self.fungus(x, z, r, h, pigment, n=39)
        for x, z in [(-.68, -.41), (.71, -.78), (.57, .58), (-.43, .83)]:
            self.crust(x, z, .01, .24, .25, .26, angle=x)
            self.buttons(x + .22, z + .16, '8e7867', .127, 4)

    def cave_pearls(self):
        # A shallow travertine bowl with an uneven calcite lip and a dark wet centre.
        edges = [self.u(.87, 1.08) for _ in range(38)]
        colors = ['594945', 'a79176', 'd4c199', '958e74', '597775', '345455', '293c44']
        rings = []
        for width, h in [(1.02, .014), (.92, .17), (.81, .21), (.73, .17), (.67, .154), (.53, .154), (.11, .154)]:
            rings.append([(width * r * cos(tau * i / 38), h + self.u(-.027, .031) * (width > .67),
                           width * .74 * r * sin(tau * i / 38)) for i, r in enumerate(edges)])
        self.skin(rings, list(map(rgb, colors)), 0, .66)
        for x, z, r in [(-.64, -.62, .39), (.02, -.91, .27), (.75, -.58, .34),
                         (-.96, .19, .23), (.79, .53, .19), (-.27, .92, .27), (.29, .82, .13)]:
            self.crust(x, z, .02, r * 1.14, r, .19, angle=z)
            self.fungus(x, z, r, .23, 'e9d8b8', 'puff', 31)
            self.fungus(x * 1.18 + .16, z * 1.09 + .14, r * .44, .14, 'c6ac8a', 'puff', 16)
        for j in range(19):
            a = .12 + j * 2.4
            r = self.u(.033, .101)
            self.rock(.63 * cos(a), .46 * sin(a), .093, r, r, r + .089, 4, n=8, soft=.95)

    def chalice_colony(self):
        for x, z, w, h in [(-.12, -.52, .48, 1.55), (.23, -.42, .34, 1.26), (-.3, -.29, .21, .79)]:
            self.crust(x, z, .019, w, w * .71, h, .39, .13)
        self.shelves(-.11, -.52, .35, 1.56, ['ae7656', 'dcaa6a', '8d5543'], 8, .26)
        for x, z, r, h in [(-.81, .18, .42, .89), (.71, .24, .49, .96), (.11, .59, .31, .49),
                           (-.56, .74, .21, .36), (.84, -.67, .32, .46)]:
            self.fungus(x, z, r, h, 'db9653', 'trumpet', 33)
            self.buttons(x - .13, z + .27, '936653', .11)

    def fungal_nursery(self):
        for x, z, r, h, tint, form in [
                (-.26, -.21, .49, 1.24, 'a95938', 'parasol'), (.36, -.23, .35, .88, 'c88959', 'parasol'),
                (-.54, .24, .27, .57, '754038', 'button'), (.11, .17, .29, .56, '964032', 'parasol'),
                (.53, .28, .18, .31, 'd4935c', 'button'), (-.09, .61, .19, .2, 'ceaa7d', 'puff')]:
            self.fungus(x, z, r, h, tint, form, 29)
        for x, z in [(-.62, -.28), (.42, -.42), (.22, .58), (-.41, .47)]:
            self.buttons(x, z, 'b1754c', .093)

    def giant_puffballs(self):
        for x, z, r, tint in [(-.24, -.25, .46, 'e3cfa9'), (.39, -.13, .33, 'a78a68'),
                              (-.37, .39, .26, 'd4c197'), (.13, .42, .22, '947d61'),
                              (.56, .43, .18, 'e0d1b3'), (-.68, .01, .16, 'b0997e')]:
            self.fungus(x, z, r, r * .34 + .041, tint, 'puff', 35, lean=(.039, .035))
        for i in range(8):
            a = i * 2.4
            self.fungus(.72 * cos(a), .66 * sin(a), self.u(.068, .14), .075, 'd9cbaa', 'puff', 14)

    def broken_stem(self, x, z, w, h, color):
        # Serrated outside wall folds into the dark, hollow interior.
        n = 21
        rim = [self.u(-.12, .09) for _ in range(n)]
        rings, colors = [], []
        for t, width, tint in [(0, 1.57, .79), (.28, 1.04, 1), (.81, .82, 1.03), (1, .77, 1.3),
                               (1, .55, 1.6), (.92, .52, .59), (.58, .51, .21)]:
            ring = []
            for j in range(n):
                a = tau * j / n
                radius = width * w * (1 + .21 * cos(8 * a + t) + .061 * cos(3 * a))
                ring.append((x + radius * cos(a) - .38 * w * t, h * (t + rim[j] * t ** 3),
                             z + radius * sin(a) + .18 * w * t))
            rings.append(ring)
            colors.append(shade(rgb(color), tint))
        self.skin(rings, colors, softness=.52)

    def mycelium_throne(self):
        self.broken_stem(0, -.16, .349, 1.33, '825034')
        self.broken_stem(.31, .04, .154, .69, '734932')
        self.shelves(-.057, -.12, .29, 1.49, ['af6541', '943f2d', 'c5985e'], 11, .325)
        for j in range(8):
            a = 2.4 * j
            self.rock(.69 * cos(a), .69 * sin(a), .014, .132, .087, .39,
                      5, n=9, angle=a, lean=(-.47 * cos(a), -.47 * sin(a)))
        for x, z in [(-.51, .34), (.4, .45)]:
            self.fungus(x, z, .24, .55, 'c3855d', 'parasol')
            self.buttons(x + .12, z + .14, 'e2c481', .082)

    def spore_chimney(self):
        for x, z, w, h in [(-.21, -.21, .284, 1.56), (.32, -.18, .21, 1.14),
                           (-.39, .32, .16, .87), (.19, .39, .133, .51)]:
            self.broken_stem(x, z, w, h, '93755e')
            self.shelves(x - .1 * w, z, w, h * .74, ['9e7042', 'bd874b'], 3, w * .69)
        for i in range(7):
            a = i * 2.4
            self.fungus(.61 * cos(a), .58 * sin(a), self.u(.091, .197), .105, 'b39360', 'puff', 17)

    def sulphur_shelves(self):
        for x, z, w, h in [(0, -.14, .41, 1.67), (.31, .035, .265, 1.03),
                           (-.28, .12, .226, .67), (-.36, -.27, .18, 1.31)]:
            self.crust(x, z, .019, w, w * .91, h, .73, .137)
        paints = ['c5762e', 'f2a135', 'c78b4b', 'eab658']
        self.shelves(.026, -.083, .376, 1.78, paints, 15, .354)
        self.shelves(.34, .17, .209, .92, paints, 4, .186)

    def toadstool_bridge(self):
        for side in (-1, 1):
            self.crust(.85 * side, -.12, .01, .357, .424, 1.12, .09, .14 * side)
            self.crust(1.02 * side, .27, .025, .24, .27, .59, -.35, -.15)
            self.crust(.72 * side, -.1, .86, .37, .39, .39, -.2, -.19 * side)
            self.crust(.48 * side, -.14, 1.12, .35, .29, .274, .52, -.11 * side)
        self.crust(.04, -.11, 1.24, .42, .27, .21, .2, .07)
        for x, z, y, r, h in [(-.08, -.14, 1.28, .26, .49), (.39, -.08, 1.13, .16, .36),
                               (-.76, .42, .02, .32, .7), (.63, .36, .035, .23, .53)]:
            self.fungus(x, z, r, h, 'ad5e3d', 'parasol', 28, y)
        for x, z in [(.42, .47), (-.58, .48), (1.11, -.14)]:
            self.buttons(x, z, 'c28b56', .119)

    def save(self, folder, model):
        points = np.asarray(self.points)
        faces = np.asarray(self.faces)
        # Generate the UVs in sculpt space, before fitting the colony to its mask.
        a, b, c = points[faces].transpose(1, 0, 2)
        axis = np.argmax(abs(np.cross(b-a, c-a)), axis=1)[:, None]
        slot = np.asarray(self.slots)[faces]
        x, y, z = points[faces].transpose(2, 0, 1)
        uv = np.stack((np.where(axis == 0, z, x), np.where(axis == 1, z, -y)), axis=2)
        uv *= .43 / np.max(abs(points))
        for start, end, (cx, cz, r, depth) in self.radial:
            mask = (faces >= start) & (faces < end)
            uv[mask, 0] = (x[mask] - cx) * .409 / r
            uv[mask, 1] = (z[mask] - cz) * .409 / (r * depth)
        for start, n in self.rinds:
            mask = (faces[:, 0] >= start) & (faces[:, 0] < start + 8 * n)
            row, col = np.divmod(faces[mask] - start, n)
            col[(col == 0) & (col.max(axis=1, keepdims=True) == n - 1)] = n
            uv[mask, :, 0] = .86 * (col / n - .5)
            uv[mask, :, 1] = .44 - .122 * row
        # The lower-right quadrant holds the radial gills. Leave mip gutters.
        region = np.array([0, 0, 2, 3, 2, 1, 0])[slot]
        uv = .25 + .5 * (uv.clip(-.46, .46) + np.stack((region % 2, region // 2), axis=2))

        for axis, size in [(0, self.w), (2, self.d)]:
            v = points[:, axis]
            v -= (v.max() + v.min()) / 2
            v *= .98 * size / np.ptp(v)
        points[:, 1] *= HEIGHT[self.name] / np.ptp(points[:, 1])
        a, b, c = points[faces].transpose(1, 0, 2)
        normals = np.cross(b - a, c - a)
        smooth = np.zeros_like(points)
        for j in range(3):
            np.add.at(smooth, faces[:, j], normals)
        softness, tint = np.asarray(self.soft).T
        edge = softness[faces, None]
        nn = unit(unit(normals)[:, None] * (1 - edge) + unit(smooth)[faces] * edge)
        palette = ['705b4d', '877d77', 'ffffff', 'ffffff', 'eed9bb', '8a6349', '859877']
        colors = np.array(list(map(rgb, palette)), float)[self.slots]
        for start, end, tints in self.colors:
            colors[start:end] = tints
        colors *= (tint * ambient(points, a, b, c) * (.79 + .29 * np.clip(points[:, 1] / .39, 0, 1)))[:, None]
        corners = np.concatenate((points[faces], colors[faces], nn, uv), axis=2).reshape(-1, 11)
        rows, indices = np.unique(corners, axis=0, return_inverse=True)
        return export(folder / (model + '.glb'), rows[:, :6], {'stone': indices.reshape(-1, 3)},
                      detail=(rows[:, 6:9], rows[:, 9:], MAPS))


def build(folder, model, pattern, family, grounds, recipe):
    """Build a standalone landmark using the common landmarks.py job signature."""
    if model not in MODELS:
        raise ValueError(f'Unknown fungal landmark {model}')
    scene = Colony(model, pattern)
    getattr(scene, scene.name)()
    scene.lichens()
    limit = 14_000 if scene.w == scene.d == 3 else 10_000
    if len(scene.faces) > limit:
        raise ValueError(f'{model} has {len(scene.faces)} triangles, above {limit}')
    return scene.save(folder, model)
