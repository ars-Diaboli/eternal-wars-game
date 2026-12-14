#!/usr/bin/env python3
"""Build original Eternal Wars landscape meshes with Python 3.10+ and NumPy.

python tools/landscapes.py .shots/terrain48
The output directory gets terrain.csv, glTF binaries and textures/. The terrain
column groups the grounds a particular model fits, not random map spawn rules.
Each item uses its own stable seed. Map coordinates are X and Z in tile units.
"""
import argparse
import csv
import json
import random
import struct
import zlib
from math import cos, sin, tau, pi, sqrt, atan2, hypot, floor
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
# Grounds, exposed stone, weathered face, crown, growth, dark water, shallows.
BIOMES = {
    'green': ('grass dirt forest-floor highlands', '494346 948879 cdc2a9 829648 195253 64b39c'),
    'moor': ('stone-circles tundra', '403943 827c74 d0c5ad b56031 203d4e 6a9da0'),
    'dry': ('sand beach rough', '753e29 d08750 f7d699 b99947 166571 72dac0'),
    'cold': ('snow ice', '254465 6e9db5 f4fbff 9adce9 287390 a1eaf8'),
    'wet': ('swamp shallow-water', '332e2b 696956 b9ad87 85983e 1b3736 718959'),
    'dead': ('wasteland cursed-lands', '312934 6c5a5a b8aaa0 99463d 382033 963e49'),
    'fire': ('lava coal-mine', '201d28 534444 928989 a44421 752012 f98b20'),
    'deep': ('subterranean rocky-ground', '292339 615d75 b4afc3 836db0 24305b 57b3bf'),
}
NAMES = dict(zip(BIOMES, 'Briar Heather Amber Rime Fen Ash Ember Slate'.split()))


def rgb(code):
    return tuple(int(code[i:i+2], 16) for i in (0, 2, 4))


def mix(a, b, t):
    return tuple(x + (y-x)*t for x, y in zip(a, b))


def shade(c, light):
    return tuple(x*light for x in c)


def png(path, pixels):
    def chunk(tag, data):
        return struct.pack('>I', len(data)) + tag + data + struct.pack('>I', zlib.crc32(tag+data))

    raw = b''.join(b'\0'+row.tobytes() for row in pixels.clip(0, 255).astype('u1'))
    header = struct.pack('>2I5B', 256, 256, 8, 2, 0, 0, 0)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR', header)+chunk(b'IDAT', zlib.compress(raw))+chunk(b'IEND', b''))


def textures(out):
    """Tileable mineral grain, broken bedding planes and small faults."""
    out.mkdir(exist_ok=True)
    rng = np.random.default_rng(12801)
    y, x = np.indices((256, 256))/256

    def noise(n):
        grid = rng.normal(size=(n, n))
        a, b = (x*n).astype(int), (y*n).astype(int)
        u, v = x*n-a, y*n-b
        return sum(grid[(a+i) % n, (b+j) % n]*abs(1-i-u)*abs(1-j-v) for i in range(2) for j in range(2))

    body = noise(6)*.6 + noise(18)*.4 + noise(41)*.23 + noise(123)*.16
    vein = np.exp(-14*abs(np.sin((x*3-y*7)*tau+body*2.7)))
    grit = rng.normal(size=x.shape)
    h = body*2 - vein*.76 + .12*grit
    normal = np.stack([np.roll(h, 1, 1)-h, h-np.roll(h, 1, 0), np.full_like(h, 1.8)], axis=-1)
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    tone = 225+body*22+grit*11-vein*56
    png(out/'setpiece_stone_albedo.png', np.stack((tone, tone, tone+body*6), -1))
    png(out/'setpiece_stone_normal.png', 127.5*(1+normal))
    png(out/'setpiece_stone_orm.png', np.stack((247-65*vein, 207+body*18, np.zeros_like(y)), -1))


