"""Cave pillars and pressure ridges for landscapes.py. Coordinates are in blocked cells."""
from math import cos, sin, tau
import random

import numpy as np

from landscape_finish import sky_access
from terrain_formations import PROFILES


# The largest group rises behind its smaller, weathered splinters. Each
# formation follows a common bedding plane rather than a row of cell centres.
# (x, z, height, half width, azimuth)
GROUPS = {
    'cold': [(.47, .83, 1.65, .41, .4), (.58, 2.45, .54, .33, .71),
             (2.43, 2.15, 1.16, .37, -.9), (2.59, .54, .34, .27, .3)],
    'dead': [(.52, 1.9, .92, .4, -.7), (2.41, .68, 1.91, .44, -.28),
             (2.64, 1.37, 1.02, .26, -.44), (1.29, 1.46, .38, .32, .27)],
    'deep': [(.53, .59, 1.25, .34, .34), (.42, 2.42, 1.06, .37, -.3),
             (2.57, 1.24, 1.59, .36, 1.26), (2.38, 2.28, .53, .42, .94)],
    'dry': [(.61, .65, .33, .34, .5), (.43, 2.22, 1.39, .42, 1.17),
            (2.43, 1.07, 1.62, .46, .8), (2.47, 2.52, .45, .31, .75)],
    'fire': [(.54, 1.34, 1.94, .46, .52), (.48, .54, 1.08, .35, .9),
             (1.39, 1.48, .62, .35, .65), (2.43, 2.43, 1.31, .38, .51),
             (2.61, .57, .51, .28, .88)],
    'green': [(.41, .53, .83, .4, .31), (.59, 2.32, .41, .37, .88),
              (2.53, .86, 1.72, .46, 1.18), (2.36, 2.45, .79, .37, .55)],
    'moor': [(.49, 2.38, 1.68, .43, .69), (1.08, 1.59, .84, .39, -.13),
             (1.85, 1.47, .62, .34, -.03), (2.47, .49, 1.26, .4, .41)],
    'wet': [(.47, 1.67, 1.28, .41, -.41), (.42, .48, .54, .25, 1.1),
            (2.45, 2.46, 1.81, .39, -.68), (2.57, .59, .82, .42, -.85)],
    'large_dry': [(.52, 1.09, 1.55, .46, .98), (.39, 2.31, .83, .34, .96),
                  (1.42, 2.45, .4, .37, .35), (2.08, 1.39, .6, .32, .51),
                  (2.62, .57, 1.19, .56, .26), (3.53, 2.18, 1.76, .46, .17)],
    'large_cold': [(.44, .64, .79, .31, -.33), (.65, 2.11, 1.77, .59, .42),
                   (1.23, 2.55, .69, .31, .66), (2.59, .59, 1.54, .56, .67),
                   (3.55, 1.03, .85, .32, .37), (3.46, 2.55, .64, .37, .47)],
}

# Centre, breadth, rise and whether the arch crosses the z axis. Natural spans meet
# real supporting walls at each end. The surrounding terrace stays low.
ARCHES = {
    'green': (1.48, 1.51, 2.03, 1.28, False),
    'deep': (.5, 1.49, 1.94, 1.36, True),
    'wet': (2.48, 1.55, 1.91, 1.13, True),
    'dry': (1.5, 1.49, 2.08, .82, False),
    'large_cold': (1.87, 1.53, 2.54, 1.39, False),
    'large_dry': (2.93, .64, 1.54, 1.06, False),
}

BREAKS = {
    **PROFILES,
    'karst': [(0, 1), (.24, .81), (.46, .58), (.58, .62), (.65, .81),
              (.84, .86), (.88, .69), (.93, .72), (1, .41)],
    'serac': [(0, 1), (.2, .92), (.64, .79), (.84, .77), (.97, .68), (1, .34)],
    'prism': [(0, 1), (.53, .9), (.77, 1), (.85, .79), (1, .034)],
    'scree': [(0, .87), (.46, 1), (1, .55)],
}


