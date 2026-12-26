"""Rooted woodland groups for landmarks.py. Coordinates are in map cells.

The shared opaque atlas covers stone and frost, soil, dark timber and birch.
One two-sided cutout surface per group keeps gaps between individual sprays.
"""
import random
from math import cos, sin, tau, pi

import numpy as np
from PIL import Image

from habitats import ambient, unit
from landscapes import ROOT, export, mix, rgb, shade
from landmark_broadleaves import broadleaf
from landmark_firs import fir


# Hand-placed tree groups. Each tuple gives the root, leader height and crown
# radius in cells. Leave a view from the south into the stonework or clearing.
GROUPS = {
    'broken_causeway': ('birch', [(.55, .52, 1.94, .51), (2.37, 1.16, 1.37, .44)]),
    'crowberry_verge': ('willow', [(.88, 1.24, 1.74, .74), (2.14, 1.75, 1.14, .57)]),
    'dwarf_birch_grove': ('birch', [(.68, 1.21, 1.02, .45), (1.1, 1.87, 1.33, .61),
                                    (1.29, .72, 1.14, .49), (2.2, 1.0, 1.42, .61), (2.34, 2.14, .88, .43)]),
    'fallen_giants': ('birch', [(.56, .58, 1.43, .46), (1.12, .48, .85, .29), (1.51, 1.3, 1.08, .39)]),
    'icebound_willow': ('willow', [(1.37, 1.44, 1.59, .93)]),
    'rime_birches': ('birch', [(.65, 1.73, 1.16, .43), (1.26, 1.4, 1.74, .62),
                               (1.66, .64, 1.28, .53), (2.21, 2.11, 1.47, .54)]),
    'rime_shrine': ('birch', [(1.03, .71, 1.75, .68)]),
    'rimefall_hollow': ('willow', [(1.04, .94, 2.22, .82), (2.25, 1.77, 1.44, .54)]),
    'scarlet_hollow': ('birch', [(.96, 1.48, 1.94, .68), (1.85, 1.02, 1.61, .58)]),
    'snowbank_willows': ('willow', [(.7, 1.46, 1.07, .51), (1.52, .91, 1.45, .68), (2.05, 2.12, 1.16, .63)]),
    'willow_ring': ('willow', [(1.43, 1.41, 2.07, .94)]),
    'windbent_willows': ('willow', [(.81, 1.42, 1.13, .57), (1.85, .87, 1.47, .7), (2.12, 2.04, .93, .57)]),
    'windthrow_hollow': ('willow', [(1.94, .78, 1.85, .73)]),
    'evergreen_circle': ('spruce', [(1.49, 1.46, 1.87, .81)]),
    'frosted_spruce_ridge': ('spruce', [(.61, 1.22, .92, .37), (1.22, .84, 1.67, .55), (2.29, 1.13, 1.24, .45)]),
    'glittering_escarpment': ('fir', [(1.72, 1.12, 2.06, .69)]),
    'pale_sentinels': ('fir', [(.61, 1.12, 1.76, .52), (1.49, 1.31, .97, .35)]),
    'pine_nursery': ('pine', [(.5, 1.35, 1.26, .34), (.92, .6, .99, .33), (1.39, 1.21, 1.68, .47),
                               (.93, 2.16, .87, .31), (1.73, 2.28, .72, .29), (2.29, .9, 1.44, .4), (2.35, 1.75, 1.07, .35)]),
    'pinecone_field': ('pine', [(.72, .92, 2.14, .61), (1.54, 1.1, 1.22, .39)]),
    'sheltered_copse': ('fir', [(.82, 1.69, 1.33, .5), (1.45, 1.01, 1.83, .67), (2.2, 1.47, 1.05, .49)]),
    'snow_bridge': ('spruce', [(.52, 1.18, 1.25, .48), (2.37, .73, 1.91, .54)]),
    'snowbound_fir': ('fir', [(1.36, 1.59, 1.85, .86)]),
    'stranded_firs': ('fir', [(.68, 1.43, 1.12, .47), (1.41, 1.14, 1.84, .67), (2.19, 1.94, 1.29, .53)]),
    'whitewood_stand': ('spruce', [(.71, 1.76, 1.32, .51), (1.09, .81, 1.17, .42), (1.56, 1.34, 1.69, .58),
                                   (2.29, 1.73, 1.27, .45), (1.86, 2.31, .91, .39)]),
}
PREFIX = 'scenery_landmark_'
MODELS = {PREFIX+name for name in GROUPS}


