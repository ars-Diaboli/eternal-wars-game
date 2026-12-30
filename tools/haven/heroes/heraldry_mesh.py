"""Fit the project's unshielded charges to faction-cut standards."""
from functools import cache
from math import cos, sin, tau
from pathlib import Path
from struct import unpack_from
from zlib import decompress

import numpy as np

from skin import CLOTH, TEAM, colour, v


ICONS = (Path(__file__).resolve().parents[3] /
         'src/Godot/EternalWars.Godot.Assets/textures/ui/icons/game/both/colour/charges')

# Hoist-to-fly lengths at eighths down the cloth, matching TownFlags.Cut.
# The two factions without fort sockets use a pair of crystals and a dragon wing.
FLY = {
    'haven':          (1, .92, .84, .76, .68, .76, .84, .92, 1),
    'sylvan':         (.59, .71, .82, .93, 1.12, .97, .83, .66, .51),
    'academy':        (.72, .72, .96, .96, 1.08, .96, .96, .72, .72),
    'necropolis':     (1.12, .72, .89, .66, 1, .71, .81, .65, .93),
    'inferno':        (1, .86, .66, .88, 1.15, .88, .66, .86, 1),
    'dungeon':        (1.29, .92, .73, .66, .65, .66, .71, .78, .89),
    'stronghold':     (1.06, 1, .94, .88, .82, .76, .7, .64, .58),
    'swamp-bestiary': (.64, .86, .96, 1, .8, 1, .96, .86, .64),
    'conflux':        (.62, .81, 1, .76, .52, .76, 1, .81, .62),
    'dragon-utopia':  (.76, .65, .64, .87, .73, .71, .77, .87, 1.12),
}


@cache
def charge(town):
    """Unfilter just the alpha stream of an 8-bit RGBA heraldry PNG."""
    data = (ICONS / f'charge_{town}.png').read_bytes()
    if data[:8] != b'\x89PNG\r\n\x1a\n' or unpack_from('>2I5B', data, 16) != (128, 128, 8, 6, 0, 0, 0):
        raise ValueError(f'Provide a 128 px RGBA charge for {town}')
    stream = bytearray()
    pos = 8
    while pos < len(data):
        n, kind = unpack_from('>I4s', data, pos)
        if kind == b'IDAT':
            stream.extend(data[pos+8:pos+8+n])
        pos += 12+n
    raw = decompress(stream)
    alpha = np.zeros((129, 129), dtype=int)
    for y in range(1, 129):
        start = (y-1)*513
        method = raw[start]
        for x in range(1, 129):
            a, b, c = map(int, (alpha[y,x-1], alpha[y-1,x], alpha[y-1,x-1]))
            prediction = a+b-c
            paeth = min((a,b,c), key=lambda k: abs(k-prediction))
            offset = (0, a, b, (a+b)//2, paeth)[method]
            alpha[y,x] = (raw[start+4*x]+offset) % 256
    return alpha[1:,1:].reshape(64,2,64,2).mean((1,3)) / 255


def pennant(m, bone, center, town):
    """Cut the emblem into the cloth itself for identical registration on both sides."""
    cloth = m.bone('Pennon', bone, center, label='hero')
    # Grid coordinates advance towards the fly and down. The tightly sampled square
    # holds the original alpha silhouette. Outside it only the drape needs samples.
    xs = np.r_[.011, .026, np.linspace(.044,.17,64), np.linspace(.186,.375,19)]
    ys = np.r_[.0, .005, np.linspace(.0145,.1405,64), .150, .155]
    # Snap the corners to mesh rows so a point or notch survives simplification.
    # Keep the overall reach fixed across factions and the emblem square intact.
    lengths = FLY[town]
    rows = [np.argmin(abs(ys-h)) for h in np.linspace(0, .155, len(lengths))]
    ends = .011 + .364*np.interp(ys, ys[rows], lengths)/max(lengths)
    ink = np.zeros((len(ys), len(xs)))
    # Fly towards -X, but keep the viewer-facing charge right-reading.
    ink[2:-2,2:66] = charge(town)[:,::-1]
    tone = np.array([colour('1a3992'), colour('fffbf0')])
    points = {}

    def vertex(x, y, white):
        key = x, y, white
        if key in points:
            return points[key]
        u = xs[int(x)] + (x-int(x))*(xs[min(int(x)+1, len(xs)-1)]-xs[int(x)])
        t = ys[int(y)] + (y-int(y))*(ys[min(int(y)+1, len(ys)-1)]-ys[int(y)])
        # Fractional vertices belong to the charge, before the free end begins.
        if u > .17:
            u = .17 + (u-.17)*(ends[int(y)]-.17)/(.375-.17)
        f = (u-.011) / .364
        # A long swell down the pennant and finer folds pulled from the two
        # attachment points. Bias the light so creases remain visible on the map.
        h = t/.155
        phase = tau*(1.46*f+.14*h)
        crease = tau*(2.25*h-.8*f)
        rise = .009*sin(tau*f) + .009*f + .014*f*cos(phase)
        swell = .005+.026*min(1.,max(0.,(f-.34)*3.))
        wave = (swell*sin(phase) + .004*sin(crease) + .23*(t-.0775))*min(1., f*8)
        contrast = 1+.17*sin(phase)+.1*cos(crease)
        if t < .004 or t > .151:
            contrast *= .42
        elif t <= .005 or t >= .150:
            contrast *= 1.45
        p = center + v(-u-.069*f, .0775-t+rise, wave)
        points[key] = m.point(cloth, p, tone[int(white)]*contrast, CLOTH if white else TEAM)
        return points[key]

    def cut(a, b, c):
        # Split both sides at exactly the same interpolated positions. Duplicating
        # boundary vertices keeps TEAM and neutral finishes separate per triangle.
        tri = (a,b,c)
        flags = tuple(ink[y,x] >= .48 for x,y in tri)
        if flags[0] == flags[1] == flags[2]:
            m.tris.append(tuple(vertex(x, y, flags[0]) for x,y in tri))
            return
        i = next(i for i in range(3) if flags[i] != flags[i-1] and flags[i] != flags[(i+1)%3])
        p, q, r = (tri[j%3] for j in range(i,i+3))

        def cross(p, q):
            (x,y), (u,t) = sorted((p,q))
            ratio = max(.08, min(.92, (.48-ink[y,x])/(ink[t,u]-ink[y,x])))
            return x+(u-x)*ratio, y+(t-y)*ratio

        d, e = cross(p,q), cross(p,r)
        m.tris.append(tuple(vertex(x,y,flags[i]) for x,y in (p,d,e)))
        b, c, f, g = (vertex(x,y,not flags[i]) for x,y in (d,q,r,e))
        m.tris.extend([(b,c,f), (b,f,g)])

    for y in range(len(ys)-1):
        for x in range(len(xs)-1):
            a,b,c,d = (x,y), (x,y+1), (x+1,y+1), (x+1,y)
            cut(a,c,b)
            cut(a,d,c)