def _unit(a):
    return a / np.maximum(1e-12, np.linalg.norm(a, axis=-1, keepdims=True))


class Outcrop:
    def __init__(self, stem, pattern, biome):
        self.u = random.Random(stem).uniform
        self.ice = stem.startswith('scenery_ice_ridge_')
        self.large = '_large_' in stem
        self.crystals = stem.endswith('_crystals')
        self.family = ('large_' if self.large else '') + biome
        self.biome = biome
        rows = pattern.split('/')
        self.w, self.d = len(rows[0]), len(rows)
        self.cells = [(i, j) for j, row in enumerate(rows) for i, t in enumerate(row) if t == 'B']
        self.points, self.faces, self.tint, self.zones = [], [], [], []
        self.projections = []
        # A convex span must fit in a solid subrectangle of a concave mask.
        # Test whole lobes, never clamp separate corners across a walkable notch.
        self.rectangles = []
        for i, j in self.cells:
            for a, b in self.cells:
                if a >= i and b >= j and all((x, z) in self.cells for x in range(i, a+1) for z in range(j, b+1)):
                    self.rectangles.append((i+.014, j+.014, a+.986, b+.986))

    def fit(self, p):
        lo = p[:, [0, 2]].min(axis=0)
        hi = p[:, [0, 2]].max(axis=0)
        x, z = (lo + hi) / 2
        w, d = (hi - lo) / 2
        best = None
        for a, b, c, e in self.rectangles:
            if a <= x-w and c >= x+w and b <= z-d and e >= z+d:
                return
            width, depth = min(w, (c-a)/2), min(d, (e-b)/2)
            cx, cz = min(max(x, a+width), c-width), min(max(z, b+depth), e-depth)
            cost = (cx-x)**2 + (cz-z)**2 + 2*((width-w)**2 + (depth-d)**2)
            if best is None or cost < best[0]:
                best = (cost, cx, cz, width, depth)
        _, cx, cz, width, depth = best
        p[:, 0] = (p[:, 0]-x) * width/w + cx
        p[:, 2] = (p[:, 2]-z) * depth/d + cz

    def shell(self, rings, tint, zone, closed=False):
        points = np.asarray(rings).reshape(-1, 3)
        self.fit(points)
        base, n = len(self.points), len(rings[0])
        self.points.extend(points)
        self.tint.extend([tint] * len(points))
        self.zones.extend([zone] * len(points))
        for i in range(len(rings)-1):
            for j in range(n):
                a = base + i*n + j
                b = base + i*n + (j+1) % n
                self.faces.extend(((a, a+n, b), (b, a+n, b+n)))
        top = base + n * (len(rings)-1)
        for j in range(1, n-1):
            self.faces.append((top, top+j+1, top+j))
            if closed:
                self.faces.append((base, base+j, base+j+1))
        self.projections.append((base, len(self.points)))

    def slab(self, x, z, w, d, h, angle, kind, lean=0, *, n=11, y=-.015, tint=None):
        """Chipped cross sections following a tilted, wandering fracture plane."""
        u = self.u
        phase = u(0, tau)
        sharp = kind in ('prism', 'serac', 'fin')
        square = .98 if kind == 'prism' else u(.58, .84)
        edge = u(.032, .077) if sharp else u(.107, .184)
        corners = []
        for j in range(n):
            a = tau * (j + u(-.14, .14)) / n + phase
            r = u(1-edge, 1+edge)
            c, s = cos(a), sin(a)
            corners.append((r * c * abs(c)**(square-1), r * s * abs(s)**(square-1), u(-.063, .063)))
        tilt = u(-.22, .21)
        rings = []
        for t, width in BREAKS[kind]:
            ring = []
            for a, b, chip in corners:
                wander = .042 * sin(7*t+phase+2*b)
                k = width * (1 + u(-.037, .034))
                dx = w * (a*k + wander) + lean*t
                dz = d * (b*k + .088*sin(4*t+phase))
                height = h*t*(1 + tilt*a + chip + .041*sin(3*b+4*t))
                ring.append((x + dx*cos(angle) - dz*sin(angle), y + height,
                             z + dz*cos(angle) + dx*sin(angle)))
            rings.append(ring)
        tone = tint or (u(.81, 1.09),) * 3
        self.shell(rings, tone, 0 if kind == 'scree' else 1, closed=y > .047)

    def terrace(self):
        """Bury the skirt around every exposed border and leave fissures between the pillars."""
        grid = {}
        n = 8
        phase = self.u(0, tau)
        edge = {}
        for i, j in self.cells:
            for a in range(i*n, (i+1)*n+1):
                for b in range(j*n, (j+1)*n+1):
                    if a % n and b % n:
                        continue
                    inside = [(u, v) for u in (-1, 1) for v in (-1, 1)
                              if ((2*a+u)//(2*n), (2*b+v)//(2*n)) in self.cells]
                    if len(inside) < 4:
                        # Pull the skirt back from the edge. Convex corners
                        # lose more material, while notches remain open.
                        retreat = .137 if len(inside) == 1 else .072
                        r = retreat * (1 + .39*sin(2.4*a+5*b+phase) + .36*cos(.7*a-.4*b))
                        edge[a, b] = np.mean(inside, axis=0)*r
        original = []
        for i, j in self.cells:
            for a in range(i*n, (i+1)*n+1):
                for b in range(j*n, (j+1)*n+1):
                    if (a, b) not in grid:
                        x, z = a/n, b/n
                        border = (a, b) in edge
                        if a % n:
                            x += self.u(-.21, .21)/n
                        if b % n:
                            z += self.u(-.21, .21)/n
                        original.append((x, z))
                        if border:
                            dx, dz = edge[a, b]
                            x += dx
                            z += dz
                        else:
                            for k, l in ((a-1, b), (a+1, b), (a, b-1), (a, b+1)):
                                if (k, l) in edge:
                                    dx, dz = edge[k, l]
                                    x += .43*dx
                                    z += .43*dz
                        gap = abs(sin(3*x + 1.4*z + .77*sin(4*z+phase) + phase))
                        h = -.049 if border else .017 + .078*gap + self.u(-.018, .027)
                        grid[a, b] = len(self.points)
                        self.points.append((x, h, z))
                        self.tint.append((.61+.36*gap,)*3)
                        self.zones.append(0)
                    if a > i*n and b > j*n:
                        p, q, r, s = grid[a-1, b-1], grid[a-1, b], grid[a, b], grid[a, b-1]
                        self.faces.extend(((p, q, r), (p, r, s)))
        # Relax sharp bends towards their original grid until each triangle
        # faces up. Shared corners move together, so no cracks can open.
        original = np.asarray(original)
        p = np.asarray(self.points)
        f = np.asarray(self.faces)
        while True:
            a, b, c = p[f].transpose(1, 0, 2)
            folded = np.cross(b-a, c-a)[:, 1] < .001
            if not np.any(folded):
                break
            ids = np.unique(f[folded])
            p[ids[:, None], [0, 2]] = (p[ids[:, None], [0, 2]] + original[ids]) * .5
        self.points = list(p)
        self.projections.append((0, len(self.points)))

    def rubble(self):
        """Angular aprons and nested chips follow the base rather than a perimeter ring."""
        u = self.u
        for i, j in self.cells:
            for k in range(5):
                x, z = i+u(.17, .83), j+u(.16, .84)
                a, r = u(0, tau), u(.093, .247)
                self.slab(x, z, r, r*u(.49, .85), r*u(.81, 1.68), a, 'block', n=7)
                for l in range(4):
                    t = a + 2.4*l
                    scale = r*u(.23, .6)
                    self.slab(i+min(.86, max(.14, x-i+r*cos(t))), j+min(.86, max(.14, z-j+r*sin(t))),
                              scale, scale*.64, .122+scale*.67,
                              a + u(-.78, .67), 'scree', n=5)

    def arch(self, x, z, span, rise, across):
        """A continuous broken arch with a narrow waist and an irregular soffit."""
        u = self.u
        rings = []
        for i in range(19):
            t = i/18
            a = np.pi*t
            along = -.47*span*cos(a)
            radius = .244 + .09*cos(2*a) + .042*sin(5*a) + u(-.043, .048)
            ring = []
            for j in range(13):
                b = j*tau/13
                layer = (1 + u(-.09, .09)) * radius * cos(b)
                dx = along + layer*cos(a)
                dz = .321*sin(b)*u(.85, 1.1) + .084*sin(4*a)
                h = rise*sin(a)**.86 - layer*sin(a) + .107*sin(4*a) + u(-.085, .047)
                ring.append((x-dz, h, z+dx) if across else (x+dx, h, z+dz))
            rings.append(ring)
        self.shell(rings, (.98,)*3, 1)
        for j in range(7):
            a = (5+j*1.3)*np.pi/18
            start = -.47*span*cos(a)
            h = rise*sin(a)**.86 + .107*sin(4*a)
            cx, cz = (x, z+start) if across else (x+start, z)
            self.slab(cx, cz, u(.13, .31), u(.11, .26), u(.19, .39), u(0, tau), 'block', n=8, y=h-.046)

    def cluster(self, x, z, h, r, a, kind):
        u = self.u
        lean = r*u(-.33, .39)
        self.slab(x, z, r, r*.82, h, a, kind, lean, n=14)
        for j in range(6):
            t = a + 2.4*j
            w = r*u(.27, .6)
            size = h * u(.23, .93)
            shape = 'shale' if j % 3 == 0 else ('fin' if j % 3 == 1 else 'strata')
            self.slab(x + .68*r*cos(t), z + .68*r*sin(t), w, w*.64, size, a+u(-.27, .31),
                      shape, lean*size/h, n=9)

    def veins(self):
        """Crystals grow in inclined fans along a line of exposed host rock."""
        u = self.u
        hot = self.biome == 'fire'
        tint = (.95, .81, .73) if hot else (.66, .92, .99)
        groups = [(.43, .72, 1.63), (.48, 2.27, .79), (2.41, 1.36, 1.29), (2.59, 2.46, .67)]
        for i, (x, z, h) in enumerate(groups):
            if hot:
                x, z = 3-x, 3-z
            self.cluster(x, z, .45*h, .38, i*.92, 'shale')
            for j in range(10):
                a = i + tau * j / 10
                r = u(.077, .143)
                width = .185 if j == 0 else r
                splay = .15 if j == 0 else u(.22, .58)
                color = tuple(c*u(.89, 1.08) for c in tint)
                self.slab(x + .16*cos(a), z + .16*sin(a), width, width*.86, h*(1 if not j else u(.36, .82)),
                          a, 'prism', splay, n=6, tint=color)

    def ridge(self):
        """Inclined seracs split from the same shelf, with a low transverse saddle."""
        u = self.u
        groups = [(.53, .49, .37), (1.38, .64, .86), (2.32, .52, 1.36), (2.57, 1.37, .79),
                  (3.48, 1.58, .53)]
        if self.large:
            groups += [(3.88, 2.54, 1.09), (4.6, 1.57, .64)]
        else:
            groups[1:4] = [(1.29, .59, .58), (1.67, 1.37, 1.34), (2.5, .76, .86)]
        for i, (x, z, h) in enumerate(groups):
            angle = u(-.91, -.51) if self.large else u(.27, .69)
            for j in range(7):
                offset = (j-3)*.153
                size = h*(1-.18*abs(j-3))*u(.89, 1.04)
                self.slab(x + cos(angle)*offset, z + sin(angle)*offset,
                          u(.081, .179), u(.31, .48), size, angle+u(-.21, .24), 'serac',
                          size*(.36 if i % 3 else -.28), n=12, tint=(.81, .95, 1.04))

    def compose(self):
        self.terrace()
        if self.ice:
            self.ridge()
        elif self.crystals:
            self.veins()
        else:
            if self.family in ARCHES:
                self.arch(*ARCHES[self.family])
            shapes = {'green': 'karst', 'cold': 'fin', 'dead': 'ridge', 'deep': 'strata',
                      'fire': 'pillar', 'wet': 'karst', 'moor': 'shale', 'dry': 'mushroom'}
            for i, group in enumerate(GROUPS[self.family]):
                self.cluster(*group, shapes[self.biome] if i % 3 != 1 else 'shale')
        self.rubble()

    def save(self, path, export):
        p = np.asarray(self.points)
        p -= [self.w/2, 0, self.d/2]
        height = 1.32 if self.ice else (1.77 if self.large else 1.71)
        p[:, 1] *= height / np.ptp(p[:, 1])
        f = np.asarray(self.faces)
        a, b, c = p[f].transpose(1, 0, 2)
        normals = np.cross(b-a, c-a)
        flat = _unit(normals)
        # Share corners within each projection, but keep the breaks at the
        # dominant face of a cleaved edge. This leaves room for LOD reductions.
        axis = np.argmax(abs(flat), axis=1)[:, None]
        side = np.take_along_axis(flat, axis, axis=1) < 0
        group = f + (axis + 3*side)*len(p)
        smooth = np.zeros((len(p)*6, 3))
        for i in range(3):
            np.add.at(smooth, group[:, i], normals)
        n = _unit(smooth)[group]
        x, y, z = p.T
        fault = np.sin(12*x - 7*z + .93*np.sin(6*y))
        planes = np.sin(17*y + 2.4*x - 3.2*z + .7*fault)
        cover = np.clip(y * 2.6, 0, 1)
        exposure = .45 + .55 * sky_access(p, f)
        tone = (.87 + .16*cover + .074*fault + .071*planes) * exposure
        tint = np.asarray(self.tint) * tone[:, None] * 255

        # Project each face onto the least foreshortened plane. Adjacent
        # faces retain a continuous projection until the slope changes axis.
        local = np.empty_like(p)
        for start, end in self.projections:
            v = p[start:end]
            local[start:end] = (v - (v.min(axis=0)+v.max(axis=0))/2) * min(.225, .464/np.ptp(v, axis=0).max())
        x, y, z = local[f].transpose(2, 0, 1)
        uv = np.stack((np.where(axis == 0, z, x), np.where(axis == 1, z, -y)), axis=2)
        # Snow, moss and mineral stains follow shelf exposure. No special
        # pigment is baked into the nine biome bindings of the shared span.
        zone = np.asarray(self.zones)[f[:, 0]]
        caps = (zone == 1) & (flat[:, 1] > .62 + .18*fault[f].mean(axis=1))
        zone[caps] = 2
        uv += .25 + .5 * np.stack((zone % 2, zone // 2), axis=1)[:, None, :]
        corners = np.concatenate((p[f], tint[f], n, uv), axis=2).reshape(-1, 11)
        rows, indices = np.unique(corners, axis=0, return_inverse=True)
        maps = ('crag_' + self.biome + ('_crystals' if self.crystals else ''), 'crag_normal', 'crag_orm')
        return export(path, rows[:, :6], {'stone': indices.reshape(-1, 3)},
                      detail=(rows[:, 6:9], rows[:, 9:], maps))


def build(path, pattern, biome, export):
    scene = Outcrop(path.stem, pattern, biome)
    scene.compose()
    return scene.save(path, export)