def export(path, points, faces):
    """One indexed surface per material. Vertex colours store local mineral bands and occlusion."""
    blob = bytearray()
    accessors, views, primitives, mats = [], [], [], []

    def store(arr, kind, component, limits=False):
        views.append(dict(buffer=0, byteOffset=len(blob), byteLength=arr.nbytes))
        blob.extend(arr.tobytes())
        blob.extend(b'\0'*(-len(blob) % 4))
        acc = dict(bufferView=len(views)-1, componentType=component, type=kind, count=len(arr))
        if limits:
            acc.update(min=arr.min(axis=0).tolist(), max=arr.max(axis=0).tolist())
        if component == 5121:
            acc.update(normalized=True)
        accessors.append(acc)
        return len(accessors)-1

    pts = np.array(points)
    for name, tris in faces.items():
        ids, idx = np.unique(np.array(tris).ravel(), return_inverse=True)
        idx = idx.reshape(-1, 3)
        p = pts[ids, :3]
        a, b, c = p[idx].transpose((1, 0, 2))
        n = np.cross(b-a, c-a)
        good = np.linalg.norm(n, axis=1) > 1e-8
        nn = np.zeros_like(p)
        for axis in range(3):
            np.add.at(nn, idx[good, axis], n[good])
        nn /= np.maximum(1e-15, np.linalg.norm(nn, axis=1, keepdims=True))
        nn[~nn.any(axis=1)] = [0, 1, 0]
        colors = np.round(np.clip(pts[ids, 3:]/255, 0, 1)**2.2*255).astype('u1')
        colors = np.column_stack((colors, np.full(len(colors), 255, dtype='u1')))
        uv = p[:, [0, 2]] + p[:, 1:2]*np.array([.38, .77])
        attr = dict(POSITION=store(p.astype('<f4'), 'VEC3', 5126, True),
                    NORMAL=store(nn.astype('<f4'), 'VEC3', 5126),
                    COLOR_0=store(colors, 'VEC4', 5121),
                    TEXCOORD_0=store(uv.astype('<f4'), 'VEC2', 5126))
        assert len(p) < 65535
        primitives.append(dict(attributes=attr, indices=store(idx[good].ravel().astype('<u2'), 'SCALAR', 5123), material=len(mats)))
        props = dict(metallicFactor=0, roughnessFactor=.22 if name == 'water' else 1)
        mat = dict(name='setpiece_'+name, pbrMetallicRoughness=props, doubleSided=name == 'leaves')
        if name == 'stone':
            props.update(baseColorTexture=dict(index=0), metallicRoughnessTexture=dict(index=2))
            mat.update(normalTexture=dict(index=1, scale=.77), occlusionTexture=dict(index=2))
        if name == 'magma':
            mat.update(emissiveFactor=[.95, .15, .005])
        mats.append(mat)
    doc = dict(asset=dict(version='2.0', generator='Eternal Wars landscapes.py'), scene=0,
               scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name=path.stem)], meshes=[dict(primitives=primitives)],
               materials=mats, images=[dict(uri='textures/setpiece_stone_'+s+'.png') for s in ('albedo', 'normal', 'orm')],
               textures=[dict(source=i) for i in range(3)], accessors=accessors, bufferViews=views, buffers=[dict(byteLength=len(blob))])
    data = json.dumps(doc, separators=(',', ':')).encode()
    data += b' '*(-len(data) % 4)
    path.write_bytes(struct.pack('<4sIII4s', b'glTF', 2, 28+len(data)+len(blob), len(data), b'JSON') +
                     data + struct.pack('<I4s', len(blob), b'BIN\0') + blob)
    return sum(len(t) for t in faces.values())


