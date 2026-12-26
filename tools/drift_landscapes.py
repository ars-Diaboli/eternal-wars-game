"""Impact basins, windblown sand and barrows for landscapes.py."""
from math import cos, sin, tau
import random

import numpy as np

from ridge_landscapes import _charts, _neighbours, _surface


# Fitted heights in cells, including the part seated in the terrain. The large
# frost barrow and both crater meshes also carry the other terrain finishes.
HEIGHT = {
    'crater_large_dead': .816, 'crater_medium_dead': .864,
    'dune_large_dry': .787, 'dune_medium_dry': .789,
    'mound_large_cold': .713, 'mound_large_wet': .902,
    'mound_small_cold': .576, 'mound_small_dead': .617,
    'mound_small_deep': .690, 'mound_small_dry': .673,
    'mound_small_fire': .545, 'mound_small_green': .739,
    'mound_small_moor': .698, 'mound_small_wet': .687,
}


def _crater(x, z, width, phase):
    """A slumped oblique rim with a breach, ejecta rays and scoured inner beds."""
    large = width == 4
    a = (x+.055*width)/(width*.311)
    b = (z-.032*width)/(width*.277)
    theta = np.arctan2(b, a)
    distance = np.hypot(a, b)
    contour = 1+.115*np.sin(3*theta+phase)+.053*np.cos(5*theta)+.024*np.sin(11*theta)
    radius = distance/contour
    exposed = .5+.5*np.cos(theta+(.97 if large else 2.45))
    breach = np.maximum(0, np.cos(theta-(1.14 if large else .13)))**10
    fractures = np.sin(12*theta+phase+.7*radius)+.61*np.cos(22*theta-2*radius)
    rim = (.68+.28*exposed+.096*np.sin(4*theta+1.9)+.064*fractures)*(1-.60*breach)
    inner = np.clip((radius-.64)/.31, 0, 1)
    lip = np.maximum(.0, radius-.97)
    layers = .036*np.sin(29*radius+3*b)+.018*np.sin(47*radius+fractures)
    slope = rim*inner**1.5*np.exp(-2.95*lip)
    # The placement origin is the lowest occupied tile. Give the basin enough
    # depth below its floor to clear a rolling meadow, tapering into the apron.
    bed = np.clip((1.55-radius)*2.1, 0, 1)
    height = .062 + .24*bed + .055*distance + slope + layers*np.minimum(1, inner+lip)
    height -= .066*np.maximum(0, fractures)*np.clip(lip*7, 0, 1)
    # Keep the floor legible against the brighter lip from the overhead camera.
    light = .51+.24*np.clip(radius, 0, 1)+.22*inner+.032*fractures
    return height, light


def _dune(x, z, width):
    """A chain of crescentic dunes. The upwind ramp is longer than the slip face."""
    if width == 6:
        crests = [(-1.61, -.92, 1.50, .72), (-.12, -.18, 1.67, 1.03), (1.69, .74, 1.42, .69)]
    else:
        crests = [(-1.14, -.44, 1.38, .77), (.09, -.12, 1.46, 1), (1.39, .50, 1.19, .45)]
    top = np.zeros_like(x)
    for cx, cz, span, scale in crests:
        t = (x-cx)/span
        slip = z-cz-.17*t-.47*t*t-.053*np.sin(4.4*t)
        breadth = np.maximum(0, 1-abs(t)**1.72)
        body = np.maximum(0, breadth-np.where(slip > 0, 2.36*slip, -1.32*slip))
        top = np.maximum(top, scale*body**1.27)
    flow = z-.33*x+.107*np.sin(2.5*x+.8*z)
    ripples = .014*np.sin(33*flow+.35*np.sin(7*x))+.007*np.cos(47*flow+1.35*x)
    # Keep the low saddles between slip faces visible over windblown terrain.
    return .305 + .052*np.cos(4*flow) + top + ripples, .85+.15*top+.045*np.cos(7*flow)