def textures(folder):
    assets = ROOT / 'src/Godot/EternalWars.Godot.Assets'
    nature = assets / 'models/nature/textures'
    terrain = assets / 'textures/terrain'
    rng = np.random.default_rng(74623)

    def save(name, pixels):
        Image.fromarray(pixels.clip(0, 255).astype('u1')).save(folder / (name + '.png'))

    def sample(path, mode='L', size=512):
        with Image.open(path) as source:
            return np.array(source.convert(mode).resize((size, size), Image.Resampling.LANCZOS), float)

    def grain(path):
        a = sample(path)
        return (a-a.mean()) / max(a.std(), 1)

    # Share photographic grain across seasons. Broad mineral veins read at
    # travel distance, finer relief catches low grazing light close up.
    rock = grain(terrain/'cliff.png')*.7 + grain(terrain/'rock.png')*.54
    soil = grain(terrain/'forest_floor.png')*.74 + grain(terrain/'rocky_ground.png')*.42
    bark = grain(nature/'tree_black_spruce_bark_albedo.png')
    birch = grain(nature/'tree_silver_birch_bark_albedo.png')
    colour, normal, packed = [], [], []
    for field, base, gain, relief in [(rock, 218, 29, .23), (soil, 185, 46, .33),
                                      (bark, 198, 43, .30), (birch, 212, 41, .21)]:
        field += rng.normal(0, .085, field.shape)
        tone = base + gain*field
        colour.append(np.stack((tone, tone, tone*.99), axis=2))
        dy, dx = np.gradient(field*relief)
        normal.append(127.5*(1+unit(np.stack((-dx, dy, np.ones_like(dx)), axis=2))))
        packed.append(np.stack((244+field*14, 215+field*14, np.zeros_like(field)), axis=2))

    def atlas(parts):
        return np.vstack((np.hstack(parts[:2]), np.hstack(parts[2:])))

    for suffix, layers in [('albedo', colour), ('normal', normal), ('orm', packed)]:
        save('forest_bed_'+suffix, atlas(layers))

    # Keep the original silhouettes. Rime settles in patches along the
    # younger tips and leaves the protected interior darker.
    def spray(species, tint, frost):
        a = sample(nature/f'tree_{species}_leaves_albedo.png', 'RGBA')
        ink = a[:, :, :3]
        mean = ink[a[:, :, 3] >= 100].mean(axis=0)
        ink[:] = tint + (ink-mean)*.97
        cloud = Image.fromarray(rng.normal(size=(24, 24)).astype('f')).resize((512, 512))
        strength = np.asarray(cloud)*.25 + .55 - np.arange(512)[:, None]/900 + rock*.08
        snow = np.clip(strength, 0, .93)[:, :, None]*frost
        ink[:] += (np.array([219, 231, 236])-ink)*snow
        # A spray occupies only a few pixels in the crown. Open gaps between
        # shoots large enough to survive a mip change. Follow the needle fans
        # or trailing willow strands and leave a continuous central stem.
        y, x = np.indices(a.shape[:2])/512
        offset = abs(x-.5)
        if species == 'bristlecone_pine':
            along = y+.68*offset+.016*rock
            gaps = .8*np.sin(2*tau*(8*along+.35*np.sin(18*offset)))
        elif species == 'white_willow':
            gaps = .85*np.sin(tau*(24*x+1.9*y+.33*np.sin(y*12+6*x)))
        else:
            gaps = .72*np.sin(tau*(15*x-11*y+np.cos(21*y)))
        field = .7*np.asarray(cloud)+.28*rock+gaps
        ink *= (1+.16*np.asarray(cloud))[:, :, None]
        a[:, :, 3] *= np.clip(1+(1.04-field)*4+np.maximum(0, .052-offset)*170, 0, 1)
        return a

    save('forest_needles_albedo', spray('bristlecone_pine', [65, 92, 82], .42))
    save('forest_boughs_albedo', atlas([
        spray(species, tint, frost) for frost in (0, 1)
        for species, tint in [('mountain_birch', [132, 145, 85]), ('white_willow', [118, 139, 94])]]))


