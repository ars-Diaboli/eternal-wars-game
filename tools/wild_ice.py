"""One-cell winter obstacles, formed in tile units on the shared ice finish."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from cinder_detail import finish, join, lid
from farm_scenery import radial, vec
from scenery_parts import up
from stone_scenery import export, slate
from terrain_formations import Formation
from winter_detail import deep, drift, frost, icicles, plate, rime, timber, white

# Radius at maximum growth and any turn is limited again by Formation.footprint_scale.
SPANS = {
    "serac": (.69, .68, .66),
    "sastrugi": (.76, .31, .63),
    "snag": (.68, .62, .61),
    "fault": (.73, .43, .67),
    "table": (.71, .49, .69),
}


def serac(p):
    """High fracture planes taper into shoulders scoured by running meltwater."""
    u = p.rng.uniform
    for x, z, w, d, height, lean in (
            (-.109, -.088, .149, .156, .658, -.093), (.121, -.124, .146, .107, .534, .075),
            (.103, .063, .108, .141, .387, -.034), (-.198, .087, .108, .117, .319, -.069),
            (-.018, .153, .097, .082, .247, -.086)):
        joints = []
        for i in range(10):
            a = (i+u(-.16, .16))*tau/10
            q = radial(a)*u(.81, 1.12)
            joints.append((q*vec([w, 0, d]), .154*q[0]-.21*q[2]+u(-.066, .068)))
        last = []
        for t, scale, colour in ((0, 1.16, deep), (.28, .89, deep*.95), (.46, .843, frost*.54),
                                 (.54, .749, frost*.45), (.59, .878, frost*.79), (.84, .699, frost*.74),
                                 (.98, .562, frost), (1, .446, white)):
            ring = [vec([x+lean*t, height*t*(1+dip*t), z-.035*t])+q*scale*u(.926, 1.071)
                    for q, dip in joints]
            if last:
                join(p, last, ring, colour, [.76+.21*cos(i*2.39) for i in range(len(ring))])
            last = ring
        lid(p, last, white*.85)
    for i in range(8):
        a = i*2.4
        plate(p, .241*cos(a), .261*sin(a), .101, .057, u(.061, .197), a, -.049, 6)
    drift(p, .193, .084, .132, .107, .087, sides=10)
    drift(p, .114, .212, .204, .091, .083, sides=10)
    drift(p, .211, -.114, .111, .162, .146, sides=10)
    drift(p, -.209, -.11, .131, .176, .099, sides=10)


def sastrugi(p):
    """A crosswind carves hard flutes with an undercut lip over the blue-grey trough."""
    # The long axis follows the prevailing wind. Shorter tongues form in the lee.
    section = [(-1, 0), (-.76, .24), (-.42, .69), (-.13, .947), (.19, 1),
               (.53, .89), (.25, .66), (.34, .41), (.64, .192), (1, 0)]
    snow = [deep, frost*.73, white*.77, white, white, white*.98, frost*.47,
            deep*1.51, frost*.73, white*.84]
    for j, (cx, cz, width, span, h, count) in enumerate((
            (-.089, -.185, .231, .103, .138, 10), (.025, -.078, .328, .126, .31, 14),
            (-.015, .068, .369, .128, .267, 15), (.092, .197, .214, .106, .172, 10),
            (-.151, .209, .123, .071, .094, 7))):
        rows = []
        for i in range(count+1):
            t = i/count
            x = cx+width*(2*t-1)
            z = cz+.041*sin(x*9+.39*j)+.013*sin(x*23+j)
            crest = sin(t*tau/2)**.71*(.62+.71*t+.11*sin(12*t+j)) if 0 < t < 1 else 0
            width_at_x = .239+.761*crest
            # Unfold the undercut as each slender tongue meets the ground.
            fold = min(1., crest*1.41)
            row = []
            for k, (u, v) in enumerate(section):
                lateral = fold*u+(1-fold)*(k/4.5-1)
                row.append([x+v*.019*crest, h*v*crest, z+span*lateral*width_at_x])
            rows.append(row)
        pts = np.array(rows)
        along, across = np.gradient(pts, axis=(0, 1))
        normals = np.cross(across, along)
        normals /= np.linalg.norm(normals, axis=2, keepdims=True)
        for i, row in enumerate(pts):
            for k, point in enumerate(row):
                n = len(p.vertices)
                p.vertices.append((point, normals[i, k], (i/count, k/10), snow[k]))
                if i and k:
                    a = n-len(section)
                    p.faces.extend([(a-1, a, n), (a-1, n, n-1)])
    drift(p, -.118, .026, .243, .256, .089, sides=11)
    drift(p, .126, -.013, .248, .232, .081, sides=11)


def snag(p):
    """A stripped pine is held at an angle by the ice around its root plate."""
    u = p.rng.uniform
    foot = vec([-.094, 0, -.034])
    trunk = [foot, vec([-.056, .161, .027]), vec([.052, .314, .021]),
             vec([.082, .486, -.038]), vec([.131, .559, -.048])]
    last = []
    grain = [u(.41, 1.38) for _ in range(12)]
    for level, (centre, radius) in enumerate(zip(trunk, (.123, .078, .058, .042, .039))):
        ring = []
        for i in range(12):
            q = centre+radial(i*tau/12+.087*level)*radius*u(.88, 1.19)
            if level == len(trunk)-1:
                q = q+up*u(-.057, .109)
            ring.append(q)
        if last:
            join(p, last, ring, timber, grain)
        last = ring
    lid(p, last, timber*2.1)
    for i in range(6):
        d = radial(.38+i*2.4)
        root = foot+d*u(.165, .239)+up*.034
        p.stem(trunk[1], root, .049, timber*.67, 6, .022)
        p.stem(root, root+.072*d-up*.029, .023, timber*.52, 5, .009)
        # Each snapped bough forks once, with a short stripped stub.
        t = .16+.133*i
        a = trunk[2]*(1-t)+trunk[3]*t+up*u(-.046, .012)
        b = a+d*u(.071, .153)+up*u(-.064, .059)
        tip = b+d*(.096+.045*sin(i))+up*u(.049, .111)
        elbow = (b+tip)*.5+radial(i*2.7)*.033-up*.022
        p.stem(a, b, .031, timber*.68, 6, .018)
        p.stem(b, elbow, .019, timber, 5, .014)
        p.stem(elbow, tip, .015, timber*.62, 5, .006, True)
        p.stem(b, b+d*.049+radial(i)*.047-up*(.039+.041*cos(i)), .015, timber*.58, 5, .005)
        if i%2 == 0:
            p.stem(a+up*.027, b+up*.014, .015, white*.72, 5, .008)
            if i < 4:
                icicles(p, .68*a+.32*b, .29*a+.71*b, 3, .098, .014)
            else:
                sprig = elbow+d*.05-up*.067
                p.stem(elbow, sprig, .011, timber*.67, 5, .007)
                p.stem(sprig, sprig+.032*d+up*.061, .008, timber*.78, 5, .003)
    for i in range(8):
        x = -.211+i*.061
        z = (-1)**i*(.143+.068*cos(i*.61))
        plate(p, x, z, .136, .097, u(.066, .169), .63, -.037, 6)
    drift(p, -.126, .103, .171, .148, .16)
    drift(p, .147, -.105, .203, .164, .134)
    drift(p, -.219, -.119, .099, .192, .096)
    drift(p, .074, .146, .171, .122, .094)


def fault(p):
    """A raised hanging wall and a shorter slumped shelf share one sinuous shear."""
    for side in (-1, 1):
        previous = []
        for i in range(16):
            t = i/15
            x = (t-.5)*.702
            z = .083*sin(x*8)+.026*sin(x*28)+.011*sin(x*53)
            r = (.024+.27*sin(t*tau/2)**.56)
            weight = sin(t*tau/2)**.61 if 0 < t < 1 else 0
            h = (.36-.074*side)*weight*(.89-.21*sin(x*11))
            contour = ((.018, 0), (.014, .27), (.015, .32), (.009, .39), (.013, .77),
                       (.018, .948), (.061, 1), (.216, .916), (.564, .76), (.887, .43), (1, 0))
            ring = [vec([x, h*v, z+side*(.009+.038*t*t+r*(u if weight else k*.1))])
                    for k, (u, v) in enumerate(contour)]
            if previous:
                a, b = [previous, ring][::side]
                shades = (deep*.4, deep, frost*.71, deep*1.13, frost*.73,
                          white, white*.9, frost, frost*.56, deep)
                for k, tint in enumerate(shades):
                    p.facet(a[k], a[k+1], b[k], tint)
                    p.facet(b[k], a[k+1], b[k+1], tint*.92)
            previous = ring
    for i in range(11):
        x = -.266+i*.053
        z = (-1)**i*(.255-.41*abs(x))+.081*sin(x*8)
        plate(p, x, z, .092, .079, p.rng.uniform(.076, .173), i, -.036, 6)
    drift(p, -.151, -.159, .167, .139, .144, sides=10)
    drift(p, .11, .213, .219, .113, .106, sides=10)
    drift(p, .219, -.035, .126, .09, .126, sides=10)


def table(p):
    """A dark glacial erratic shades the pedestal beneath it from melting."""
    u = p.rng.uniform
    last = []
    for y, r, colour in ((0, .279, deep), (.078, .241, frost*.51), (.14, .147, frost*.83),
                         (.238, .106, deep*1.41), (.282, .127, frost*.66), (.331, .166, white*.75)):
        ring = [vec([.016-.223*y, y, .023-.124*y])+radial(t)*r*(.94+.087*sin(t*4)+u(-.053, .061))
                for t in np.arange(15)*tau/15]
        if last:
            join(p, last, ring, colour)
        last = ring
    lid(p, last, frost)
    # Continuous bedding planes run through the slate, which overhangs its support.
    slab = [radial(t)*vec([.291, 0, .229])*u(.88, 1.12) for t in np.arange(13)*tau/13]
    last = []
    for y, scale, value in ((.296, .76, .47), (.338, .98, .76), (.393, 1., .82),
                            (.404, .95, .38), (.421, .98, .81), (.46, .839, 1.03), (.481, .641, 1.19)):
        ring = [vec([-.034, y+.119*q[0]-.168*q[2]+u(-.008, .008), -.024])+q*scale for q in slab]
        if last:
            join(p, last, ring, slate*value)
        else:
            lid(p, ring[::-1], slate*.23)
        last = ring
    lid(p, last, slate*1.11)
    drift(p, -.062, -.125, .198, .083, .048, .472, 10)
    drift(p, -.138, -.029, .146, .061, .046, .452, 9)
    for i in range(8):
        a = i*2.4
        plate(p, .234*cos(a), .241*sin(a), .092, .058, u(.042, .114), a, -.028, 6)
    drift(p, .126, .211, .171, .127, .109, sides=10)
    drift(p, -.172, -.081, .155, .164, .149, sides=10)
    drift(p, .111, -.195, .191, .123, .095, sides=10)
    for sign in (-1, 1):
        icicles(p, vec([-.106, .366, .16*sign]), vec([.093, .376, .161*sign]), 5, .164, .021)


def build(kind):
    p = Formation("serac", False)
    p.rng.seed("wild_ice_"+kind)
    recipes = dict(serac=serac, sastrugi=sastrugi, snag=snag, fault=fault, table=table)
    recipes[kind](p)
    pts, normals, uv, tint = map(np.array, zip(*p.vertices))
    pts[:, 1] = np.maximum(pts[:, 1], 0)
    pts[:, [0, 2]] -= (pts.min(axis=0)+pts.max(axis=0))[[0, 2]]*.5
    scale = SPANS[kind]/np.ptp(pts, axis=0)
    normals /= scale
    normals /= np.linalg.norm(normals, axis=1, keepdims=True)
    p.vertices = list(zip(pts*scale, normals, uv, tint))
    # Preserve the same ice, shadow and wind-scouring treatment as the larger glacier set.
    rime(p)
    finish(p, kind)
    factor = min(1., p.footprint_scale(1, 1))
    for point, _, _, colour in p.vertices:
        point *= factor
        colour *= 1.24
    return p


def assemble(folder: Path):
    folder.mkdir(exist_ok=True, parents=True)
    for kind in SPANS:
        export(build(kind), folder, "wild_ice_"+kind, 1500, "chalk_scree")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