def _turf(width, phase, rng):
    """Concentric edges taper into the soil around the entire barrow."""
    n, rings = (34, 13) if width == 1 else (61, 25)
    a = np.arange(n)*tau/n
    boundary = .477+.017*np.sin(3*a+phase)+.014*np.cos(5*a-phase)+.013*np.sin(8*a+phase)
    weight = np.arange(1, rings+1)[:, None]/rings
    random = np.random.default_rng(rng.getrandbits(64))
    angle = a+random.uniform(-.24, .24, (rings, n))*tau/n
    r = weight+random.uniform(-.22, .22, (rings, n))/rings
    r[-1] = 1
    radius = r*width*np.minimum(.493, boundary)
    x = np.r_[0, (radius*np.cos(angle)).ravel()]
    z = np.r_[0, (radius*np.sin(angle)).ravel()]
    margin = np.r_[.46, (1-r).ravel()*.46]*width
    tris = [(0, 1+(j+1)%n, 1+j) for j in range(n)]
    for i in range(1, rings):
        for j in range(n):
            b, c = 1+(i-1)*n+j, 1+(i-1)*n+(j+1)%n
            tris.extend([(b, c, b+n), (b+n, c, c+n)])
    return x, z, margin, np.array(tris)


def _barrow(x, z, width, phase, biome):
    """Tilted peat and turf, undercut on one side and banked on the other."""
    a = (x*cos(phase)+z*sin(phase))*2/width
    b = (z*cos(phase)-x*sin(phase))*2/width
    radius = np.hypot(a+.13, 1.21*b-.086)
    crown = np.maximum(0, 1.08-radius**1.6-.23*a)
    toe = np.maximum(0, .56-np.hypot(a-.27, b+.41)**1.53)
    split = np.maximum(0, 1-6*abs(b+.25-.27*a-.035*np.sin(6*a)))
    folds = .059*np.sin(8*a+3*b)+.036*np.sin(13*b-6*a)+.019*np.cos(21*a+9*b)
    y = .095 + np.maximum(crown, toe) + folds - .17*split*np.clip(1.2-a, 0, 1)
    if biome == 'wet':
        # Two raised tussocks around a wet notch.
        y += .24*np.cos(6.7*a+1.5*b) - .19*np.sin(5.2*b)
    elif biome in ('fire', 'deep', 'dead'):
        # Hard beds split along parallel joints.
        y += .17*np.tanh(9*np.sin(7*a-2*b))+.13*a
    elif biome in ('green', 'moor'):
        y += .19*np.cos(6*a-2*b) + .11*np.sin(9*b+phase)
    elif biome == 'dry':
        y += .34*a-.17*abs(b)
    return y, .73+.17*y+.56*folds-.12*split