class Land:
    def __init__(self, model, pattern, biome):
        self.rng = random.Random(model)
        self.u = self.rng.uniform
        self.biome = biome
        self.dark, self.mid, self.top, self.growth, self.depth, self.rim = map(rgb, BIOMES[biome][1].split())
        rows = pattern.split('/')
        self.w, self.h = len(rows[0]), len(rows)
        self.cells = [(i, j) for j, row in enumerate(rows) for i, t in enumerate(row) if t == 'B']
        self.pts, self.faces = [], {}

    def add(self, x, z, y, color):
        # Cap projecting leaf tips and corners at the nearest blocked cell boundary.
        if (floor(x), floor(z)) not in self.cells:
            i,j = min(self.cells, key=lambda p: (p[0]+.5-x)**2 + (p[1]+.5-z)**2)
            x, z = max(i+.0001, min(i+.9999, x)), max(j+.0001, min(j+.9999, z))
        self.pts.append((x-self.w/2, y, z-self.h/2, *color))
        return len(self.pts)-1

    def strip(self, prev, cur, material='stone', loop=True):
        faces = self.faces.setdefault(material, [])
        for i in range(0 if loop else 1, len(cur)):
            a, b = prev[i-1], prev[i]
            c, d = cur[i-1], cur[i]
            faces.extend([(a, c, b), (b, c, d)])

    def solid(self, x, z, base, sx, sz, height, color, angle=0, style='rock', n=7):
        """Uneven courses with bevels. Rock faces have strata, shoulder and an off-axis crown."""
        u = self.u
        box = style in ('block', 'brick')
        if box:
            shape = [(-.84, -1), (.84, -1), (1, -.76), (1, .76), (.84, 1), (-.84, 1), (-1, .76), (-1, -.76)]
            rings = [(0, .9, .69), (.18, 1, .92), (.84, 1, 1), (1, .91, 1.15)]
        else:
            shape = [(cos(tau*i/n)*u(.78, 1), sin(tau*i/n)*u(.78, 1)) for i in range(n)]
            rings = [(0, .92, .48), (.29, 1, .77), (.81, .8, 1), (1, .53, 1.18)]
            if style == 'needle':
                rings = [(0, 1, .51), (.14, .84, .83), (.66, .52, .98), (.85, .45, 1.13), (1, .07, 1.25)]
            if style == 'shard':
                rings = [(0, 1, .56), (.18, .86, .9), (.76, .76, 1.07), (1, .42, 1.4)]
            if style == 'chip':
                rings = [(0, .93, .57), (.69, 1, .96), (1, .42, 1.25)]
        lean = 0 if box else u(-.29, .29)
        tilt = u(-.03, .03) if box else u(-.13, .13)
        prev = []
        for f, r, light in rings:
            cur = []
            for a, b in shape:
                rx = sx*(a*r+lean*f)
                rz = sz*b*r
                dx, dz = rx*cos(angle)-rz*sin(angle), rz*cos(angle)+rx*sin(angle)
                y = base+height*f*(1+a*tilt)
                cur.append(self.add(x+dx, z+dz, y, shade(color, light*u(.94, 1.06))))
            if prev:
                self.strip(prev, cur)
            prev = cur
        for i in range(2, len(prev)):
            self.faces['stone'].append((prev[0], prev[i], prev[i-1]))

    def sedge(self, x, z, y, size):
        for i in range(9):
            angle = i*2.4
            s, c = sin(angle), cos(angle)
            h = size*self.u(.36, 1.15)
            w = h*.079
            a = self.add(x-w*s, z+w*c, y, self.dark)
            b = self.add(x+w*s, z-w*c, y, self.dark)
            d = self.add(x+h*.32*c, z+h*.32*s, y+h*.72, self.growth)
            e = self.add(x+h*.62*c, z+h*.62*s, y+h, mix(self.growth, self.top, .57))
            self.faces.setdefault('leaves', []).extend([(a, b, d), (d, b, e)])

    def landscape(self, kind, variant):
        """Continuous relief over a union of squares, with a skirt only inside the mask."""
        w, h, u = self.w, self.h, self.u
        count = len(self.cells)
        density = min(19, int(sqrt((7600 if count >= 12 else 4800)/(count*2))))
        cx, cz = w*.5, h*.5
        if kind == 'mire':
            cx, cz = w*.44, h*.49
        phase = u(0, tau)
        shifted = bool(variant)
        pool = kind in ('pond', 'lake', 'mire')
        holes = [(i+.5, j+.5) for i in range(w) for j in range(h) if (i, j) not in self.cells]
        peaks = []
        if kind == 'mountain':
            for i, j in self.cells:
                cx1, cz1 = i+u(.31, .69), j+u(.31, .69)
                high = max(.26, 1-.7*hypot((cx1-cx)/cx, (cz1-cz)/cz))*u(.72, 1.26)
                peaks.append((cx1, cz1, high, u(.74, 1.56)))
            max_peak = max(p[2] for p in peaks)
        hot = kind == 'volcano' or (self.biome == 'fire' and kind == 'fissure')
        cap = min(2.76, w*.49)

        def field(x, z):
            a, b = (x-cx)/cx, (z-cz)/cz
            r = hypot(a, b)
            ang = atan2(b, a)
            t = phase + 1.4*x + 1.6*z
            wave = sin(6*x+sin(t))*cos(4*z+phase)+.47*sin(11*x+9*z+phase)+.22*cos(22*z-17*x)
            margin = min(x, z, w-x, h-z)
            for ex, ez in holes:
                margin = min(margin, hypot(max(0, abs(x-ex)-.5), max(0, abs(z-ez)-.5)))
            # Round the outer corners of the cell mask before scattering shoreline stones.
            corner = 0
            for dx in (-1, 1):
                for dz in (-1, 1):
                    if (floor(x+dx*.33), floor(z)) not in self.cells and (floor(x), floor(z+dz*.33)) not in self.cells:
                        corner = .12
            border = margin-.094-.053*wave-corner
            edge = max(0, min(1, border*2.7))
            r += .052*wave+.046*sin(5*ang+phase)
            skin = 'stone'
            if kind == 'mountain':
                fall = 1.54 if shifted else 1.05
                jags = max(m/max_peak-fall*hypot((x-px)*.74, z-pz)*s*.68 for px,pz,m,s in peaks)
                y = cap*max(.022, jags+.066*wave+.045*sin(x*14+z*4))*min(1, margin*1.6)
            elif kind in ('volcano', 'crater'):
                volcano = kind == 'volcano'
                lip = (.24 if volcano else .58)+(.11 if shifted else 0)
                reach = .85 if volcano else .96
                f = min((r-lip+.135)*8, (reach-r)/(reach-lip))
                y = .055+max(0, f)*(.95+.099*wave+.09*sin(7*ang+phase))*(w*.39 if volcano else .55)
                if r < lip-.08:
                    skin = 'magma' if hot else 'stone'
                    y = .15 if hot else .048
                elif hot and r < lip:
                    y = .15 + (y-.15)*((r-lip+.08)/.08)
            elif pool:
                d = min(border, (.94-r)*min(cx, cz))
                if kind == 'pond' and shifted:
                    d = min(d, hypot(a+.18,b-.12)*min(cx, cz)*1.5)
                if kind == 'mire':
                    d += .073*wave
                if d > .138:
                    y = .084+.006*wave
                    skin = 'water'
                else:
                    y = .09+(.088+.036*wave)*max(0, 1-abs(d-.06)*10)
            elif kind == 'fissure':
                gap = abs(z-(x if h > 1 else .5)-.085*sin(5*x+phase)-.026*wave)
                y = .038 + (.135+.055*wave)*max(0, 1-abs(gap-.22)*6)
                if hot and gap < .089:
                    skin = 'magma'
            elif kind == 'dune':
                crest = h*(.19+x/w*.60)+.13*sin(3*x+phase)
                d = z-crest
                if shifted:
                    d += .21*sin(1.7*x+phase)
                y = (.51+.14*sin(x+phase))*max(0, 1-abs(d)*(.84 if d < 0 else 1.88))+.045
            elif kind == 'mound':
                y = .055+(.49 if w > 1 else .31)*max(0, 1-r*r)+.033*wave
            else:
                y = .076+.038*wave

            y = max(-.10, y*min(1, max(0, border*6))-.081*max(0, 1-edge*4))
            if skin == 'water':
                colour = mix(self.depth, self.rim, max(.05, min(.99, .94-d*1.45+.12*wave)))
                if self.biome == 'cold':
                    colour = mix(colour, self.top, .55+.17*sin(9*x+6*z))
            elif skin == 'magma':
                colour = rgb('ffbb36')
            else:
                hue = min(1, max(0, .39+y*.42+.16*wave+.12*cos(23*y-4*x+z)))
                if kind == 'fissure' and gap < .12:
                    hue = .01
                if kind == 'dune':
                    hue = .79+.11*sin(23*y+x*2)+.052*wave
                colour = mix(self.dark, self.mid, min(1, hue*1.32))
                if hue > .73:
                    colour = mix(self.mid, self.top, (hue-.73)*3.58)
                if self.biome == 'cold' and hue > .56:
                    colour = mix(colour, self.top, .81)
                if self.biome in ('green', 'wet', 'moor') and .25 < hue < .63:
                    colour = mix(colour, self.growth, .52)
            return y, colour, skin

        grid = {}
        for i, j in self.cells:
            for a in range(i*density, (i+1)*density+1):
                for b in range(j*density, (j+1)*density+1):
                    if (a, b) not in grid:
                        x, z = a/density, b/density
                        if a % density:
                            x += u(-.22,.22)/density
                        if b % density:
                            z += u(-.22,.22)/density
                        y, colour, skin = field(x, z)
                        grid[a, b] = self.add(x, z, y, colour), skin
                    if a > i*density and b > j*density:
                        quads = (grid[a-1, b-1], grid[a-1, b], grid[a, b], grid[a, b-1])
                        for triangle in ((0,1,2), (0,2,3)):
                            faces = [quads[k] for k in triangle]
                            if all(self.pts[idx][1] <= 0 for idx,_ in faces):
                                continue
                            surface = max(set(s for _,s in faces), key=lambda s: (sum(v == s for _, v in faces), s))
                            if surface == 'magma' and any(s != surface for _, s in faces):
                                surface = 'stone'
                            self.faces.setdefault(surface, []).append(tuple(k for k,_ in faces))

        for i, j in self.cells:
            x, z = i+u(.43,.57), j+u(.43,.57)
            if kind == 'pillars':
                tall = u(.79, 1.69)
                for k in range(5):
                    a = k*2.4
                    d = .19 if k else 0
                    s = u(.088,.156) if k else .296
                    self.solid(x+d*cos(a), z+d*sin(a), -.056, s, s, tall*(u(.22,.85) if k else 1),
                               self.rng.choice((self.mid, self.top, self.mid)), a, 'shard' if shifted else 'needle')
                    if k == 0 and not shifted:
                        for m in range(4):
                            self.solid(x, z, .13+m*.17, .245-m*.023, .26-m*.021,
                                       .119, mix(self.mid,self.top,.3), phase, 'chip', 9)
            if kind == 'ice-ridge':
                for k in range(7):
                    a = k*2.4
                    d = .22 if k else 0
                    s = u(.06,.13) if k else .21
                    self.solid(x+d*cos(a), z+d*sin(a), -.04, s, s*.6, u(.25,1.05) if k else u(.84,1.27),
                               mix(self.rim, self.top, u(0,.66)), a, 'shard')
            if kind == 'mire' and u(0,1) < .35:
                self.solid(x, z, -.03, .14, .14, u(.32,.54), self.mid, phase, 'shard')
            # Talus and fractured edges. Avoid throwing boulders into the centre of a lake.
            for k in range(14 if count < 10 else 9):
                x, z = i+u(.112,.888), j+u(.112,.888)
                y, colour, skin = field(x, z)
                if y < 0 or skin == 'magma' or (kind == 'dune' and y > .15):
                    continue
                if skin == 'water':
                    if kind == 'mire' and k % 2:
                        self.sedge(x, z, y-.03, u(.16, .37))
                    continue
                if (pool or kind == 'mound') and self.biome not in ('cold', 'fire') and k % 2 == 0:
                    self.sedge(x, z, y-.06, u(.18,.32))
                s = min(.72*min(x-i, i+1-x, z-j, j+1-z), u(.053,.184))
                tint = mix(colour, self.rng.choice([self.mid, self.top, self.mid]), u(.12,.79))
                if kind == 'mountain':
                    self.solid(x, z, y-s*1.8, s, s*.78, s*u(2.22,3.15), tint, phase, 'shard', 5)
                else:
                    self.solid(x, z, y-s*.79, s, s*u(.47,.95), s*u(.99,1.84), tint, u(0,tau), 'chip', 5)

    def masonry(self, wall, variant):
        """Stagger individually chamfered stones, break courses above a variable parapet."""
        u, w, h = self.u, self.w, self.h

        def run(x, z, angle, length, courses, intact=False):
            c, s = cos(angle), sin(angle)
            width = .30
            for row in range(courses):
                left = 0
                while left < length-.04:
                    size = u(.33, .54) if left or row % 2 == 0 else .22
                    if size > length-left-.18:
                        size = length-left
                    along = left+size/2
                    left += size
                    missing = max(0, int(1.63+sin(2.9*along+phase)))
                    if intact:
                        missing = int(row % 2 == 1 and row == courses-1 and int(along*2)%2 == 0)
                    if row >= courses-missing:
                        continue
                    a, b = x+c*along, z+s*along
                    tint = mix(self.mid, self.top, u(0,.61))
                    if row < 2:
                        tint = mix(tint, self.dark, .35)
                    if self.biome == 'cold' and row == courses-missing-1:
                        tint = self.top
                    self.solid(a, b, row*.17-.035, size*.501, width*.53, .178, tint, angle, 'brick')
            for k in range(int(length)+1):
                along = .16+(length-.32)*k/int(length) if length >= 1 else .25
                a, b = x+c*along, z+s*along
                for m in range(3 if not intact else 4):
                    self.solid(a, b, m*.21-.04, .18-m*.012, .235-m*.018, .22,
                               shade(self.mid, u(.74, 1.24)), angle, 'block')

        phase = u(0,tau)
        if wall and w > 1 and h > 1:
            # Diagonal cells touch only at a point. Use a broken curtain and rubble in the breaches.
            angle = pi/4 if self.cells[0][0] == 0 else 3*pi/4
            for i,j in self.cells:
                run(i+.5-.492*cos(angle), j+.5-.492*sin(angle), angle, .984, 6, True)
        elif wall:
            ax, az = self.cells[0]
            bx, bz = self.cells[-1]
            angle = atan2(bz-az, bx-ax)
            run(ax+.5-.27*cos(angle), az+.5-.27*sin(angle), angle, hypot(bx-ax,bz-az)+.54, 6, True)
        else:
            run(.24, .29, 0, w-.48, 7 if not variant else 5)
            run(.37, .39, pi/2, h-.68, 5 if not variant else 7)
            run(w-.36, .44, pi/2, h-.71, 4)
            run(.28, h-.27, 0, w*.34, 3)
            if variant:
                # A half-collapsed round tower set into the flank.
                for k in range(7):
                    for step in range(8):
                        if k > 2 and 1 <= step <= k-1:
                            continue
                        a = (step+k*.5)*tau/8
                        self.solid(w-.54+.35*cos(a), h-.54+.35*sin(a), k*.17-.03,
                                   .14, .10, .181, mix(self.mid, self.top, u(0,.64)), a+pi/2, 'brick')
            else:
                # Broken rafters across the exposed court.
                for k in range(4):
                    self.solid(w*.51, h*u(.36,.74), .024*k, w*.29, .065, .11, self.dark, u(-.4,.4), 'brick')
        for i,j in self.cells:
            for k in range(9 if wall else 12):
                x, z = i+u(.18,.82), j+u(.18,.82)
                size = u(.045,.133)
                self.solid(x, z, -.03, size, size*.74, size*1.35, self.mid, u(0,tau), 'chip', 5)
                if self.biome in ('wet', 'green', 'moor') and k % 4 == 0:
                    self.sedge(x, z, .01, u(.13,.25))


