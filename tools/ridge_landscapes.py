"""Folded mountain fronts for landscapes.py. One connected slope per blocked mask."""
from math import cos, sin, tau
import random

import numpy as np


# The skyline is a traverse in footprint coordinates, with elevation in hundredths
# of the summit. The same spine serves all finishes of a shared mountain.
RIDGES = {
    'large_cold':        [(0,67,0),(18,66,33),(37,47,83),(45,39,65),(58,45,100),(71,56,56),(100,63,0)],
    'large_cold_spires': [(0,61,0),(21,68,35),(36,60,54),(46,47,100),(52,41,82),(59,42,90),(74,59,32),(100,64,0)],
    'large_dead_spires': [(0,56,0),(21,56,35),(33,46,87),(47,53,61),(56,55,80),(63,48,100),(76,51,39),(100,61,0)],
    'large_dry':         [(0,65,0),(19,69,39),(35,61,74),(49,53,91),(63,44,100),(70,43,66),(100,57,0)],
    'large_fire':        [(0,61,0),(14,64,22),(33,57,75),(42,54,100),(51,52,94),(63,62,47),(77,60,56),(100,66,0)],
    'large_fire_spires': [(0,56,0),(16,59,32),(32,64,61),(39,58,50),(56,52,100),(67,38,77),(78,49,61),(100,64,0)],
    'medium_cold_spires':[(0,55,0),(22,49,32),(36,56,78),(42,49,60),(56,37,100),(61,35,90),(78,49,37),(100,44,0)],
    'medium_deep':       [(0,58,0),(19,60,26),(33,61,66),(51,53,78),(65,43,100),(79,49,44),(100,58,0)],
    'medium_dry':        [(0,58,0),(24,49,36),(38,58,85),(46,58,100),(58,49,78),(69,42,76),(100,48,0)],
    'medium_fire':       [(0,40,0),(28,48,54),(34,58,73),(45,65,59),(58,53,96),(64,44,100),(76,40,43),(100,54,0)],
    'medium_green':      [(0,47,0),(13,49,27),(34,62,93),(45,66,100),(53,53,72),(71,47,57),(100,60,0)],
    'medium_green_spires':[(0,54,0),(29,64,47),(37,66,67),(44,58,59),(55,42,82),(67,33,100),(80,46,35),(100,57,0)],
    'small_cold':        [(0,53,0),(22,49,46),(35,39,90),(48,42,100),(60,44,68),(75,56,51),(100,58,0)],
    'small_cold_spires': [(0,54,0),(22,57,35),(35,59,63),(47,53,56),(58,41,100),(68,36,77),(100,49,0)],
    'small_dead_spires': [(0,60,0),(22,59,39),(37,51,100),(47,39,78),(59,38,65),(69,42,77),(100,56,0)],
    'small_dry':         [(0,53,0),(19,49,36),(29,46,75),(44,44,98),(57,52,100),(73,57,36),(100,41,0)],
    'small_fire_spires': [(0,50,0),(23,52,37),(40,49,58),(51,44,100),(62,32,89),(72,41,59),(100,60,0)],
    'small_green':       [(0,47,0),(29,52,51),(46,46,78),(60,48,100),(67,51,89),(80,57,37),(100,54,0)],
    'small_green_spires':[(0,53,0),(19,57,33),(38,59,100),(51,47,73),(59,38,85),(74,43,43),(100,48,0)],
}


