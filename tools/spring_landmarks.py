"""Moorland and winter landmarks. Distances are in blocked map cells, Y up."""
from math import cos, sin, tau

import numpy as np

from forest_landmarks import Forest, PREFIX
from habitats import ambient, unit
from landscapes import export, mix, rgb, shade
from ridge_landscapes import _charts
from spring_materials import textures


# Preserve the original fitted height, including the sunken ground contact.
HEIGHTS = {
    'bearberry_bank': .513, 'bramble_river_stones': .444, 'cold_spring': .497,
    'crows_nest': .614, 'frost_hollow': .488, 'heather_court': .779,
    'hoarfrost_thicket': .644, 'moorland_steps': .947, 'red_winterberries': .696,
    'sealed_spring': .641, 'snowshoe_thicket': .710, 'sootthorn_brake': .525,
    'white_antlers': 1.723, 'winter_nest': .739,
}
MODELS = {PREFIX+key for key in HEIGHTS}
POOLS = {'cold_spring', 'frost_hollow', 'sealed_spring'}
FROST = rgb('d8e6f4')


def _ray(a, r, h=0):
    return np.array([cos(a)*r, h, sin(a)*r])


class Moor(Forest):
    def __init__(self, model, pattern, ground):
        super().__init__(model, pattern, ground, None)
        self.name = model.removeprefix(PREFIX)
        self.snow = ground in ('snow', 'ice')
        self.soil = rgb('c5d5e0' if self.snow else '786748')
        self.slate = rgb('78838d' if self.snow else '8e8677')
        self.wood = rgb('88644a')
        if ground == 'lava':
            self.slate, self.soil, self.wood = map(rgb, ('6b5861', '543c36', '47332b'))

    def point(self, v, tint, uv=None):
        x, y, z = v
        return self.vertex(self.w*.5+x, self.h*.5+z, y, tint, uv)

    def apron(self):
        """Broken edge buried below the terrain. Scatter stones along two banks."""
        u, s = self.u, self.w*.5
        n = 20 if s < 1 else 48
        phase = u(0, tau)
        edge = [u(.865, .957)+.077*sin(4*tau*j/n+phase)+.064*sin(7*tau*j/n) for j in range(n)]
        prev = []
        for reach, height in [(1, -.109), (.95, .008), (.77, .05), (.41, .071), (.19, .053)]:
            row = []
            for i in range(n):
                a = i*tau/n
                r = edge[i]*s*reach/(abs(cos(a))**3.8+abs(sin(a))**3.8)**(1/3.8)
                h = height if reach == 1 else height+u(-.019, .025)+.021*sin(5*a)
                c = mix(self.soil, FROST if self.snow else self.slate, u(0, .61))
                row.append(self.point(_ray(a, r, h), shade(c, u(.97, 1.21) if self.snow else u(.79, 1.18))))
            if prev:
                self.join('ground', prev, row)
            prev = row
        for i in range(2, n):
            self.tri('ground', prev[0], prev[i], prev[i-1])
        for i in range(7 if s < 1 else 24):
            a = i*2.4 + u(-.14, .14)
            x, _, z = _ray(a, s*u(.56, .87))
            r = s*u(.039, .133)
            self.pebbles(x, z, .037, r, 2 if s < 1 else 3)

    def pebbles(self, x, z, y, r, count):
        u = self.u
        for j in range(count):
            size = r/(1+.53*j)
            stone = mix(self.slate, self.soil, u(0, .65))
            self.shoulder(x+self.w/2, z+self.h/2, y-.023, size, size*u(.54, 1.15),
                          size*u(.53, 1.16)+.025, shade(stone, u(.71, 1.28)), n=6)
            x += size*u(-1.3, 1.2)
            z += size*u(-1.1, 1.3)

    def outcrop(self, x, z, w, d, h, tilt, *, y=-.015, ice=False):
        """Raked stone with split bedding planes, a scoured crown and local drift."""
        u = self.u
        n = 13
        phase = u(0, tau)
        top = FROST if self.snow else rgb('aea890') if self.name != 'sootthorn_brake' else rgb('8b5645')
        stone = rgb('8baabb') if ice else shade(self.slate, u(.86, 1.1))
        lean = u(-.28, .34)
        groove = u(.33, .71)
        strike = [(j*tau/n+u(-.09, .09), u(.82, 1.09)) for j in range(n)]
        profile = [(0, .94), (.16, 1), (groove-.076, .92), (groove, .81),
                   (groove+.063, .91), (.84, .89), (.963, .69), (1, .34)]
        prev = []
        for t, radius in profile:
            ring = []
            for a, reach in strike:
                r = radius*reach*u(.947, 1.05)
                r *= (abs(cos(a))**4+abs(sin(a))**4)**(-.25)
                dx, dz = w*(r*cos(a)+lean*t), d*r*sin(a)
                level = t*(1+.14*cos(a+phase)+.048*sin(3*a+phase))+u(-.028, .028)
                pos = (x+dx*cos(tilt)-dz*sin(tilt), y+h*level, z+dx*sin(tilt)+dz*cos(tilt))
                snow = np.clip((t-.86)*8.4+.22*cos(a+phase), 0, 1)
                light = (.59+.51*t**.44)*u(.91, 1.12)*(.68 if t == groove else 1)
                ring.append(self.point(pos, shade(mix(stone, top, snow), light)))
            if prev:
                self.join('rock', prev, ring)
            prev = ring
        tip = self.point((x+w*lean*cos(tilt), y+1.013*h, z+w*lean*sin(tilt)), top)
        for i in range(n):
            self.tri('rock', tip, prev[i], prev[i-1])

    def spring(self):
        """Irregular banks curl below the waterline. The shallows overlap that lip."""
        u, n = self.u, 89
        sealed = self.name == 'sealed_spring'
        phase = u(0, tau)
        level = .131
        hollow = self.name == 'frost_hollow'
        # The two inlets are pinched along different axes on each spring.
        perimeter = []
        for j in range(n):
            a = tau*j/n
            channel = .87+.089*sin(3*a+phase)+.067*cos(5*a-phase)
            bank = channel+.041*sin(11*a+phase)+u(-.023, .023)
            outer = 1.46*u(.93, 1)/(abs(cos(a))**3+abs(sin(a))**3)**(1/3)
            x = (.86 if hollow else .97)*cos(a)*bank+.095*sin(2*a)
            z = (1.13 if hollow else .79)*sin(a)*bank-.092*cos(a)
            perimeter.append((np.array([x, 0, z]), _ray(a, outer), a))

        prev = []
        for t, y in [(1, -.109), (.92, .012), (.73, .072), (.51, .132), (.34, .171),
                     (.24, .182), (.16, .174), (.082, .156), (0, level), (-.042, .091)]:
            row = []
            for start, end, a in perimeter:
                rise = .033*sin(a*5+phase)+.027*cos(8*a)+.016*sin(19*a)
                p = (1-t)*start+t*end
                p[1] = y if t == 1 else y+(rise+u(-.011, .011))*sin(t*3.14)**2
                wet = min(1., max(0, (.19-t)*5.7))
                silt = mix(self.soil, self.slate, u(.01, .83))
                if self.snow:
                    silt = shade(mix(silt, FROST, u(.33, 1)), 1.13)
                row.append(self.point(p, shade(silt, (1-.55*wet)*u(.83, 1.18))))
            if prev:
                self.join('ground', prev, row)
            prev = row

        deep, pale = ((rgb('608598'), rgb('c8e3ea')) if sealed else
                      (rgb('233f4d'), rgb('97b7ad')) if self.snow else (rgb('263e42'), rgb('96c3ac')))
        prev = []
        for t in (1, .963, .914, .833, .682, .489, .271, .116):
            row = []
            for start, end, a in perimeter:
                p = start*t
                p[1] = level+.001
                edge = min(1, max(0, (t-.49)*2.1+.19*sin(6*a+5*t)))
                light = u(.97, 1.03)*(.55 if t==1 else 1)
                row.append(self.point(p, shade(mix(deep, pale, edge), light)))
            if prev:
                self.join('water', prev, row)
            prev = row
        centre = self.point((0, level+.001, 0), deep)
        for j in range(n):
            self.tri('water', centre, prev[j], prev[j-1])
        for i in range(39):
            start, end, a = perimeter[self.rng.randrange(n)]
            f = u(-.059, .16) if i%3 else u(.58, .91)
            x, _, z = (1-f)*start+f*end
            self.pebbles(x, z, .114 if f < .17 else .021, u(.061, .138), 2)
        for x, z, w, d, h, tilt in [
            (-.81, -.48, .38, .32, .33, .53), (-.99, -.14, .25, .26, .195, .45),
            (-.47, -.85, .32, .23, .27, .61), (.78, .43, .22, .18, .24, -.36),
            (.57, .68, .253, .13, .18, .73), (.31, -.73, .26, .19, .213, .19)]:
            if hollow:
                x, z = -z, -x
            self.outcrop(x, z, w, d, h*(1.46 if sealed else 1), tilt, y=.025, ice=sealed)
        if sealed:
            # Jagged blue slabs forced up into one open pressure seam.
            for x, z, w, d, h, a in [
                (-.49, .113, .211, .046, .291, -.66), (-.34, .151, .164, .084, .146, -.57),
                (-.52, -.092, .106, .054, .237, -.47), (-.18, -.173, .158, .081, .119, -.98),
                (.24, -.35, .29, .137, .223, -.39), (.089, -.311, .221, .103, .346, -.62),
                (.25, -.141, .141, .076, .13, -.64), (.01, .167, .118, .031, .059, -.817)]:
                self.outcrop(x, z, w, d, h, a, y=.111, ice=True)
        else:
            for x, z, s in [(-1.11, .26, .29), (-.86, .57, .244), (.69, -.71, .31),
                            (.98, -.43, .26), (-.07, .956, .193)]:
                if hollow:
                    x, z = -z, -x
                self.bush(x, z, .092, s, 2 if self.snow else 0, 8)

    def branch(self, path, r, tip, *, n=5, dead=False):
        """Bark follows the direction of growth along a bent, tapered branch."""
        path = np.asarray(path)
        v = unit(np.gradient(path, axis=0))
        left = np.eye(3)[np.argmin(abs(v[0]))]
        tint = rgb('b7a89c') if dead else self.wood
        rib = [self.u(.8, 1.15) for _ in range(n)]
        prev = []
        for j, p in enumerate(path):
            b = unit(np.cross(v[j], left))
            left = np.cross(b, v[j])
            t = j/(len(path)-1)
            row = []
            for i in range(n+1):
                a = tau*i/n
                radial = left*cos(a)-b*sin(a)
                radius = ((1-t)*r+t*tip)*rib[i%n]
                snow = .83*max(0, radial[1])**2 if self.snow else 0
                shade_ = mix(tint, FROST, snow)
                row.append(self.point(p+radial*radius, shade(shade_, (.71+.31*t)*rib[i%n]), (i/n, t)))
            if prev:
                for i in range(n):
                    self.tri('bark', prev[i], row[i], prev[i+1])
                    self.tri('bark', prev[i+1], row[i], row[i+1])
            prev = row
        if n > 5:
            for i in range(2, n):
                self.tri('wood', prev[0], prev[i], prev[i-1])

    def bush(self, x, z, y, size, kind, count):
        """Splayed canes carry curved sprays. Tips have open sky between them."""
        u = self.u
        base = np.array([x, y, z])
        for j in range(count):
            angle = j*2.39+u(-.35, .39)
            h = size*u(.54, 1.08)
            reach = size*u(.31, .87)
            foot = base+_ray(angle, .24*reach, -.049)
            bend = base+_ray(angle+.42, .38*reach, h*.29)
            end = base+_ray(angle, reach, h*.61)
            self.branch([foot, bend, end], size*.045, size*.013, n=4)
            slot = 3 if kind == 2 and j%5 == 0 else kind
            width = size*u(.31, .54)
            c = shade(rgb('ffedf0' if kind == 0 else 'f8ffff'), u(.93, 1.23))
            wind = u(-.4, .45)
            prev = []
            for t in (0, .55, 1):
                row = []
                for i in (-1, 0, 1):
                    p = bend + (end-bend)*t + _ray(angle+wind, t*t*h*.43, t*h*.42)
                    p += _ray(angle+tau/4+t*wind, i*width, -i*i*h*.11*t)
                    p += _ray(angle, -abs(i)*width*.36*t)
                    uv = (.25+.244*i+.5*(slot%2), .494-.488*t+.5*(slot//2))
                    row.append(self.point(p, shade(c, .5+.5*t), uv))
                if prev:
                    for k in range(2):
                        self.tri('leaves', prev[k], row[k], prev[k+1])
                        self.tri('leaves', prev[k+1], row[k], row[k+1])
                prev = row

    def snag(self, x, z, height, angle, radius):
        """Lightning-split crowns, exposed roots and long dead side branches."""
        u = self.u
        base = np.array([x, .011, z])
        stem = [base+_ray(angle+.74*sin(t*9), t*height*.22, t*height)
                for t in (0, .145, .43, .69, .86, 1)]
        self.branch(stem, radius, .12*radius, n=9, dead=True)
        for i in range(6):
            a = i*tau/6+angle+u(-.27, .32)
            self.branch([stem[1], base+_ray(a, radius*1.41, .071),
                         base+_ray(a+.53, radius*3.1, .026)], .54*radius, .012)
        for j in range(9):
            a = angle+2.4*j
            root = stem[2+j%3]
            k = height*u(.22, .39)*(1-.18*(j%3))
            fork = root+_ray(a, .62*k, k*u(.09, .49))
            end = fork+_ray(a+.48, .29*k, k*u(.36, .86))
            self.branch([root, fork, end, end+_ray(a, k*.36, k*.21)], .32*radius, .006, dead=True)
            side = fork+_ray(a-.61, k*.32, k*.49)
            self.branch([fork, side, side+_ray(a-1, .17*k, .26*k)], .17*radius, .004, dead=True)

    def stump(self, x, z, height, r):
        """A torn hollow with bark strips and a woven nest in the broken top."""
        u, n = self.u, 17
        base = np.array([x, -.025, z])
        rim = [u(.71, 1.02) for _ in range(n)]
        prev = []
        for t, w in [(0, 1.61), (.34, 1.09), (.72, .95), (1, 1), (.96, .72), (.51, .49)]:
            row = []
            for j in range(n+1):
                a = j*tau/n
                p = base+_ray(a, r*w*u(.92, 1.14), t*height*rim[j%n])
                col = rgb('473224') if w < .6 else rgb('c1a076') if w < .8 else self.wood
                row.append(self.point(p, shade(col, u(.79, 1.16)), (j/n, 1-t)))
            if prev:
                for j in range(n):
                    self.tri('bark', prev[j], row[j], prev[j+1])
                    self.tri('bark', prev[j+1], row[j], row[j+1])
            prev = row
        for j in range(2, n):
            self.tri('wood', prev[0], prev[j], prev[j-1])
        for i in range(9):
            a = i*2.39
            root = base+_ray(a, .79*r, height*.48)
            foot = base+_ray(a+.35, r*u(1.37, 2.15), .099)
            self.branch([root, foot, foot+_ray(a, .14, -.061)], .061, .016, n=6)
        for i in range(38):
            a = i*tau/13
            k = r*u(.85, 1.4)
            p = base+_ray(a, k, height*u(.86, 1.09))
            self.branch([p+_ray(a-.25*tau, r*.98, .015), p,
                         p+_ray(a+.22*tau, r*.81, u(.012, .066))], .014, .009, n=4)

    def setting(self):
        u, name = self.u, self.name
        self.apron()
        if name == 'bramble_river_stones':
            self.outcrop(-.11, -.13, .237, .184, .291, -.48)
            self.outcrop(.17, .082, .19, .136, .208, .39)
            for x, z in [(-.175, .194), (.21, -.18)]:
                self.bush(x, z, .025, .181, 1, 7)
            return
        if name == 'moorland_steps':
            for j in range(5):
                self.outcrop(-.31+j*.107, .52-j*.25, .48-j*.022, .279, .197+j*.154, -.21)
            roots = [(-.53, -.44, .367), (-.54, -.08, .37), (.59, .25, .395), (.41, .53, .34)]
        elif name == 'heather_court':
            for stone in [(.42, -.24, .26, .314, .68, -.75), (.112, -.42, .28, .26, .51, .37),
                          (-.37, .16, .296, .207, .38, -.46), (.53, .117, .26, .12, .21, -.29)]:
                self.outcrop(*stone)
            roots = [(-.53, -.36, .46), (-.22, -.29, .45), (-.56, .34, .41), (.19, .31, .479),
                     (.46, .456, .398), (-.14, .56, .343), (-.31, -.61, .325)]
        elif name in ('crows_nest', 'winter_nest'):
            self.stump(.22, -.159, .477, .196)
            if self.snow:
                self.stump(-.33, -.371, .29, .145)
                for i in range(6):
                    self.cone(u(.62, 1.49), u(1.32, 1.51), u(0, tau), u(.18, .31))
            else:
                self.outcrop(-.27, -.33, .319, .22, .257, -.6)
            roots = [(.56, .37, .33), (-.49, .24, .374), (-.46, -.09, .303)]
        elif name == 'white_antlers':
            for snag in [(-.83, .154, 1.31, 2.1, .109), (.38, -.62, 1.57, .68, .148),
                         (.73, -.32, .81, .23, .097), (-.32, .34, .86, 2.41, .101)]:
                self.snag(*snag)
            self.trunk(1.75, 2.073, -.51, 1.63, .099)
            roots = [(-.87, .61, .415), (-.42, -.73, .379), (.56, .77, .39), (.83, -.23, .414)]
        elif name == 'snowshoe_thicket':
            self.trunk(1.1, 1.38, -.41, 1.32, .126)
            self.trunk(.92, .99, -.79, 1.7, .103)
            roots = [(-.53, -.35, .491), (-.21, -.54, .52), (.464, -.39, .468),
                     (-.49, .39, .364), (.456, .263, .419)]
        elif name == 'sootthorn_brake':
            for i in range(8):
                x, _, z = _ray(2.4*i, u(.29, .61))
                self.outcrop(x, z, .15, .108, u(.17, .44), u(0, tau))
                for j in range(5):
                    a = j*2.39+.74*i
                    start = np.array([x, .053, z])
                    bend = start+_ray(a, .116, u(.08, .246))
                    tip = bend+_ray(a+.61, .14, u(.05, .169))
                    self.branch([start, bend, tip, tip+_ray(a-.3, .144, .044)], .032, .003)
                    self.branch([bend, bend+_ray(a-.84, .152, .096)], .021, .002)
            return
        else:
            if name == 'bearberry_bank':
                for block in [(-.53, .096, .158, .28, .236, -.55), (-.371, -.136, .214, .31, .346, -.37),
                              (-.21, -.19, .145, .269, .42, -.21), (.4, -.34, .184, .218, .29, -.14),
                              (.56, -.209, .134, .18, .24, .52)]:
                    self.outcrop(*block)
                roots = [(-.49, .24, .316), (-.32, .57, .289), (-.06, .23, .34), (.328, .365, .303),
                         (.57, .251, .284), (.17, -.53, .273)]
            elif name == 'hoarfrost_thicket':
                for block in [(.57, -.31, .184, .229, .49, .37), (.364, -.277, .108, .152, .292, .33),
                              (.44, -.56, .147, .105, .411, .22), (-.21, .42, .263, .17, .193, .52)]:
                    self.outcrop(*block, ice=True)
                roots = [(-.51, -.437, .454), (-.46, -.012, .477), (-.113, -.324, .417),
                         (.066, .166, .506), (.483, .357, .32), (.009, .609, .292)]
            else:
                for stone in [(-.371, -.261, .31, .34, .509, .65), (-.471, .12, .331, .21, .316, .19),
                              (.302, .321, .332, .198, .278, .21), (.125, -.41, .23, .171, .29, -.62)]:
                    self.outcrop(*stone, ice=self.ice)
                roots = [(-.21, .247, .493), (.373, -.33, .531), (.51, .087, .382),
                         (.091, -.169, .478), (-.4, .507, .355)]
        kind = (0 if name in ('heather_court', 'moorland_steps') else
                2 if name in ('red_winterberries', 'white_antlers') else 3 if self.snow else 1)
        for x, z, size in roots:
            self.bush(x, z, .041, size, kind, 12)
        # Runners and knee-high satellite clumps soften the tall bush silhouettes.
        for x, z, size in roots[::2]:
            a = u(0, tau)
            for j in range(3):
                dx, _, dz = _ray(a+1.31*j, size*u(.54, .91))
                self.bush(x+dx, z+dz, .036, size*u(.23, .49), kind, 5)

    def save(self, path):
        data = np.asarray(self.points)
        p = data[:, :3]
        for axis, width in [(0, self.w), (2, self.h)]:
            v = p[:, axis]
            v -= (v.max()+v.min())*.5
            v *= (width-.003)/np.ptp(v)
        p[:, 1] = (p[:, 1]-p[:, 1].min()) * HEIGHTS[self.name] / np.ptp(p[:, 1]) - .109
        faces = np.vstack([v for k, v in self.faces.items() if k != 'leaves'])
        sky = ambient(p, *p[faces].transpose(1, 0, 2))
        data[:, 3:] *= (.28+.72*sky)[:, None]
        tex = np.asarray(self.uv)
        rows, indices = [], {'stone': []}
        for material, triangles in self.faces.items():
            f = np.asarray(triangles)
            a, b, c = p[f].transpose(1, 0, 2)
            normal = np.cross(b-a, c-a)
            keep = np.linalg.norm(normal, axis=1) > 1e-8
            f, normal = f[keep], normal[keep]
            flat = unit(normal)
            smooth = np.zeros_like(p)
            for i in range(3):
                np.add.at(smooth, f[:, i], normal)
            normals = unit(smooth)[f]
            if material == 'rock':
                normals = unit(.39*normals+.61*flat[:, None])
            if material == 'leaves':
                uv = tex[f]
                normals = unit(.63*normals + np.array([0, .83, 0]))
            elif material == 'bark':
                uv = .024+.452*tex[f]+[0, .5]
            elif material == 'water':
                uv = .75+.145*p[f][:, :, [0, 2]]
            else:
                slot = {'rock': 0, 'stone': 0, 'ground': 0 if self.snow else 1, 'wood': 2}[material]
                uv = _charts(p[f], flat, np.full(len(f), slot), .12)
            attr = np.concatenate((data[f], normals, uv), axis=2).reshape(-1, 11)
            unique, mapping = np.unique(attr, axis=0, return_inverse=True)
            out = indices.setdefault('leaves' if material == 'leaves' else 'stone', [])
            out.extend(mapping.reshape(-1, 3)+sum(map(len, rows)))
            rows.append(unique)
        full = np.vstack(rows)
        maps = ['spring_bank_'+key for key in ('albedo', 'normal', 'orm')]
        if 'leaves' in indices:
            maps.append('spring_sprays_albedo')
        return export(path, full[:, :6], indices, detail=(full[:, 6:9], full[:, 9:], maps), cutout=.34)


def build(folder, model, pattern, family, grounds, recipe):
    scene = Moor(model, pattern, grounds)
    if scene.name in POOLS:
        scene.spring()
    else:
        scene.setting()
    cap = {1: 2000, 2: 10000, 3: 14000}[scene.w]
    assert scene.count() <= cap, (model, scene.count(), cap)
    return scene.save(folder/(model+'.glb'))