class Forest:
    def __init__(self, model, pattern, ground, species):
        self.rng = random.Random(model)
        self.u = self.rng.uniform
        rows = pattern.split('/')
        assert all(set(row) == {'B'} and len(row) == len(rows[0]) for row in rows)
        self.w, self.h = len(rows[0]), len(rows)
        self.snow = ground != 'stone-circles'
        self.ice = ground == 'ice'
        self.species = species
        self.points, self.uv, self.faces = [], [], {}

    def vertex(self, x, z, y, color, uv=None):
        self.points.append((x-self.w/2, y, z-self.h/2, *color))
        self.uv.append(uv if uv is not None else (0, 0))
        return len(self.points)-1

    def tri(self, material, a, b, c):
        self.faces.setdefault(material, []).append((a, b, c))

    def count(self):
        return sum(map(len, self.faces.values()))

    def join(self, material, prev, cur):
        for i in range(len(cur)):
            self.tri(material, prev[i-1], cur[i-1], prev[i])
            self.tri(material, prev[i], cur[i-1], cur[i])

    def shoulder(self, x, z, y, w, d, h, color, *, drift=False, n=8, ordered=False):
        """A weathered block with broken bevels and a windward crust."""
        phase = self.u(0, tau)
        tilt = self.u(-.21, .22)
        contour = [(phase+j*tau/n, self.u(.8, 1.12)) for j in range(n)]
        if ordered:
            contour = [(pi/8+j*tau/n, self.u(.92, 1.04)) for j in range(n)]
        profile = [(0, 1, .43), (.23, 1.03, .74), (.64, .94, .84), (.86, .86, 1.06), (1, .54, 1.14)]
        if n <= 6:
            profile = [(0, 1, .5), (.72, .85, .94), (1, .44, 1.14)]
        if drift:
            profile.extend([(1.02, .78, .82), (1.08, .52, 1.1)])
        prev = []
        for t, radius, value in profile:
            ring = []
            for a, reach in contour:
                r = radius*reach*self.u(.94, 1.06)
                style = rgb('dfe8ef') if t>1 else color
                dx, dz = cos(a), sin(a)
                if ordered:
                    dx, dz = np.sign(dx)*abs(dx)**.36, np.sign(dz)*abs(dz)**.36
                up = h*t + min(w, h)*(.21*sin(a+phase)+self.u(-.07, .07))
                ring.append(self.vertex(x+w*(r*dx+tilt*t), z+d*r*dz, y+up,
                                        shade(style, value*self.u(.88, 1.1))))
            if prev:
                self.join('stone' if t>1 else 'rock', prev, ring)
            prev = ring
        for j in range(2, n):
            self.tri('stone' if drift else 'rock', prev[0], prev[j], prev[j-1])

    def bed(self):
        """Ground feathers into the map. Group scree near bare patches."""
        w, d = self.w*.49, self.h*.49
        u = self.u
        base = rgb('9cb6c5' if self.ice else 'd8e2eb' if self.snow else '837c56')
        soil = rgb('657a83' if self.snow else '554b3c')
        phase = u(0, tau)
        prev = []
        for radius, level in [(1, -.066), (.9, .004), (.81, .052), (.64, .074), (.43, .08), (.21, .085), (.025, .09)]:
            ring = []
            for j in range(39):
                a = j*tau/39
                r = radius*(.91+.088*sin(5*a+phase)+.059*sin(13*a))
                light = (.87 + .14*sin(3*a+phase+4*r) + u(-.12, .1))*min(1.0, 3.4-3*r)
                ring.append(self.vertex(self.w*.5+w*r*cos(a), self.h*.5+d*r*sin(a),
                                        level+u(-.025, .024), shade(mix(soil, base, min(1, (1-r)*4)), light)))
            if prev:
                self.join('stone' if self.snow else 'soil', prev, ring)
            prev = ring
        for j in range(2, len(prev)):
            self.tri('stone' if self.snow else 'soil', prev[0], prev[j], prev[j-1])
        for j in range(14):
            a, r = j*2.4, u(.56, .82)
            x, z = self.w*.5+w*r*cos(a), self.h*.5+d*r*sin(a)
            size = u(.064, .186)
            for i in range(3):
                k = size / (1+i*.84)
                col = mix(soil, base, u(.13, .7))
                self.shoulder(x, z, -.006, k*1.14, k*.82, k*u(.57, 1.1)+.076, col,
                              drift=self.snow and i==0, n=5)
                x += k*cos(a+1.9)
                z += k*sin(a+1.9)

    def thicket(self, x, z, berries=False):
        """Brambles with bent leaf blades and sparse hips below the canopy."""
        u = self.u
        y = .055
        leaf = rgb('526458' if self.snow else '777845')
        for i in range(10):
            a = i*2.4
            r, h = u(.055, .27), u(.12, .31)
            c, s = cos(a), sin(a)
            tip = (x+c*r*.88, z+s*r*.88, y+h*.86)
            lo = self.vertex(x, z, y, rgb('352823'))
            for j in range(3):
                f = .42+j*.23
                p, q, b = x+c*r*f, z+s*r*f, y+h*f
                size = u(.035, .068)
                side = (1 if j%2 else -1)*size
                mid = self.vertex(p, q, b, rgb('856349'))
                right = self.vertex(p+.014*s, q-.014*c, b, rgb('583926'))
                end = self.vertex(p+c*size-s*side, q+s*size+c*side, b+.061, shade(leaf, 1.3))
                left = self.vertex(p+s*size*.6, q-c*size*.6, b+.022, shade(leaf, .79))
                for a0, a1, a2 in [(lo, mid, right), (left, mid, end)]:
                    self.tri('soil', a0, a1, a2)
                    self.tri('soil', a2, a1, a0)
                lo = mid
            if berries and i%2 == 0:
                self.shoulder(*tip, .033, .031, .05, rgb('bd3824' if self.snow else '45354e'), n=5)

    def trunk(self, x, z, angle, length, radius):
        """A fallen bole with a splintered end and a strip of exposed heartwood."""
        c, s = cos(angle), sin(angle)
        edge = [self.u(.87, 1.07) for _ in range(9)]
        for i, t in enumerate([0, .08, .42, .77, 1]):
            row = []
            for k in range(10):
                a = k*tau/9
                r = radius*(1.22-.61*t)*edge[k%9]
                b = r*cos(a)+.045*sin(t*4)
                u = (t-.5)*length + (.09*sin(11*a) if t==1 else 0)
                tint = rgb('ccac79' if k in (2, 3) else '795235')
                row.append(self.vertex(x+c*u-s*b, z+s*u+c*b, .053+r*(1+sin(a)),
                                       shade(tint, .85+.25*sin(a)), (k/9, t)))
            if i:
                for j in range(9):
                    self.tri('bark', prev[j], row[j], prev[j+1])
                    self.tri('bark', prev[j+1], row[j], row[j+1])
            if t in (0, 1):
                for j in range(2, 9):
                    self.tri('rock', row[0], row[j-1+int(t)], row[j-int(t)])
            prev = row

    def cone(self, x, z, angle, scale):
        """A fallen pine cone with five offset whorls of open scales."""
        c, s = cos(angle), sin(angle)
        def point(t, a, r, color):
            u, v = (t-.5)*scale, r*scale*cos(a)
            return self.vertex(x+c*u-s*v, z+s*u+c*v, .092+scale*(r*sin(a)+t*.1), rgb(color))
        prev = []
        for i in range(6):
            t = i*.2
            ring = [point(t, j*tau/6, .055+.105*sin(t*pi), '553621') for j in range(6)]
            if prev:
                # The rings advance along the horizontal axis.
                self.join('stone', prev, ring)
                for j in range(6):
                    a = (j-.5)*tau/6
                    tip = point(t+.056, a+.18*sin(4*i), .135+.127*sin(t*pi), 'ae8254')
                    self.tri('rock', prev[j-1], tip, prev[j])
                    self.tri('rock', prev[j], tip, ring[j])
            prev = ring

    def setting(self, name):
        u, rock = self.u, self.shoulder
        granite = rgb('827c70' if not self.snow else '879198')
        frost = rgb('98bac9')
        if name in ('evergreen_circle', 'willow_ring'):
            for j in range(7):
                a = j*tau/7+.04
                rock(1.5+1.12*cos(a), 1.5+1.1*sin(a), .016, .17, .14,
                     u(.36, .91) if j!=2 else .25, granite, drift=self.snow, ordered=True)
        elif name in ('rime_shrine', 'snow_bridge'):
            # Two tilted uprights and a split lintel, clear of the tree roots.
            z = 1.03 if self.snow else 1.9
            for sign in (-1, 1):
                rock(1.5+sign*.58, z, -.02, .22, .31, .87, granite, drift=self.snow, ordered=True)
                rock(1.5+sign*.73, z+.13, .012, .29, .26, .32, granite, drift=self.snow)
            rock(1.48, z, .73, .92, .4, .37, granite, drift=self.snow, ordered=True)
        elif name == 'windthrow_hollow':
            for log in [(1.37, 1.48, .17, 2.45, .11), (.81, .95, -.82, 1.38, .14),
                        (1.66, 1.22, -.57, 1.86, .085), (1.17, .86, 1.21, 1.41, .075)]:
                self.trunk(*log)
        elif name == 'broken_causeway':
            for j in range(7):
                x = .4+j*.36
                rock(x, 1.63-.43*x, -.02, .21, u(.24, .45), u(.18, .38), granite, ordered=True)
        elif name in ('frosted_spruce_ridge', 'glittering_escarpment', 'pale_sentinels', 'fallen_giants'):
            for j in range(6):
                x = (j+.5)*self.w/6
                h = .46+.5*sin(j*.92+.23)**2
                z = .44
                if name == 'pale_sentinels':
                    h = (1.37, .88, .22, .35, 2.08, .67)[j]
                elif name == 'fallen_giants':
                    h *= .48
                    z = 1.65-.13*j
                elif name == 'glittering_escarpment':
                    h *= 1.38
                rock(x, z, -.012, .27, .33, h, granite, drift=self.snow)
                rock(x+.09, z+.16, .01, .21, .29, h*.49, granite, drift=self.snow)
        elif name in ('whitewood_stand', 'snowbank_willows') or self.ice:
            for j in range(6):
                a = j*tau/6
                x, z = 1.5+1.05*cos(a), 1.5+.96*sin(a)
                for k in range(3):
                    rock(x+u(-.15, .15), z+u(-.12, .12), 0, .15, .17,
                         u(.22, .71)/(1+k*.7), frost, n=6, drift=k==0)
            if name == 'rimefall_hollow':
                rock(1.47, 1.82, .05, .64, .48, .083, rgb('42737c'), n=18)
        elif name in ('pine_nursery', 'pinecone_field'):
            for j in range(7):
                x, z = self.w*u(.21, .79), self.h*u(.58, .81)
                self.cone(x, z, u(0, tau), u(.19, .32))
        berries = name in ('crowberry_verge', 'scarlet_hollow', 'sheltered_copse')
        for j in range(7 if berries else 3):
            a = .63+j*2.39
            self.thicket(self.w*(.5+.32*cos(a)), self.h*(.5+.32*sin(a)), berries)

    def save(self, path):
        points = np.array(self.points)
        # A rare projecting leaf tip must not cross into a path. Keep each
        # group's proportions by fitting the entire axis, never clipping cards.
        for axis, length in [(0, self.w), (2, self.h)]:
            v = points[:, axis]
            v -= (v.max()+v.min())*.5
            v *= min(1, (length-.002)/np.ptp(v))
        tex = np.asarray(self.uv)
        p = points[:, :3]
        opaque = [tris for key, tris in self.faces.items() if key not in ('leaves', 'needles')]
        sky = ambient(p, *p[np.vstack(opaque)].transpose(1, 0, 2))
        points[:, 3:] *= (.28+.72*sky)[:, None]
        rows, indices = [], {'stone': [], 'leaves': []}
        conifer = 'needles' in self.faces
        for material, triangles in self.faces.items():
            faces = np.array(triangles)
            a, b, c = p[faces].transpose(1, 0, 2)
            n = np.cross(b-a, c-a)
            smooth = np.zeros_like(p)
            for j in range(3):
                np.add.at(smooth, faces[:, j], n)
            normals = unit(smooth)[faces]
            uv = tex[faces].copy()
            foliage = material in ('leaves', 'needles')
            if material == 'leaves':
                uv = .5*(uv+[int(self.species == 'willow'), int(self.snow)])
            elif not foliage:
                # Project exposed faces onto their dominant plane. Keep a
                # gutter around the four regions at reduced texture sizes.
                if material in ('stone', 'soil', 'rock'):
                    flat = unit(n)
                    axis = np.argmax(abs(flat), axis=1)[:, None]
                    x, y, z = p[faces].transpose(2, 0, 1)
                    uv = np.stack((np.where(axis == 0, z, x), np.where(axis == 1, z, y)), axis=2)
                    uv = .5 + uv / (2*max(abs(p).max(), 1))
                    if material == 'rock':
                        normals = unit(.72*flat[:, None, :] + .28*normals)
                    elif material == 'soil':
                        normals = unit(normals + .42*flat[:, None, :])
                elif material == 'bark' and conifer:
                    uv[:, :, 1] = (uv[:, :, 1]+2)/3
                slot = {'stone': 0, 'rock': 0, 'soil': 1, 'bark': 2, 'birch': 3}[material]
                uv = .025+.45*uv.clip(0, 1)+.5*np.array([slot % 2, slot // 2])
            else:
                assert conifer
            corners = np.concatenate((points[faces], normals, uv), axis=2).reshape(-1, 11)
            unique, mapping = np.unique(corners, axis=0, return_inverse=True)
            indices['leaves' if foliage else 'stone'].extend(mapping.reshape(-1, 3)+sum(map(len, rows)))
            rows.append(unique)
        data = np.vstack(rows)
        maps = ['forest_bed_'+suffix for suffix in ('albedo', 'normal', 'orm')]
        maps.append('forest_needles_albedo' if conifer else 'forest_boughs_albedo')
        return export(path, data[:, :6], indices, detail=(data[:, 6:9], data[:, 9:], maps), cutout=.39)


def build(folder, model, pattern, family, grounds, recipe):
    name = model.removeprefix(PREFIX)
    species, roots = GROUPS[name]
    scene = Forest(model, pattern, grounds, species)
    scene.bed()
    scene.setting(name)
    deciduous = species in ('birch', 'willow')
    grow = broadleaf if deciduous else fir
    cap = 10000 if scene.h == 2 else 14000
    # Reserve the ground first. Give the dominant trees the larger share.
    remaining = cap-scene.count()
    weight = sum(root[2]**.53 for root in roots)
    snow = .86 if scene.snow else 0
    for x, z, height, radius in roots:
        limit = min(5350 if deciduous else 4320, int(remaining*height**.53/weight))
        dx = -.39 if name == 'windbent_willows' else scene.u(-.12, .12)
        grow(scene, x, z, .051, height, radius, limit, species=species, snow=snow,
             lean=(dx, scene.u(-.09, .09)))
    assert scene.count() <= cap, (model, scene.count(), cap)
    return scene.save(folder/(model+'.glb'))