class Drift:
    """A continuous soil surface with stones, roots and tufts seated in its faces."""
    def __init__(self, name, rows, biome):
        rng = self.rng = random.Random(name)
        self.width = w = len(rows[0])
        self.kind = name.split('_')[0]
        self.biome = biome
        phase = self.phase = rng.uniform(0, tau)
        if self.kind == 'mound':
            x, z, margin, tris = _turf(w, phase, rng)
            field, tone = _barrow(x, z, w, phase, biome)
        else:
            x, z, margin, tris = _surface(rows, np.random.default_rng(rng.getrandbits(64)))
            x, z = x-w*.5, z-len(rows)*.5
            if self.kind == 'crater':
                field, tone = _crater(x, z, w, phase)
            else:
                field, tone = _dune(x, z, w)
        # Feather the apron down into the surface, even around the concave
        # corners of the dune masks. No exposed vertical skirt.
        weather = np.sin(8*x+phase-4*z)+.61*np.cos(13*z+7*x)+.3*np.sin(29*x-9*z)
        scale = min(1, w*.44)
        edge = margin - scale*(.073+.024*weather)
        if self.kind == 'dune':
            edge += .058*np.sin(4.2*x+2*z)+.045*weather
        if self.kind == 'mound':
            edge = margin
            field = np.maximum(.11, field)
        apron = np.clip(edge/(.46*scale), 0, 1)
        field = .73*field+.27*_neighbours(field, tris)
        y = field * apron**.96
        y = np.minimum(y, np.maximum(0, edge)*(1.55 if w>2 else 1.92/scale))
        y = y/y.max()*HEIGHT[name] - .044
        # Sample the original triangles before adding the loose material.
        self.surface = np.column_stack((x, y, z))
        a, b, c = self.surface[tris].transpose(1, 0, 2)
        self.a, self.ab, self.ac = a, b-a, c-a
        self.area = self.ab[:, 0]*self.ac[:, 2]-self.ab[:, 2]*self.ac[:, 0]
        self.margin = margin
        self.points = list(self.surface)
        self.tri = list(tris if self.kind=='mound' else tris[y[tris].max(axis=1)>-.017])
        self.base = len(self.tri)
        self.shades = list((tone+.035*weather)*np.clip(.76+apron*.24, .76, 1))
        self.zones = [0]*self.base

    def bed(self, x, z):
        """Return the exact rendered surface height, including sloping faces."""
        dx, dz = x-self.a[:, 0], z-self.a[:, 2]
        u = (dx*self.ac[:, 2]-dz*self.ac[:, 0])/self.area
        v = (dz*self.ab[:, 0]-dx*self.ab[:, 2])/self.area
        hit = np.flatnonzero((u>=-1e-8) & (v>=-1e-8) & (u+v<=1.00000001))
        if not len(hit):
            return -.044
        i = hit[0]
        return self.a[i, 1]+u[i]*self.ab[i, 1]+v[i]*self.ac[i, 1]

    def ring(self, points, shade, zone, previous=None, close=False):
        start = len(self.points)
        self.points.extend(points)
        n = len(points)
        self.shades.extend([shade]*n)
        if previous is not None:
            for i in range(n):
                j = (i+1)%n
                self.tri.extend(((previous+i, start+i, previous+j), (start+i, start+j, previous+j)))
            self.zones.extend([zone]*(2*n))
        if close:
            self.tri.extend((start, start+i+1, start+i) for i in range(1, n-1))
            self.zones.extend([zone]*(n-2))
        return start

    def stone(self, index, r, ledge):
        """Angular, partially buried blocks and their broken-off fragments."""
        x, y, z = self.surface[index]
        u = self.rng.uniform
        r = min(r, .68*self.margin[index])
        angle = self.phase+u(-.35, .35) if ledge else u(0, tau)
        narrow = u(.33, .63) if ledge else u(.58, .92)
        h = r*u(.49, .96)
        tilt = u(-.22, .22)
        tone = u(.71, 1)
        n = 6 if ledge else 5
        shape = []
        for i in range(n):
            a = tau*i/n+u(-.25, .25)
            dx, dz = r*cos(a)*u(.84, 1.13), narrow*r*sin(a)*u(.87, 1.17)
            vx, vz = dx*cos(angle)-dz*sin(angle), dz*cos(angle)+dx*sin(angle)
            ground = self.bed(x+vx, z+vz)
            shape.append((vx, vz, min(0, ground-y), tilt*dx+u(-.075, .075)*r))
        prev = None
        for k, (rise, size, drop, value) in enumerate([(-.35, 1, 1, .53), (.22, .97, .68, .84), (.68, .69, .43, 1)]):
            points = [(x+vx*size, max(-.057, y+rise*h+drop*slope+dy), z+vz*size) for vx, vz, slope, dy in shape]
            prev = self.ring(points, value*tone, 1, prev, close=k==2)

    def root(self, angle, reach, width):
        """Split a sinuous exposed root as it dives back under the sod."""
        u = self.rng.uniform
        for side in (-1, 1):
            prev = None
            for j in range(0 if side==-1 else 4, 10):
                t = j/9
                turn = angle+.25*sin(7*t+angle)+side*.77*max(0, t-4/9)
                distance = reach*(.15+.81*t)
                x, z = distance*cos(turn), distance*sin(turn)
                y = self.bed(x, z)
                radius = width*(1-.79*t)*(.77 if side==1 else 1)
                y += radius*(.42 if 0<j<9 else -.81)
                ring = [(x-radius*sin(turn)*cos(a), y+radius*sin(a), z+radius*cos(turn)*cos(a))
                        for a in (k*tau/5 for k in range(5))]
                prev = self.ring(ring, .52+.08*sin(4*t), 0, prev)

    def reeds(self, idx, length):
        x, y, z = self.surface[idx]
        u = self.rng.uniform
        for j in range(7):
            angle = j*2.4+self.phase
            h = length*u(.69, 1.24)
            bend = u(.32, .94)
            prev = None
            for t, size, light in [(-.09, .052, .57), (.59, .036, .87), (1, .004, .98)]:
                dx = h*(cos(angle)*bend*t*t+.17*t)
                dz = h*sin(angle)*bend*t*t
                ring = [(x+dx+size*h*cos(a), y+t*h, z+dz+size*h*sin(a))
                        for a in (k*tau/3+angle for k in range(3))]
                prev = self.ring(ring, light, 2, prev)

    def decorate(self):
        u, pick = self.rng.uniform, self.rng.choice
        x, y, z = self.surface.T
        w = self.width
        if self.kind == 'mound':
            wet = self.biome in ('moor', 'wet', 'green')
            sites = np.flatnonzero((self.margin>.13*w) & (y>.1) & (y<.56))
            for j in range(2*w if wet else 1 if self.biome=='dead' else 0):
                self.root(self.phase+j*2.39, w*u(.33, .455), u(.018, .037)*w**.47)
            for _ in range(w*4 if wet else 0):
                self.reeds(pick(sites), u(.08, .125)*w**.52)
            number = (17 if wet else 31)*w
            scale = w**.65
            sites = np.flatnonzero((self.margin>.058*w) & (y>.016) & (y<.92*y.max()))
        elif self.kind == 'crater':
            number, scale = 45*w, 1.65
            sites = np.flatnonzero((self.margin>.13) & (y>.048))
        else:
            number, scale = 8*w, .90
            sites = np.flatnonzero((self.margin>.12) & (y>.009) & (y<.123))
        for j in range(number):
            idx = pick(sites)
            ledge = j%5==0 and self.kind!='dune'
            radius = u(.083, .147) if ledge else .017+.061*u(0, 1)**2
            self.stone(idx, radius*scale, ledge)

    def save(self, path, height, export):
        p, triangles = np.array(self.points), np.array(self.tri)
        p[:, 1] *= height/np.ptp(p[:, 1])
        a, b, c = p[triangles].transpose(1, 0, 2)
        raw = np.cross(b-a, c-a)
        smooth = np.zeros_like(p)
        for i in range(3):
            np.add.at(smooth, triangles[:, i], raw)
        flat = _unit(raw)
        smooth = _unit(smooth)
        normals = smooth[triangles]
        average = _unit(normals[:self.base].sum(axis=1))
        y = (a[:self.base, 1]+b[:self.base, 1]+c[:self.base, 1])/3
        zone = np.array(self.zones)
        if self.kind == 'dune':
            zone[:self.base] = 2
        elif self.kind == 'crater':
            zone[:self.base] = np.where((average[:, 1]<.69) | (y>.47), 1, 0)
            zone[:self.base][(average[:, 1]>.76) & (y>.26)] = 2
        else:
            zone[:self.base] = np.where(average[:, 1]<.41, 1, 0)
            zone[:self.base][(average[:, 1]+.23*y/height>.66) & (y>.055)] = 2
        edge = (normals * flat[:, None]).sum(axis=2)<.38
        edge[self.base:] |= zone[self.base:, None]==1
        normals[edge] = _unit((normals*.17+flat[:, None]*.83)[edge])
        uv = _charts(p[triangles], flat, zone, .145)
        if self.kind == 'mound':
            # Use a whole tile at barrow scale. Every near-vertical bank and
            # upright root still gets an independent side projection.
            axis = np.argmax(abs(flat)+.55*abs(_unit(normals.sum(axis=1))), axis=1)[:, None]
            x, y, z = p[triangles].transpose(2, 0, 1)
            side = np.stack((np.where(axis==0, z, x), np.where(axis==1, z, .43*height-y)), axis=2)
            uv = .25+.5*np.stack((zone%2, zone//2), axis=1)[:, None]+side*(.462/self.width)
        elif self.kind == 'dune':
            # Keep the ripple atlas continuous over the slip face and the
            # shallow ramp. Warp V along wind direction to follow the crests.
            x, _, z = p.T
            v = z-.33*x+.107*np.sin(2.5*x+.8*z)
            chart = np.column_stack((.25+.46*x/self.width, .75+.229*v/max(abs(v))))
            uv[:self.base] = chart[triangles[:self.base]]
        shades = np.clip(np.asarray(self.shades)[:, None]*[252, 249, 246], 0, 255)
        data = np.concatenate((p[triangles], shades[triangles], normals, uv), axis=2)
        data, idx = np.unique(data.reshape(-1, 11), axis=0, return_inverse=True)
        return export(path, data[:, :6], {'stone': idx.reshape(-1, 3)},
                      detail=(data[:, 6:9], data[:, 9:], ('drift_'+self.biome, 'drift_normal', 'drift_orm')))


def _unit(a):
    return a/np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-12)


def build(path, pattern, biome, export):
    name = path.stem.removeprefix('scenery_')
    drift = Drift(name, pattern.split('/'), biome)
    drift.decorate()
    return drift.save(path, HEIGHT[name], export)