def _surface(rows, rng):
    """Keep triangles inside the mask even where two valley walls meet a path."""
    w, d = len(rows[0]), len(rows)
    n = 16 if w == 4 else 18
    occupied = np.array([[c == 'B' for c in row] for row in rows])
    cells = np.repeat(np.repeat(occupied, n, axis=0), n, axis=1)
    stride = cells.shape[1]+1
    j, i = np.where(cells)
    corner = j*stride+i
    ids, order = np.unique(corner[:, None]+[0, stride, stride+1, 1], return_inverse=True)
    corners = order.reshape(-1, 4)
    flip = rng.random(len(corners)) < .5
    corners[flip] = np.roll(corners[flip], 1, axis=1)
    triangles = corners[:, [0, 1, 2, 0, 2, 3]].reshape(-1, 3)
    z, x = np.divmod(ids, stride)
    # Stagger the sampling lattice while keeping exposed edges just inside
    # the blocked cells. Shared grid vertices remain welded across tile seams.
    dz, dx = rng.uniform(-.23, .23, (2, len(x)))
    around = np.pad(cells.astype(int), 1)
    nw, ne = around[z, x], around[z, x+1]
    sw, se = around[z+1, x], around[z+1, x+1]
    edge = nw+ne+sw+se < 4
    dx[edge] = .05*np.sign((ne+se-nw-sw)[edge])
    dz[edge] = .05*np.sign((sw+se-nw-ne)[edge])
    x, z = (x+dx)/n, (z+dz)/n
    margin = np.minimum.reduce([x, w-x, z, d-z])
    for iz, ix in zip(*np.where(~occupied)):
        margin = np.minimum(margin, np.hypot(np.maximum(0, abs(x-ix-.5)-.5),
                                            np.maximum(0, abs(z-iz-.5)-.5)))
    # Round projecting corners but keep the notches between neighbouring cells.
    padded = np.pad(occupied, 1)
    for iz, ix in zip(*np.where(occupied)):
        for dx in (-1, 1):
            for dz in (-1, 1):
                if padded[iz+1, ix+1+dx] or padded[iz+1+dz, ix+1]:
                    continue
                a = (x-ix-.5)*dx
                b = (z-iz-.5)*dz
                tip = (a > .09) & (b > .09) & (a < .51) & (b < .51)
                distance = .41-np.hypot(a[tip]-.09, b[tip]-.09)
                margin[tip] = np.minimum(margin[tip], distance)
    return x, z, margin, triangles


def _relief(name, x, z, margin, w, d, u):
    """An asymmetric uplift cut by down-slope channels through tilted strata."""
    spires = name.endswith('_spires')
    angle, dip = u(0, tau), u(-.37, .37)
    a, b = np.cos(angle), np.sin(angle)
    px, pz, high = (np.array(RIDGES[name])*[w/100, d/100, 1/100]).T
    # Bend the crest into the shoulders. Cut a steeper cliff on one face.
    thrust = u(-.38, .38)
    bend = np.sin(5.3*x+angle+1.9*z) + .43*np.sin(11*z-8*x+angle)
    offset = z-np.interp(x, px, pz)
    along = x + thrust*offset + .06*bend
    cross = z-np.interp(along, px, pz)+.048*np.cos(8*x+angle)
    slope = (1.07 if spires else .88) * (1+np.sign(cross)*.23*np.sign(thrust))
    uplift = np.interp(along, px, high) - abs(cross)*slope*(.73 if d == 4 else 1)
    # Subsidiary arêtes share their head with the high ridge. Downhill they
    # lose altitude more slowly than the slopes on either side of them.
    for side in (-1, 1):
        for root in np.linspace(.27, .73, w-1):
            sx = (root+u(-.04, .04))*w
            sz, summit = np.interp(sx, px, pz), np.interp(sx, px, high)
            dx = x-sx+.026*bend
            dz = (z-sz)*side
            turn = u(-.54, .54)+(root-.5)*1.6
            drop = summit/u(.39*d, .59*d)
            spur = summit*.95 - abs(dz)*drop - abs(dx-turn*dz)*u(.63, 1.16)
            uplift = np.maximum(uplift, spur+np.minimum(dz, 0)*1.25)
    # Long, branching gullies cut across bedding. The bed dip is reused by
    # the UV charts so bands join across changes in face direction.
    drain = 5.2*along + .59*bend + 1.7*np.sin(z*1.6+angle)
    incision = np.maximum(0, 1-abs(np.sin(drain))*2.7)**1.5
    seams = .51*np.sin(18*x+11*z+angle) + .49*np.sin(26*z-9*x-angle)
    relief = np.maximum(.0, uplift - .067*incision + .018*seams)
    strata = (relief*2.7+dip*x+.16*z + .036*bend)*u(13, 21)
    crags = .019*np.sin(strata) + .007*np.sin(2*strata+.4)
    fringe = .158+.092*bend+.024*seams+.088*np.sin(x*3.2-angle)*np.cos(z*4.3)
    edge = np.clip((margin-fringe)/.46, 0, 1)
    apron = np.maximum(.04, .22 - .17*abs(cross)) + .019*bend
    bed = np.maximum(apron, relief+crags)
    # A finite angle of repose near the toe replaces any vertical tile edges.
    bed = np.minimum(bed, np.maximum(0, margin-fringe)*.78)
    bed = bed * (.48+.52*edge) + .015*seams*edge
    target = {4: 2.28, 5: 2.57, 6: 3.03}[w] * u(.97, 1.03)
    y = (target+.05) * bed/bed.max() - .05
    return y, incision, dip, (a, b)


