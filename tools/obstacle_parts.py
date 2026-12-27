"""Fitted scenery parts. Author in right-handed X/Y/Z with Y up and the flood surface at zero."""
from math import cos, sin, tau, pi
import random

import numpy as np

from habitats import ambient, unit
from landscapes import export, rgb


def paint(code):
    return np.array(rgb(code), float)

UP = np.array([0., 1., 0.])
BARK = paint('94715a')
MOSS = paint('83854a')
FLINT = paint('998f81')
PEAT = paint('826850')
MATERIALS = {'rock': 0, 'gills': 0, 'soil': 1, 'bark': 2, 'bedded': 2, 'birch': 3, 'cap': 3, 'crystal': 3}
SPRAYS = {'leaves': 0, 'fern': 1, 'needles': 2, 'willow': 3, 'silk': 3}
EFFECTS = {'stillwater': 'Stillwater', 'ghostfire': 'Ghostfire'}


def radial(a):
    return np.array([cos(a), 0., sin(a)])


class Patch:
    def __init__(self, spec):
        self.spec = spec
        self.name = spec['model'].removeprefix('obstacle_')
        self.rng = random.Random(self.name)
        self.u = self.rng.uniform
        self.limit = min(int(spec['planning']), int(spec['intake']))
        self.lo = float(spec['bottom'])
        self.wet = spec['family'] in ('marsh', 'backwater', 'tidal')
        self.finish = 'estuary' if self.wet else 'copse'
        if spec['family'] in ('outcrop', 'tor'):
            self.finish = 'strata'
        if spec['family'] in ('scrub', 'cactus'):
            self.finish = 'dryland_plants'
        if spec['family'] in ('blight', 'graves'):
            self.finish = 'blight' if spec['family'] == 'blight' else 'sepulchre'
        self.points, self.uv, self.faces = [], [], {}
        self.tint = np.ones(3)
        self.foliage = 'leaves'

    def point(self, p, color, uv=(0, 0)):
        self.points.append((*p, *color))
        self.uv.append(uv)
        return len(self.points)-1

    def vertex(self, x, z, y, color, uv):
        # Adapt the landmark tree recipes. Apply the species and season at the leaf stage only.
        return self.point((x, y, z), color, uv)

    def tri(self, key, a, b, c):
        self.faces.setdefault(key, []).append((a, b, c))

    def count(self):
        return sum(map(len, self.faces.values()))

    def strip(self, key, prev, cur):
        for a, b, c, d in zip(prev, prev[1:], cur, cur[1:]):
            self.tri(key, a, c, b)
            self.tri(key, b, c, d)

    def rock(self, pos, size, colour=FLINT, key='rock', n=8, *, broken=.19, lean=0):
        """Offset the fracture lines between layers, keeping some continuous vertical joints."""
        u = self.u
        ang = u(0, tau)
        facets = [u(.78, 1.12) for _ in range(n)]
        shear = u(-.22, .22)
        strata = [(0, .79), (.28, 1), (.78, .88), (.96, .64)]
        if key == 'soil':
            strata = [(0, .82), (.25, 1.), (.61, .87), (.85, .58), (.96, .34)]
        for j, (t, r) in enumerate(strata):
            ring = []
            for i in range(n):
                a = ang+tau*i/n+u(-.09, .09)
                w = r*facets[i]*(1+u(-broken, broken)*.53)
                y = t+(shear*cos(a)+u(-broken, broken)*.48)*min(1, t*3)
                pt = pos + np.array(size)*[w*cos(a)+lean*t, y, w*sin(a)]
                tint = colour*(.65+.46*t)*u(.84, 1.16)
                ring.append(self.point(pt, tint))
            if j:
                self.strip(key, prev+[prev[0]], ring+[ring[0]])
            prev = ring
        tip = self.point(pos + np.array(size)*[lean, 1, 0], colour*1.12)
        for i in range(n):
            self.tri(key, prev[i-1], tip, prev[i])

    def tube(self, path, radii, colour=BARK, n=5, *, key='bark', split=0., hollow=False):
        """A twisted, tapered stem with a split UV seam and optional torn, hollow end."""
        path = np.array(path, float)
        grain = [self.u(.87, 1.15) for _ in range(n)]
        phase = self.u(0, tau)
        for j, (centre, radius) in enumerate(zip(path, radii, strict=True)):
            t = j/(len(path)-1)
            axis = unit(path[min(j+1, len(path)-1)]-path[max(j-1, 0)])
            if not j:
                side = radial(phase)
                if abs(axis@side) > .94:
                    side = UP
            across = unit(np.cross(side, axis))
            side = np.cross(axis, across)
            ring, rim = [], []
            for i in range(n):
                a = i*tau/n+.26*t
                edge = radius*grain[i]*(side*cos(a)+across*sin(a))
                tear = self.u(-.35, 1.1)*split if j == len(path)-1 else 0
                pt = centre+edge+tear*axis
                rim.append(pt)
                ring.append(self.point(pt, colour*(.81+.16*t)*grain[i], (i/n, 1-t)))
            ring.append(self.point(rim[0], colour*(.81+.16*t)*grain[0], (1, 1-t)))
            if j:
                self.strip(key, prev, ring)
            prev = ring
        if radius < .009:
            return
        prev = ring[:-1]
        for inward, sink, value in ([(.72, .03, 1.32), (.49, 1.42, .24)] if hollow else [(.57, .04, 1.37)]):
            ring = [self.point(centre+(v-centre)*inward-axis*radius*sink, colour*value) for v in rim]
            self.strip('soil', prev+[prev[0]], ring+[ring[0]])
            prev = ring
        core = self.point(centre-axis*radius*sink, colour*(.13 if hollow else 1.14))
        for i in range(n):
            self.tri('soil', prev[i-1], core, prev[i])

    def tuft(self, pos, height, radius, count=7, *, key='fern', tint=(198, 208, 163)):
        """Leaves fold along a midrib and bow away from a common crown."""
        u = self.u
        for j in range(count):
            angle = j*2.39996+u(-.44, .44)
            side = radial(angle+pi/2)
            v = radial(angle)*radius*u(.35, 1.1)
            rise = height*u(.4, 1.04)
            width = height*u(.13, .26)
            for k, t in enumerate((0, .47, 1.)):
                p = pos+v*t+UP*(rise*t+height*.31*sin(t*pi))
                row = [self.point(p+side*width*s-UP*abs(s)*width*.36,
                                  np.asarray(tint)*(.78+.36*t), ((s+1)/2, 1-t)) for s in (-1, 0, 1)]
                if k:
                    self.strip(key, prev, row)
                prev = row

    def bed(self, x=.47, z=.44, y=.106, *, n=14, moss=False):
        depth = .18 if self.lo else .016
        self.rock(np.array([0, -depth, 0]), (x, y+depth, z),
                  MOSS if moss else PEAT, 'soil', n, broken=.15 if self.wet else .49)

    def rubble(self, count, span=.39, r=.055, y=.03, *, start=0, stop=tau):
        u = self.u
        for j in range(count):
            if self.count()+45 > self.limit:
                break
            a = u(start, stop)
            w = r*u(.33, 1.26)
            pt = radial(a)*span*u(.78, 1.08)+UP*y
            self.rock(pt, (w, w*u(.61, 1.34), w*u(.56, 1.15)), FLINT*u(.66, 1.15), n=6)

    def save(self, folder, scale, catalog=None):
        raw = np.asarray(self.points)
        p = raw[:, :3]
        tex = np.asarray(self.uv)
        w, h, d = (float(self.spec[k]) for k in ('width', 'height', 'depth'))
        # Keep the water surface fixed and independently fit buried and exposed portions.
        for axis, length in [(0, w), (2, d)]:
            v = p[:, axis]
            v -= (v.min()+v.max())*.5
            v *= length/np.ptp(v)
        y = p[:, 1]
        if self.lo:
            assert y.min() < 0 < y.max()
            y *= np.where(y < 0, self.lo/y.min(), (h+self.lo)/y.max())
        else:
            y -= y.min()
            y *= h/y.max()
        solid = np.vstack([v for k, v in self.faces.items() if k not in SPRAYS])
        sky = ambient(p, *p[solid].transpose(1, 0, 2))
        raw[:, 3:] *= (.31+.69*sky)[:, None]
        if self.wet:
            raw[:, 3:] *= np.clip(.75+(y[:, None]-.025)*2.65, .52, 1.)
        # Moss Matriarch swaps its own ground, bark and leaf textures by slot on Bald Cypress.
        cypress = self.name == 'bald_cypress'
        data, order = [], {'stone': [], 'bark': [], 'leaves': []} if cypress else {'stone': []}
        for key, tris in self.faces.items():
            f = np.asarray(tris)
            a, b, c = p[f].transpose(1, 0, 2)
            normal = np.cross(b-a, c-a)
            smooth = np.zeros_like(p)
            for i in range(3):
                np.add.at(smooth, f[:, i], normal)
            normals = unit(smooth)[f]
            leaf = key in SPRAYS
            if leaf:
                slot = SPRAYS[self.foliage if key == 'leaves' else key]
                normals = unit(.6*normals+UP*.84)
            elif key in EFFECTS:
                slot = 0
            else:
                slot = MATERIALS[key]
            uv = tex[f].copy()
            if key in ('soil', 'rock', 'bedded', 'crystal'):
                x, y, z = p[f].transpose(2, 0, 1)
                axis = np.argmax(abs(normal), axis=1)[:, None]
                vertical = 1-(y-self.lo)/h
                uv = np.stack((.5+np.where(axis == 0, z/d, x/w), np.where(axis == 1, .5+z/d, vertical)), axis=2)
                if key != 'soil':
                    normals = unit(.68*unit(normal)[:, None]+.32*normals)
            if key == 'bark' and 'needles' in self.faces:
                uv[:, :, 1] = (uv[:, :, 1]+2)/3
            if cypress or self.spec['family'] == 'snags':
                uv = .015+.97*uv.clip(0, 1)
            else:
                # Leave at least five texels on each side even in the 256 px sheet.
                uv = .021+.458*uv.clip(0, 1)+.5*np.array([slot % 2, slot//2])
            normals[np.linalg.norm(normals, axis=2) < .1] = UP
            rows = np.concatenate((raw[f], normals, uv), axis=2).reshape(-1, 11)
            if leaf and key != 'fern':
                rows[:, 3:6] *= self.tint
            unique, mapping = np.unique(rows, axis=0, return_inverse=True)
            part = 'leaves' if leaf else 'bark' if cypress and key in ('birch', 'bark') else 'stone'
            if key in EFFECTS:
                part = EFFECTS[key]
            order.setdefault(part, []).extend(mapping.reshape(-1, 3)+sum(map(len, data)))
            data.append(unique)
        full = np.vstack(data)
        full[:, :3] /= scale
        model = self.spec['model']
        slot = None
        if catalog and model in catalog.meshes:
            # Declared stone and deadwood materials retain their catalogue slots.
            binding, = catalog.bindings[model]
            slot = binding['source']
        maps = [(slot or self.finish)+'_'+s for s in ('albedo', 'normal', 'orm')]
        if 'leaves' in order:
            sheet = {'dryland_plants': 'scrub', 'blight': 'blight', 'sepulchre': 'blight'}
            maps.append(sheet.get(self.finish, 'copse')+'_sprays_albedo')
        path = folder/(model+'.glb')
        count = export(path, full[:, :6], order, detail=(full[:, 6:9], full[:, 9:], maps),
                       cutout=.38, stone_source=slot, metal=self.finish == 'sepulchre')
        if slot:
            from material_library import convert
            path.write_bytes(convert(model, path.read_bytes(), catalog))
        if cypress:
            cypress_finish(path)
        return count


def cypress_finish(path):
    """Keep the original three UV sets and full-resolution foliage aliases (ScreeArt)."""
    from scenery_parts import glb
    doc, blob = glb['read_glb'](path.read_bytes())
    doc['images'], doc['textures'] = [], []
    for mat, kind in zip(doc['materials'], ('backwater', 'bark', 'foliage'), strict=True):
        mat['name'] = 'obstacle_shallow_water_bald_cypress_'+kind
        mat['doubleSided'] = True
        first = len(doc['images'])
        for suffix in ('albedo', 'normal', 'orm'):
            prefix = 'obstacle_bald_cypress_'+kind
            if kind == 'foliage' and suffix != 'albedo':
                prefix = 'tree_alpine_larch_leaves'
            doc['textures'].append(dict(source=len(doc['images'])))
            doc['images'].append(dict(uri=f'textures/{prefix}_{suffix}.png'))
        mat['normalTexture'] = dict(index=first+1, scale=.67)
        mat['occlusionTexture'] = dict(index=first+2)
        mat['pbrMetallicRoughness'].update(baseColorTexture=dict(index=first),
                                          metallicRoughnessTexture=dict(index=first+2))
    path.write_bytes(glb['write_glb'](doc, blob))
