#!/usr/bin/env python3
"""Build original Eternal Wars landscape meshes with Python 3.10+, NumPy and Pillow.

python tools/landscapes.py .shots/terrain48
python tools/landscapes.py .shots/pools --pools
python tools/landscapes.py .shots/crags --crags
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

# Keep both catalog rows. TerrainArt selects the stone texture and rotation for each.
SHARED_STONE = {'scenery_ruins_small_moor': 'scenery_ruins_small_cold'}
SHARED_STONE.update({f'scenery_fissure_down_{family}': 'scenery_fissure_down_fire'
                     for family in ('cold', 'dry', 'green',)})
SHARED_STONE.update({f'scenery_mountain_medium_{family}': 'scenery_mountain_medium_deep'
                     for family in ('fire_spires', 'dead_spires', 'cold', 'moor',)})
SHARED_STONE.update({f'scenery_ruins_small_{family}': 'scenery_ruins_small_cold'
                     for family in ('deep', 'green', 'dry', 'dead', 'fire')})
SHARED_STONE.update({f'scenery_pillars_large_{family}': 'scenery_pillars_large_cold'
                     for family in ('fire','green','moor','dead','wet','deep','fire_crystals','deep_crystals')})
SHARED_STONE.update({f'scenery_mire_medium_{family}': 'scenery_mire_medium_wet'
                     for family in ('green','moor','dead','deep')})
SHARED_STONE.update({f'scenery_mire_large_{family}': 'scenery_mire_large_wet'
                     for family in ('green','moor','dead','deep')})
SHARED_STONE.update({f'scenery_pond_large_{family}': 'scenery_pond_large_wet'
                     for family in ('dry','green','deep','wet_spring')})
SHARED_STONE.update({f'scenery_mountain_large_{family}': 'scenery_mountain_large_dry'
                     for family in ('moor', 'deep', 'green',)})
SHARED_STONE.update({f'scenery_fissure_short_{family}': 'scenery_fissure_short_fire'
                     for family in ('deep', 'cold', 'wet', 'dry')})
SHARED_STONE.update({f'scenery_lake_large_{family}': 'scenery_lake_large_wet'
                     for family in ('moor', 'deep', 'dry', 'green')})
SHARED_STONE.update({f'scenery_mountain_medium_{family}': 'scenery_mountain_medium_dry'
                     for family in ('wet', 'dead',)})
SHARED_STONE.update({f'scenery_ruins_small_{family}_tower': 'scenery_ruins_small_dry_tower'
                     for family in ('fire', 'moor',)})
SHARED_STONE.update({f'scenery_ruins_medium_{family}_tower': 'scenery_ruins_medium_dry_tower'
                     for family in ('fire', 'moor',)})
SHARED_STONE.update({f'scenery_mountain_large_{family}': 'scenery_mountain_large_fire'
                     for family in ('dead', 'green_spires', 'wet')})
SHARED_STONE.update({f'scenery_mountain_small_{family}': 'scenery_mountain_small_dry'
                     for family in ('moor', 'fire', 'dead', 'deep', 'wet')})
LAKES = ('wet', 'green', 'cold', 'dead', 'dry')
SHARED_STONE.update({f'scenery_lake_medium_{family}': 'scenery_lake_medium_wet'
                     for family in LAKES if family != 'wet'})
SHARED_STONE.update({f'scenery_mound_large_{family}': 'scenery_mound_large_cold'
                     for family in BIOMES if family not in ('wet', 'cold')})
SHARED_STONE.update({f'scenery_ruins_large_{family}_tower': 'scenery_ruins_large_dry_tower'
                     for family in ('fire', 'moor')})
for shape, base in [('crater_large', 'dead'), ('crater_medium', 'dead'), ('ruins_large', 'cold'),
                    ('ruins_medium', 'fire'), ('fissure_long', 'fire')]:
    finishes = list(BIOMES)
    if shape.startswith('crater'):
        finishes.extend(['deep_sinkhole', 'fire_sinkhole'])
    for finish in finishes:
        if finish != base:
            SHARED_STONE[f'scenery_{shape}_{finish}'] = f'scenery_{shape}_{base}'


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


def textures(out, *, walls=False):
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
    if walls:
        # Mineral faces and weathering vary independently of the shared mortar and bevels.
        for i, (biome, (_, palette)) in enumerate(BIOMES.items()):
            dark, mid, light, growth, *_ = (np.array(rgb(c)) for c in palette.split())
            strata = np.sin(tau*((i%4+1)*x+(i+2)*y)+body*2.7)
            weather = noise(5+i) + .35*noise(37)
            face = mid + (light-mid)*np.clip(.46+.26*body+.11*strata, 0, 1)[...,None]
            deposits = growth if biome in ('wet', 'green', 'moor') else light
            cover = np.clip(weather-(.12 if biome == 'cold' else .65), 0, 1)[...,None]
            face = face*(1-cover)+deposits*cover
            # Keep masonry and rock relief clear of directional bands.
            stone = mid + (light-mid)*.34
            patina = cover*.55 if biome in ('wet','green','moor','cold') else 0
            mineral = stone+(deposits-stone)*patina+(body*9+grit*8)[...,None]
            png(out/f'wall_{biome}.png', mineral)
            if biome != 'fire':
                # The shared fissures reserve the first 24 rows for the channel.
                floor = dark*.75 + mid*.25
                png(out/f'rift_{biome}.png', np.where((y<.094)[...,None], floor+grit[...,None]*5, mineral))
            if biome in ('fire', 'deep'):
                png(out/f'{biome}_sinkhole.png', face*.68 + (light-dark)*vein[...,None]*1.3)
            if biome == 'fire':
                # Fissures use wall_fire for their colour and this separate crack mask.
                emission = np.zeros_like(face)
                emission[:24] = [255, 115, 18]
                png(out/'rift_emission.png', emission)


def export(path, points, faces, *, regions=None, detail=None, cutout=None):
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

    deposit_start = len(points)
    for tri in faces.pop('deposit', []):
        faces['stone'].append(tuple(range(len(points), len(points)+3)))
        points.extend([points[i] for i in tri])
    seam_start = len(points)
    lake = path.stem == 'scenery_mineral_spring'
    if path.stem in ('scenery_fissure_long_fire', 'scenery_fissure_down_fire', 'scenery_fissure_short_fire') or lake:
        # Isolate the fissure floor's UVs so only the lava material glows there.
        for tri in faces.pop('water' if lake else 'magma'):
            faces['stone'].append(tuple(range(len(points), len(points)+3)))
            points.extend([points[i] for i in tri])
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
        if detail is not None:
            if detail[0] is not None:
                nn = detail[0][ids]
            uv = detail[1][ids]
        elif regions is not None:
            # Facets have independent corners. Drop the dominant normal axis so a steep
            # face gets as much texture space as a horizontal one. Leave a mip gutter.
            axis = np.argmax(abs(nn), axis=1)
            uv[:, 0] = np.where(axis == 0, p[:, 2], p[:, 0])
            uv[:, 1] = np.where(axis == 1, p[:, 2], p[:, 1])
            uv = .25 + .215*uv/np.maximum(np.max(abs(p)), 1)
            region = regions[ids]
            uv += .5*np.column_stack((region % 2, region // 2))
        elif lake:
            uv[:, 0] = .5 + p[:, 0]*(.96/3)
            uv[:, 1] = np.where(ids >= seam_start, .76 + .14*p[:, 2], .23 + .14*p[:, 2])
            deposits = (ids >= deposit_start) & (ids < seam_start)
            uv[deposits, 1] = .51
        elif len(points) > seam_start:
            uv[:, 1] = np.where(ids >= seam_start, .046, .54 + .58*p[:, 2])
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
        if name == 'leaves' and cutout:
            props.update(baseColorTexture=dict(index=3))
            mat.update(alphaMode='MASK', alphaCutoff=cutout)
        if name == 'magma':
            mat.update(emissiveFactor=[.95, .15, .005])
        mats.append(mat)
    doc = dict(asset=dict(version='2.0', generator='Eternal Wars landscapes.py'), scene=0,
               scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name=path.stem)], meshes=[dict(primitives=primitives)],
               materials=mats, images=[dict(uri='textures/setpiece_stone_'+s+'.png') for s in ('albedo', 'normal', 'orm')],
               textures=[dict(source=i) for i in range(3)], accessors=accessors, bufferViews=views, buffers=[dict(byteLength=len(blob))])
    if detail is not None:
        doc['images'] = [dict(uri=f'textures/{key}.png') for key in detail[2]]
        doc['textures'] = [dict(source=i) for i in range(len(doc['images']))]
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
        phase = u(0, tau)
        shifted = bool(variant)
        holes = [(i+.5, j+.5) for i in range(w) for j in range(h) if (i, j) not in self.cells]
        hot = kind == 'volcano' or (self.biome == 'fire' and kind == 'fissure')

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
            if kind in ('volcano', 'crater'):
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
            if skin == 'magma':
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
            # Talus and fractured edges.
            for k in range(14 if count < 10 else 9):
                x, z = i+u(.112,.888), j+u(.112,.888)
                y, colour, skin = field(x, z)
                if y < 0 or skin == 'magma' or (kind == 'dune' and y > .15):
                    continue
                if kind == 'mound' and self.biome not in ('cold', 'fire') and k % 2 == 0:
                    self.sedge(x, z, y-.06, u(.18,.32))
                s = min(.72*min(x-i, i+1-x, z-j, j+1-z), u(.053,.184))
                tint = mix(colour, self.rng.choice([self.mid, self.top, self.mid]), u(.12,.79))
                self.solid(x, z, y-s*.79, s, s*u(.47,.95), s*u(.99,1.84), tint, u(0,tau), 'chip', 5)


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
    parser.add_argument('--shared', action='store_true', help='Only build shared stone shapes and finishes')
    batch = parser.add_mutually_exclusive_group()
    batch.add_argument('--pools', action='store_true', help='Only build ponds, lakes and mires')
    batch.add_argument('--crags', action='store_true', help='Only build mountains, pillars, ice ridges, ruins and walls')
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    walls = not args.pools and (not args.only or 'wall' in args.only)
    if not (args.pools or args.crags):
        textures(args.out/'textures', walls=walls or any(args.only in key for key in (*SHARED_STONE, *SHARED_STONE.values())))
    pools = ('pond', 'lake', 'mire')
    crags = ('mountain', 'pillars', 'ice-ridge', 'ruins', 'wall')
    made_pools = False
    made_crags = False

    def crag(kind, mesh, pattern, biome):
        nonlocal made_crags
        if not made_crags:
            from crag_materials import materials
            materials(args.out/'textures')
            made_crags = True
        if kind == 'mountain':
            from ridge_landscapes import build
        elif kind in ('pillars', 'ice-ridge'):
            from pillar_landscapes import build
        else:
            from ruin_landscapes import build
        build(args.out/(mesh+'.glb'), pattern, biome, export)

    if walls:
        crag('wall', 'scenery_wall_segment', 'B', 'green')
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
                # Named landmarks have individual recipes and no regional variants.
                if size.startswith('authored-'):
                    continue
                if (args.pools and kind not in pools) or (args.crags and kind not in crags):
                    continue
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
                    if args.shared and name not in SHARED_STONE.values():
                        continue
                    shared_volcano = kind == 'volcano' and name != 'scenery_volcano_large_fire_caldera'
                    if kind in pools:
                        if name not in SHARED_STONE or args.only:
                            from pool_landscapes import build
                            if not made_pools:
                                from pool_materials import materials
                                materials(args.out/'textures')
                                made_pools = True
                            mesh = SHARED_STONE.get(name, name)
                            build(args.out/(mesh+'.glb'), row['footprint'], export)
                    elif kind != 'wall' and not shared_volcano and (name not in SHARED_STONE or args.only):
                        mesh = SHARED_STONE.get(name, name)
                        base = next(part for part in mesh.split('_') if part in BIOMES)
                        if kind in crags:
                            crag(kind, mesh, row['footprint'], base)
                        else:
                            scene = Land(mesh, row['footprint'], base)
                            scene.landscape(kind, variant if name == mesh else 0)
                            if mesh in SHARED_STONE.values():
                                # Leave relief and occlusion in the vertex paint, hue in the material.
                                scene.pts = [(x,y,z, *([min(255, 118 + .72*max(r,g,b))]*3))
                                             for x,y,z,r,g,b in scene.pts]
                            export(args.out/(mesh+'.glb'), scene.pts, scene.faces)
                    label = display_name(biome, kind, size, suffix)
                    writer.writerow([name, row['id'], '; '.join(grounds.split()), row['footprint'], label])
                    total += 1
            print(biome, total, flush=True)


if __name__ == '__main__':
    main()