def _debris(p, margin, incision, rng, width):
    """Loose angular bedding fragments and jointed blocks at the foot of cliffs."""
    u = rng.uniform
    points, faces, shades = [], [], []
    lower = np.flatnonzero((p[:, 1] > .035) & (p[:, 1] < .65) & (margin > .14))
    upper = np.flatnonzero((p[:, 1] > .63) & (p[:, 1] < p[:, 1].max()*.79) & (margin > .28))
    heading = u(0, tau)
    for i in range(width*27):
        cliff = i % 5 == 0
        pool = upper if cliff else lower
        j = max(rng.choices(pool, k=3), key=incision.__getitem__) if i%2 else rng.choice(pool)
        x, y, z = p[j]
        r = u(.11, .26) if cliff else .033+u(0, 1)**2*.125
        r = min(r, margin[j]*.66)
        tall = r*u(.63, 1.08) if cliff else r*u(.49, 1.08)
        tilt, narrow = u(-.21, .21), u(.49, .85)
        tone = u(.75, 1.04)
        angle = heading+u(-.4, .4) if cliff else u(0, tau)
        c, s = cos(angle), sin(angle)
        n = 6 if cliff else 5
        base = len(points)
        angles = [k*tau/n+u(-.32, .32) for k in range(n)]
        for k, (rise, scale) in enumerate([(-.73, 1.04), (.14, 1), (.61, .74)]):
            for a in angles:
                v = scale*r*u(.81, 1.12)
                dx, dz = v*cos(a)+r*rise*tilt, v*sin(a)*narrow
                points.append((x+c*dx-s*dz, y+tall*(rise+u(-.10, .09))+.24*dx, z+s*dx+c*dz))
                shades.append(tone*(.65, .9, 1)[k])
            if k:
                for l in range(n):
                    a, b = base+l, base+(l+1)%n
                    faces.extend([(a, a+n, b), (a+n, b+n, b)])
                base += n
        faces.extend((base, base+l+1, base+l) for l in range(1, n-1))
        # A joint on the steep side of a buttress should continue down into
        # the bed instead of ending in midair. Follow the downhill face more
        # closely at the bottom of the block than along its fractured rim.
        block = np.array(points[-3*n:])
        nearby = p[(abs(p[:, 0]-x) < 1.6*r+.08) & (abs(p[:, 2]-z) < 1.6*r+.08)]
        dx = nearby[:, 0]-block[:, :1]
        dz = nearby[:, 2]-block[:, 2:3]
        j = np.argmin(dx*dx+dz*dz, axis=1)
        drop = np.maximum(0, y-nearby[j, 1]).reshape(3, n).max(axis=0)
        block[:, 1] -= np.concatenate((1.08*drop, .81*drop, .52*drop))
        block[:, 1] = np.maximum(-.097, block[:, 1])
        points[-3*n:] = block.tolist()
    return np.array(points), np.array(faces), np.array(shades)


