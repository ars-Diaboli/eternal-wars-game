"""Recessed pools in irregular cell masks. A single opaque material covers the whole bank and bed."""
from math import atan2, cos, floor, hypot, sin, tau
import random

import numpy as np

from pool_plants import clump


def _soft_min(a, b, radius):
    return min(a, b) - .25 * max(0, radius - abs(a-b))**2 / radius


def _clip(vertices, level, above):
    """Intersect the height field with a contour, interpolating shared edges identically."""
    clipped = []
    for i, b in enumerate(vertices):
        a = vertices[i-1]
        if (a[2] < level) != (b[2] < level):
            low, high = (a, b) if a[2] < b[2] else (b, a)
            t = (level-low[2]) / (high[2]-low[2])
            clipped.append((low[0]+t*(high[0]-low[0]), low[1]+t*(high[1]-low[1]), level))
        if (b[2] >= level) == above:
            clipped.append(b)
    return clipped


class Basin:
    def __init__(self, stem, pattern):
        self.rng = random.Random(stem)
        self.u = self.rng.uniform
        self.phase = self.u(0, tau)
        self.biome = stem.split('_')[-1]
        self.mire = '_mire_' in stem
        self.rows = pattern.split('/')
        self.w, self.h = len(self.rows[0]), len(self.rows)
        self.holes = [(i+.5, j+.5) for j, row in enumerate(self.rows)
                      for i, cell in enumerate(row) if cell != 'B']
        self.cells = self.w*self.h - len(self.holes)
        self.points, self.uv, self.faces = [], [], []
        self.bank = []
        # Lower the shelf on smaller pools. All water lies above the terrain contact.
        self.level = .077 + .0045*self.cells
        self.width = .154 if self.h == 1 else .212

    def clearance(self, x, z):
        border = _soft_min(min(x, self.w-x), min(z, self.h-z), .42)
        for i, j in self.holes:
            d = hypot(max(0, abs(x-i)-.5), max(0, abs(z-j)-.5))
            border = _soft_min(border, d, .32)
        return border

    def distance(self, x, z):
        """Signed depth in cells. Break the rectangular banks into headlands, bars and bays."""
        p = self.phase
        a, b = 2*x/self.w-1, 2*z/self.h-1
        r = hypot(a, b)
        wave = .046*sin(6*x-3*z+p)*cos(5*z+p) + .022*sin(13*x+9*z+p) + .012*cos(23*z-16*x)
        meander = .105*sin(4*atan2(b, a)+p) + .067*cos(6*z+3*x+p)
        rim = self.width + .078
        clearance = self.clearance(x, z)
        d = clearance-rim
        if self.mire:
            d -= .07 + .115*sin(5*x+3*z+p)*cos(5*z-p)
        else:
            ellipse = (1-r+meander)*self.h*.5 - rim*.8
            d = _soft_min(d, ellipse, .15)
        if self.biome == 'spring':
            d = min(d, hypot(a+.26, b-.1)*self.h*.48-.045)
        return min(d+wave, clearance-self.width-.024)

    def add(self, x, z, y, colour, uv=None):
        if self.rows[floor(z)][floor(x)] != 'B':
            raise ValueError(f'Outside footprint at {x}, {z}')
        self.points.append((x-self.w/2, y, z-self.h/2, *colour))
        self.uv.append(uv if uv else (.045+.91*x/self.w, .045+.16*z/self.h))
        return len(self.points)-1

    def tri(self, a, b, c):
        self.faces.append((a, b, c))

    def bed(self):
        # Two overlapping strips. The water stops below the bank crest, and the bank
        # continues below the surface so neither distance switch opens a bright crack.
        cache = {}
        def place(pt, water):
            key = pt, water
            if key in cache:
                return cache[key]
            x, z, d = pt
            grain = sin(6*x+8*z+self.phase)*cos(4*x-7*z)+.45*sin(27*x-13*z)
            if water:
                reach = min(.55, self.h*.167)
                deep = min(1, max(0, d/reach))
                light = (1.11-.58*deep**.8+.052*grain) * min(1, .54+5*max(0, d))
                if self.biome == 'cold':
                    light = .81 + .11*light + .035*grain
                colour = (255*light*(1-.24*deep), 255*light*(1-.07*deep), 255*light)
                y, v = self.level, .534+.432*z/self.h
                u = .029+.942*x/self.w
            else:
                t = max(0, -d/self.width)
                crest = .029+.018*grain+.012*sin(5*x+self.phase)
                y = self.level + max(.015, crest)*min(1, t*3.3) - max(d, 0)*.97
                # The last quarter is the buried footing. On a slope, part of this
                # darker layer can show on the downhill side (ADR-778).
                y = y*min(1, (.76-t)*2.22) if t <= .76 else -.38*(t-.76)/.24
                light = min(.91, .42+1.23*t, 1.48-t) + .08*grain
                colour = (255*light, 255*light, 255*light)
                # Fold the strip at cell boundaries so a five-tile lake can use
                # the same fine gravel as a small pond without crossing atlas seams.
                u = .029+.942*abs(x/2 % 2 - 1)
                v = .278+.194*abs((z*2 + min(y, 0)*1.6) % 2 - 1)
                if d == 0:
                    self.bank.append((x, z))
            cache[key] = self.add(x, z, y, colour, (u, v))
            return cache[key]

        def surface(poly, water):
            indices = [place(pt, water) for pt in poly]
            for i in range(2, len(indices)):
                self.tri(indices[0], indices[i-1], indices[i])

        n = 14 if self.h == 1 else 12 if self.cells < 7 else 10
        grid = {}
        for i in range(self.w*n+1):
            for j in range(self.h*n+1):
                x, z = i/n, j/n
                grid[i, j] = x, z, self.distance(x, z)
                if not i or not j:
                    continue
                a, b, c, e = grid[i-1,j-1], grid[i-1,j], grid[i,j], grid[i,j-1]
                for face in ((a,b,c), (a,c,e)):
                    surface(_clip(face, -.044, True), True)
                    bank = _clip(_clip(face, -self.width, True), .055, False)
                    crest = -self.width*.3
                    foot = -self.width*.76
                    surface(_clip(bank, foot, False), False)
                    surface(_clip(_clip(bank, foot, True), crest, False), False)
                    surface(_clip(_clip(bank, crest, True), 0, False), False)
                    surface(_clip(bank, 0, True), False)

    def stone(self, x, z, radius, angle, tall):
        """Embed an asymmetric, tilted stone into the bank, with a damp lower face."""
        u = self.u
        stone = {'dry': (189, 147, 101), 'cold': (141, 160, 173), 'deep': (116, 113, 120),
                 'dead': (129, 114, 105)}.get(self.biome, (140, 134, 116))
        depth, tilt, value = u(.49,.85), u(-.24,.24), u(.55,.99)
        height = radius*tall
        n = 7 if radius > .11 else 5
        outline = [(cos(tau*i/n)*u(.76,1), sin(tau*i/n)*u(.75,1)) for i in range(n)]
        for j, (h, scale, shade) in enumerate(((0,1,.35), (.73,.93,.79), (1,.53,1.09))):
            row = []
            for a,b in outline:
                dx, dz = radius*(scale*a+.14*h), radius*scale*b*depth
                y = .025+(self.level-.025)*min(1,h*1.35)+height*h*(1+tilt*a)
                colour = (242,247,252) if self.biome == 'cold' and j == 2 else stone
                gain = shade*value*u(.91,1.08)
                uv = (.29+.35*x/self.w+.051*dx/radius+.039*h, .079+.050*dz/radius+.084*h)
                row.append(self.add(x+dx*cos(angle)-dz*sin(angle), z+dx*sin(angle)+dz*cos(angle),
                                    y, tuple(c*gain for c in colour), uv))
            if j:
                for i in range(n):
                    self.tri(prev[i-1],row[i-1],prev[i])
                    self.tri(prev[i],row[i-1],row[i])
            prev = row
        for i in range(2,n):
            self.tri(row[0],row[i],row[i-1])

    def scatter(self):
        u, rng = self.u, self.rng
        bare = self.biome in ('cold','deep','dead','dry')
        spring = self.biome == 'spring'
        rng.shuffle(self.bank)
        centres = []
        for x,z in self.bank:
            if any(hypot(x-a,z-b) < .41 for a,b in centres):
                continue
            centres.append((x,z))
            angle = atan2(self.distance(x,z+.03)-self.distance(x,z-.03),
                          self.distance(x+.03,z)-self.distance(x-.03,z))
            nx, nz = cos(angle), sin(angle)
            stone_size = u(.078,.181) * (1.17 if bare else 1)
            for i in range(rng.randint(5,9)):
                side, step = u(-.26,.26), u(-.145,.11)
                px, pz = x+nx*step+nz*side, z+nz*step-nx*side
                size = min(self.clearance(px,pz)*.74, stone_size*(1 if not i else u(.23,.69)))
                if size > .021 and -.145 < self.distance(px,pz) < .125:
                    self.stone(px,pz,size,angle+u(.9,2.1),u(.42,1.11))
            if self.biome != 'cold' and (not bare or rng.random() < .41):
                for i in range(rng.randint(2,4) if self.mire else rng.randint(1,2)):
                    side = u(-.19,.19)
                    px,pz = x+nz*side, z-nx*side
                    height = min(1.59*self.clearance(px,pz),u(.14,.37))
                    if height < .11 or self.distance(px,pz) < -.105:
                        continue
                    style = 'dry' if bare else rng.choice(['sedge','reed','rush','reed'])
                    clump(self.add,self.tri,rng,px,pz,self.level,angle,height,style)
            if not bare and not spring and (self.mire or rng.random() < .33):
                px,pz = x+nx*.193,z+nz*.193
                if self.distance(px,pz) > .14:
                    clump(self.add,self.tri,rng,px,pz,self.level,angle,u(.22,.34),'pad')
            if len(centres) >= 2 + self.cells + self.h:
                break


def build(path, pattern, export):
    mesh = Basin(path.stem, pattern)
    mesh.bed()
    mesh.scatter()
    finish = 'pool_ice' if mesh.biome == 'cold' else 'pool'
    textures = ('lake_'+mesh.biome, finish+'_normal', finish+'_orm')
    return export(path, mesh.points, {'stone': mesh.faces}, detail=(None, np.array(mesh.uv), textures))
