"""Broken joint planes, slumped strata and scree for the small outcrop silhouettes."""
from math import cos, sin, tau

import numpy as np

from obstacle_parts import paint


# Each pair gives a height and horizontal reach. The last course turns into a broken roof.
SLAB = ((0, .74), (.18, .98), (.41, 1), (.81, .94), (.96, .8), (1, .49))
BLOCK = ((0, .82), (.19, 1), (.44, .98), (.59, .93), (.72, .97), (.91, .86), (1, .65))
SHARD = ((0, .89), (.24, 1), (.74, .82), (1, .52))
TALUS = ((0, .88), (.52, 1), (.95, .65))
LICHEN = paint('95974c')


def close(p, key, ring, pos, colour, *, bottom=False):
    centre = p.point(pos, colour)
    if bottom:
        ring = ring[::-1]
    for j in range(len(ring)):
        p.tri(key, ring[j-1], centre, ring[j])


def stitch(p, key, below, above):
    p.strip(key, below+[below[0]], above+[above[0]])


def stone(p, x, z, w, d, h, colour, *, y=0, angle=0, key='rock', n=14,
          profile=BLOCK, shape=3.1, lean=(0, 0), dip=.11, scar=.17,
          fold=0, bands=0, flutes=0, lichen=0, vent=False, frost=False):
    """Erode the same joint faces through successive beds, breaking away one edge.

    Half widths w and d rotate before the block leans. A folded bed shares its wave in
    world space with the beds above it, including on separate blocks across a fault.
    """
    u = p.u
    phase, crack = u(0, tau), u(0, tau)
    a = (np.arange(n)+[u(-.24, .24) for _ in range(n)])*tau/n
    ca, sa = np.cos(a), np.sin(a)
    cut = np.maximum(0, np.cos(a-crack))**6
    section = (abs(ca)**shape+abs(sa)**shape)**(-1/shape)
    section *= 1 + .071*np.cos(3*a+phase) - .053*np.sin(5*a-phase)
    section *= [u(.955, 1.046) for _ in a]
    # The rain channels cut into the same face all the way down to the toe.
    if flutes:
        section *= .86+.17*np.cos(flutes*a+.6*np.sin(a*4))
    dx = w*ca*cos(angle)-d*sa*sin(angle)
    dz = w*ca*sin(angle)+d*sa*cos(angle)
    run = u(.3, .7)
    roof = u(-.14, .14)
    rough = min(w, d, h)
    for k, (t, width) in enumerate(profile):
        flank = max(0, 1-abs(t-run)/.26)
        crown = max(0, (t-.67)*3)
        r = width*section*(1-scar*cut*(flank+.58*crown))
        r *= 1+.031*np.cos(15*t+3*a+phase)+[u(-.036, .036) for _ in a]
        xx = x+dx*r+lean[0]*t
        zz = z+dz*r+lean[1]*t
        yy = y+h*(t+(dip*ca+roof*sa)*r*min(1, t*3)-.14*cut*crown)
        if k:
            yy += rough*np.array([u(-.082, .082) for _ in a])
        if fold:
            yy += fold*(.68*np.sin(7*xx+1.6*zz+1)+.32*np.sin(12*xx+2*zz))
        value = (.79+.28*t-.25*cut*flank)*u(.96, 1.04)
        value *= 1+bands*(.8*sin(33*t)+.18*np.cos(4*a+phase))
        tones = colour*value[:, None]
        if lichen:
            growth = np.clip(np.sin(18*xx+12*zz)+.64*np.cos(24*zz+9*yy)+.67*t-.58, 0, 1)
            tones += (LICHEN-tones)*growth[:, None]*lichen
        if frost and t > .77:
            snow = np.clip((t-.86)*9+.45*np.cos(3*a+phase), 0, 1)
            tones += (paint('f1f3f5')-tones)*snow[:, None]
        coords = np.column_stack((xx, yy, zz))
        ring = [p.point(pt, tone*u(.95, 1.06)) for pt, tone in zip(coords, tones)]
        if k:
            stitch(p, key, prev, ring)
        elif y > 0 or fold:
            close(p, key, ring, coords.mean(axis=0), colour*.65, bottom=True)
        prev = ring
    middle = coords.mean(axis=0)
    if vent:
        for fraction, sink, shade in ((.61, .016, .97), (.46, .32, .22)):
            rim = middle + (coords-middle)*fraction - [0, sink*h, 0]
            prev2 = [p.point(pt, colour*shade) for pt in rim]
            stitch(p, key, prev, prev2)
            prev = prev2
        close(p, key, prev, middle-[0, .35*h, 0], colour*.12)
    else:
        close(p, key, prev, middle+[0, rough*.075, 0], tones.mean(axis=0)*1.06)


def scree(p, colour, count, *, key='rock', size=.09, span=(.47, .36), gap=0):
    """Shed talus along short fans at the foot of the formation."""
    u = p.u
    for _ in range(count):
        a = u(0, tau)
        x, z = cos(a)*span[0], sin(a)*span[1]
        if abs(x) < gap:
            continue
        radius = size*u(.58, 1.42)
        for j in range(p.rng.randint(2, 4)):
            if p.count()+42 > p.limit:
                return
            s = radius*.62**j
            stone(p, x+u(-size, size), z+u(-size, size), s, s*u(.51, .93), s*u(.58, 1.5),
                  colour*u(.68, 1.24), angle=u(0, tau), key=key, n=p.rng.randint(6, 8), profile=TALUS)