def selections(biome):
    # Fifteen universal footprints, then region-specific combinations.
    basic = ('mountain crater pillars fissure mound ruins').split()
    if biome != 'fire':
        basic += ['pond', 'lake']
    themes = {
        'green': ('mire', 'mountain'),
        'moor': ('mire', 'ruins'),
        'wet': ('mire', 'pond'),
        'cold': ('ice-ridge', 'mountain'),
        'dry': ('dune', 'ruins'),
        'dead': ('mire', 'mountain'),
        'deep': ('mire', 'pillars crater'),
        'fire': ('volcano', 'mountain pillars volcano ruins crater'),
    }
    theme, alt = themes[biome]
    return basic+[theme], alt.split()


def display_name(biome, kind, size, suffix):
    primary = {
        'pond': 'pond', 'mountain': 'mountain', 'mound': 'barrow', 'pillars': 'cave pillars',
        'ice-ridge': 'ice ridge', 'dune': 'dune ridge', 'fissure': 'rift',
        'ruins': {'small':'ruined hut','medium':'ruined house','large':'ruined keep'}.get(size)
    }
    prefix = NAMES[biome]
    if kind == 'wall':
        direction = {'h':'east-west','v':'north-south','d':'descending','u':'ascending'}[size[0]]
        return f'{prefix} wall ({direction} {size[1]})'
    if kind == 'ruins' and not suffix:
        return f'{prefix} {primary[kind]}'
    label = suffix or primary.get(kind, kind)
    if label == 'tower':
        label = 'fallen watchtower'
    return f'{prefix} {label} ({"diagonal" if size == "down" else size})'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('out', type=Path)
    parser.add_argument('--only', help='Only export files with this substring for preview')
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    textures(args.out/'textures')
    with (ROOT/'src/Core/data/scenery.csv').open(encoding='utf-8-sig') as source:
        rows = list(csv.DictReader(source))
    with (args.out/'terrain.csv').open('w', encoding='utf-8', newline='') as manifest:
        writer = csv.writer(manifest, lineterminator='\n')
        writer.writerow(['model','row','terrains','footprint','notes'])
        for biome, (grounds, _) in BIOMES.items():
            basic, alt = selections(biome)
            total = 0
            for row in rows:
                _, kind, size = row['id'].split('.', 2)
                if kind not in basic and kind != 'wall':
                    continue
                for variant in range(1+int(kind in alt)):
                    suffix = { 'mountain':'spires', 'ruins':'tower', 'volcano':'caldera',
                               'pillars':'crystals', 'pond':'spring', 'crater':'sinkhole' }.get(kind) if variant else ''
                    name = row['id'].replace('.', '_').replace('-', '_')+'_'+biome
                    if suffix:
                        name += '_'+suffix
                    if args.only and args.only not in name:
                        continue
                    scene = Land(name, row['footprint'], biome)
                    if kind in ('ruins', 'wall'):
                        scene.masonry(kind == 'wall', variant)
                    else:
                        scene.landscape(kind, variant)
                    export(args.out/(name+'.glb'), scene.pts, scene.faces)
                    label = display_name(biome, kind, size, suffix)
                    writer.writerow([name, row['id'], '; '.join(grounds.split()), row['footprint'], label])
                    total += 1
            print(biome, total, flush=True)


if __name__ == '__main__':
    main()
