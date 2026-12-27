"""Folded leaves, seed heads and weathered crowns for dry and coastal scrub."""
from math import sin, cos, pi, tau

import numpy as np

from obstacle_parts import BARK, UP, paint, radial


STRAW = paint('ddba78')
BLEACHED = paint('f1d599')
OLIVE = paint('93965c')


def spray(s, base, run, half, colour, key='leaves', arch=.28):
    """A bowed, slightly rolled cluster cut from the woodland foliage sheet."""
    width = np.cross(UP, run)
    if np.linalg.norm(width) < .001:
        width = radial(s.u(0, tau))
    side = (width/np.linalg.norm(width)+UP*s.u(-.42, .42))*half
    for t in (0, .45, 1):
        p = base+run*t+UP*half*arch*sin(t*pi)
        row = [s.point(p+side*x, colour*(.68+.46*t), (.5+.5*x, 1-t)) for x in (-1, 1)]
        if t:
            s.strip(key, prev, row)
        prev = row


def blade(s, base, a, reach, rise, arch, width, colour, *, fold=0, edge=None, drift=0):
    """A tapered strip following a curved midrib, folded on broad blades."""
    side = radial(a-pi/2)
    run = radial(a)*reach+UP*rise
    shade = s.u(.75, 1.16)
    bright = colour if edge is None else edge
    for t, w in ((0, .33), (.31, 1), (.68, .69), (1, .045)):
        p = base+run*t+side*drift*t*t+UP*arch*sin(t*pi)
        row = []
        for x in ((-1, 0, 1) if fold else (-1, 1)):
            q = p+side*x*width*w+UP*abs(x)*width*w*fold
            c = bright if x else colour
            row.append(s.point(q, c*shade*(.65+.54*t)*(.95+.06*x), (.5+.46*x, 1-t)))
        if t:
            s.strip('birch', prev, row)
        prev = row


def pod(s, base, h, r, colour, *, bend=0., n=5, husk=False):
    """Pinch the tip of a seed case and lighten the longitudinal ribs."""
    angle = s.u(0, tau)
    axis = UP*h+radial(angle)*bend
    shape = ((0, .16), (.31, .87), (.66, 1), (.92, .47)) if husk else ((0, .34), (.47, 1), (.84, .71))
    for t, width in shape:
        ring = []
        for j in range(n):
            rib = .78 if husk and j%2 else 1.
            side = radial(angle+j*tau/n)
            pt = base+axis*t+side*width*r*rib
            ring.append(s.point(pt, colour*rib*(.71+.42*t), (.5+.41*side[0], 1-t)))
        if t:
            s.strip('birch', prev+[prev[0]], ring+[ring[0]])
        prev = ring
    tip = s.point(base+axis, colour*.84, (.5, 0))
    for j in range(n):
        s.tri('birch', prev[j-1], tip, prev[j])


def seeds(s, pos, h, wind, colour, full):
    """Stagger half-open husks either side of the bending awn."""
    run = radial(s.u(0, tau))*h*.23+wind
    a = s.u(0, tau)
    shaft = [pos+UP*h*t+run*t*t for t in (0, .55, 1.)]
    s.tube(shaft, [.009, .006, .002], colour*.85, n=3)
    for j in range(8 if full else 5):
        t = (j+.1)/(8 if full else 5)
        p = shaft[1]+(shaft[2]-shaft[1])*t
        angle = a+j*2.39
        blade(s, p, angle, h*.134*(1-t*.54), h*s.u(.102, .189), .016, h*.037, colour)


def grasses(s):
    k, u = s.name, s.u
    # Offset the neighbouring tufts, leaving a break in the silhouette between seed stalks.
    clumps = {
        'rye_scarp': [(-.28, .01, .27), (-.03, -.06, .38), (.27, .04, .23)],
        'grass_pedestal': [(-.11, -.02, .44), (.22, .09, .246)],
        'straw_skirt': [(-.12, .02, .54), (.23, -.09, .35)],
        'oat_hummock': [(0, .09, .36), (-.23, -.09, .29), (.26, -.05, .26)],
        'dry_bunchgrass': [(-.28, .05, .23), (.06, -.06, .42), (.32, .13, .27)],
        'straw_hummocks': [(-.55, .07, .59), (-.1, -.21, .45), (.38, -.08, .74),
                           (.56, .26, .31), (-.06, .33, .42)],
        'plume_bank': [(-.7, .07, .44), (-.26, -.15, .81), (.14, .18, .64), (.55, -.08, .51)],
    }[k]
    sand = k in ('rye_scarp', 'grass_pedestal')
    green = k in ('rye_scarp', 'oat_hummock')
    seed = k in ('oat_hummock', 'plume_bank')
    tall = k in ('plume_bank', 'straw_hummocks')
    for x, z, h in clumps:
        radius = h*(.39 if sand else .34)
        y = .147 if sand else .063
        foot = np.array([x, -.014, z])
        s.rock(foot, (radius*1.35, y+.028, radius), paint('bb9869'), 'soil', n=13)
        crown = foot+UP*y
        blades = 149 if tall else 123 if len(clumps) == 2 else 66 if seed else 87
        for j in range(blades):
            t = (j+1)/blades
            a = 2.4*j+u(-.43, .43)
            length = h*u(.71, 1.25)
            ripe = t < .34
            tint = BLEACHED if ripe else STRAW if not green else paint('9da785')
            p = crown+radial(a)*radius*(1-t)*.35
            blade(s, p, a, length*(.84-.68*t), max(-y-.011, length*(1.17*t-.26)),
                  length*(.41-.34*t), h*u(.023, .044), tint, drift=u(-.22, .22)*h)
        count = (10 if seed else 7) if tall else (5 if seed else 3)
        for j in range(count):
            p = crown+radial(2.4*j)*h*.16
            wind = np.array([h*u(.13, .84), 0., h*u(-.41, .32)])
            seeds(s, p, h*u(.86, 1.55), wind, BLEACHED, seed)