def _charts(p, normal, zone, dip):
    """Drop the dominant normal axis. Neighbouring faces share chart vertices."""
    axis = np.argmax(abs(normal), axis=1)[:, None]
    x, y, z = p.transpose(2, 0, 1)
    u = np.where(axis == 0, z, x)
    v = np.where(axis == 1, z, -y-dip*x-.16*z)
    uv = np.stack((u, v), axis=2)
    # Each chart has overlap for triangles crossing the nearest chart break.
    origin = np.floor(uv.mean(axis=1, keepdims=True)/1.8)*1.8+.9
    offset = np.stack((zone%2, zone//2), axis=1)[:, None]
    local = uv-origin
    span = np.maximum(1.53, abs(local).max(axis=(1, 2), keepdims=True))
    return .25+.5*offset+.234*local/span


def _neighbours(field, triangles):
    indices = triangles.ravel()
    count = np.bincount(indices, minlength=len(field))
    average = np.repeat(field[triangles].mean(axis=1), 3)
    return np.bincount(indices, average, minlength=len(field))/np.maximum(1, count)


def build(path, pattern, biome, export):
    name = path.stem.removeprefix('scenery_mountain_')
    rows = pattern.split('/')
    w, d = len(rows[0]), len(rows)
    rng = random.Random(name)
    x, z, margin, triangles = _surface(rows, np.random.default_rng(rng.getrandbits(64)))
    y, incision, dip, wind = _relief(name, x, z, margin, w, d, rng.uniform)
    y = .63*y+.37*_neighbours(y, triangles)
    # Retain a sunken lip only along the irregular talus outline.
    triangles = triangles[np.max(y[triangles], axis=1) > -.024]
    surface = np.column_stack((x-w/2, y, z-d/2))
    chips, facets, tones = _debris(surface, margin, incision, rng, w)
    p = np.vstack((surface, chips))
    tris = np.vstack((triangles, facets+len(surface)))
    a, b, c = p[tris].transpose(1, 0, 2)
    raw = np.cross(b-a, c-a)
    def unit(n):
        return n/np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-12)

    flat = unit(raw)
    smooth = np.zeros_like(p)
    for k in range(3):
        np.add.at(smooth, tris[:, k], raw)
    smooth = unit(smooth)
    # Accumulation follows a sheltered slope over several adjoining faces,
    # avoiding a separate patch of snow or moss on each small fracture.
    slope = smooth[:len(surface)]
    for _ in range(3):
        slope = np.column_stack([_neighbours(axis, triangles) for axis in slope.T])
    slope = unit(slope[triangles].sum(axis=1))
    h = (a[:, 1]+b[:, 1]+c[:, 1])/3
    level = h[:len(triangles)]
    deposit = slope[:, 1]+.16*(slope[:, 0]*wind[0]+slope[:, 2]*wind[1])
    zone = np.where(h < .30, 0, 1)
    zone[:len(triangles)] = np.where((deposit+.27*level/y.max() > .65) & (level > .14),
                                     2, zone[:len(triangles)])
    zone[len(triangles):] = np.where(h[len(triangles):] < .26, 0, 1)
    uv = _charts(p[tris], flat, zone, dip)
    # Occlusion in narrow cuts and along the talus. Keep local stone nearly
    # neutral because a single GLB can carry several regional finishes.
    convex = np.tanh(14*(y-_neighbours(y, triangles)))
    tone = .84+.12*np.clip(y/y.max(), 0, 1)-.17*incision+.052*np.sin(11*(y+dip*x+.16*z))+.13*convex
    values = np.concatenate((tone, tones)) * np.clip(.75+p[:, 1]*1.3, .64, 1)
    paint = np.clip(values[:, None]*[251, 250, 248], 0, 255)
    # Creases in steep walls and small fractured blocks retain sharper edges.
    normals = smooth[tris]
    crease = (normals * flat[:, None]).sum(axis=2) < .38
    crease[len(triangles):] = True
    normals[crease] = unit((normals*.21+flat[:, None]*.79)[crease])
    corners = np.concatenate((p[tris], paint[tris], normals, uv), axis=2)
    data, indices = np.unique(corners.reshape(-1, 11), axis=0, return_inverse=True)
    assert len(tris) <= (14000 if w == 4 else 20000)
    return export(path, data[:, :6], {'stone': indices.reshape(-1, 3)},
                  detail=(data[:, 6:9], data[:, 9:], ('crag_'+biome, 'crag_normal', 'crag_orm')))