def rosette(s, pos, r, count, colour, *, dead=False, thick=False):
    if not dead:
        s.rock(pos-UP*pos[1], (.29*r, pos[1]+.067, .28*r), BARK, 'soil', n=7)
    for j in range(count):
        t = j/count
        angle = j*2.4+s.u(-.26, .26)
        length = r*s.u(.77, 1.21)
        old = t < (.41 if dead else .16)
        shade = paint('997452') if old else colour
        reach = length*(1-.79*t)*(.51 if old and dead else 1)
        lift = length*(1.32*t-.75) if old and dead else length*(1.18*t-.14)
        blade(s, pos, angle, reach, lift, length*(.17-.11*t), length*(.188 if thick else .064),
              shade, fold=.64, edge=shade*.54+BLEACHED*.54 if thick else None, drift=r*s.u(-.12, .12))


def succulents(s):
    k, u = s.name, s.u
    if k == 'striped_agave':
        for x, z, r in [(-.07, .09, .382), (.29, -.14, .228), (-.36, -.17, .144)]:
            rosette(s, np.array([x, .032, z]), r, 45, paint('598376'), thick=True)
    elif k == 'yucca_bells':
        for x, z, r in [(0, .04, .38), (.21, -.18, .187), (-.29, .13, .19)]:
            rosette(s, np.array([x, .019, z]), r, 39, OLIVE)
        stem = [np.array([.055*sin(t*3), t*1.13, -.067*t]) for t in (0., .39, .59, .75, .91, 1.)]
        s.tube(stem, [.028, .023, .017, .013, .011, .005], OLIVE)
        for j in range(26):
            t = j/26
            reach = (1-t*.81)*u(.072, .165)
            p = stem[2]+t*(stem[-1]-stem[2])
            end = p+radial(j*2.4)*reach+UP*.066
            s.tube([p, end], [.008, .004], OLIVE, n=3)
            pod(s, end-UP*.115, .12, u(.028, .054), paint('ffefcc'), n=6)
    else:
        for x, z, h, arms in [(-.56, .19, 1.32, 4), (.06, -.19, 1.08, 3), (.51, .12, .64, 2)]:
            p = np.array([x, 0., z])
            trunk = [p+UP*h*t+radial(x*4+t*3)*.11*t for t in (0, .17, .41, .64, .81, 1.)]
            s.tube(trunk, [.138, .109, .073, .058, .042, .027], BARK, n=9, split=.035)
            for j in range(arms):
                root = trunk[j+1]
                offset = radial(2.4*j+x*5)*u(.19, .37)
                end = root+offset+UP*u(.26, .56)
                s.tube([root, root+offset*.71+UP*.11, end], [.074, .059, .038], n=7)
                rosette(s, end, .3, 42, STRAW, dead=True)
            rosette(s, trunk[-1], .33, 38, paint('c6ab70'), dead=True)


def palm(s):
    for x, z, h, count in [(-.11, -.08, .68, 21), (.24, .12, .29, 10)]:
        p = np.array([x, 0., z])
        crown = p+UP*h+radial(x*8)*h*.207
        s.tube([p, p+UP*h*.47, crown], [.097, .066, .11], n=10)
        for j in range(count):
            t = j/count
            a = j*2.4
            length = (.48 if count > 10 else .28)*s.u(.81, 1.24)
            colour = paint('bc995e') if t < .25 else OLIVE*s.u(.84, 1.19)
            rib = crown+length*(radial(a)*(.65-.4*t)+UP*(t-.37))
            s.tube([crown, rib], [.013, .006], colour, n=4)
            for i in range(-10, 11):
                f = 1-abs(i)*.047
                bend = length*(.201-.125*t)
                blade(s, rib, a+i*.122, length*f*(.81-.26*t), length*f*(1.19*t-.51),
                      bend*f, .072*length, colour, drift=length*s.u(-.067, .067))
