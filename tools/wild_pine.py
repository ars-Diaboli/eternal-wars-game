"""Single-cell conifers with branching whorls, folded sprays and exposed root flares."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from obstacle_parts import BARK, Patch, UP, radial

# Fitted extents, limit, branch counts from the lowest living whorl to the leader.
PINES = {
    'gale': (1.19, 1.97, 1.10, 6000, (3, 5, 4, 6, 4, 5, 5, 4)),
    'black': (1.14, 2.22, 1.12, 6000, (6, 5, 7, 5, 6, 5, 4, 5, 3)),
    'young': (1.03, 1.80, 1.02, 3000, (5, 6, 5, 4, 5, 4, 3)),
    'rime': (1.18, 2.09, 1.15, 6000, (6, 6, 5, 7, 5, 5, 4, 4)),
}


def spray(p, base, tip, colour, fold):
    """Twist the fan about its midrib. Leave its bare stem attached to the limb."""
    u = p.u
    axis = tip-base
    length = np.linalg.norm(axis)
    side = np.cross(axis, UP)
    side /= np.linalg.norm(side)
    width = length*u(.27, .49)
    roll, twist, bow = u(-.87, .87), u(-.32, .32), u(-.11, .13)
    for i, t in enumerate((0., .48, 1.)):
        middle = base+t*axis+UP*(bow*length if i == 1 else 0)
        edge = width*(side+UP*(roll+t*twist))
        row = []
        for s in ((-1, 0, 1) if fold else (-1, 1)):
            q = middle+edge*s
            if fold:
                q -= UP*(width*.43*abs(s))
            tint = colour*(.71+.38*t-.055*abs(s))
            row.append(p.point(q, tint, ((1+s)/2, 1-t)))
        if i:
            p.strip('needles', prev, row)
        prev = row


def bough(p, kind, base, a, reach, level, load):
    """Rising red pine shoots, pendent spruce skirts and wind- or snow-loaded branches."""
    u = p.u
    across = radial(a+tau/4)
    run = radial(a)
    if kind == 'gale':
        run += np.array([.38, 0., -.08])
    drop = {'gale': -.07, 'black': -.56, 'rime': -.31, 'young': .08}[kind]
    bend = drop+u(-.17, .15)+.37*level**3
    knee = base+reach*(run*.38+UP*(bend*.53-.08))
    elbow = base+reach*(run*.70+UP*(bend*.97-.07)+across*u(-.09, .09))
    end = base+reach*(run+UP*(bend+u(.07, .27))+across*u(-.18, .18))
    tint = np.array([u(121, 152), 177, 154])*(.84+.25*level)
    if kind == 'black':
        tint *= [.84, .89, .91]
    if kind == 'young':
        tint *= [1.02, .97, .87]
    if kind == 'rime':
        tint *= [.95, .96, 1.19]
    r = .009+.036*reach
    p.tube([base, knee, elbow, end], [r, r*.73, r*.45, .002], BARK, n=5)
    # Older trees fork well behind the tip. Their upper boughs collect broken patches of rime.
    for side in (-1, 1):
        joint = knee+(elbow-knee)*u(-.42, .34)
        fork = joint+reach*(run*.26+across*side*u(.19, .39)+UP*u(-.17, .24))
        mid = (joint+fork)*.5-UP*.043*reach
        if level < {'young': .25, 'black': .58, 'rime': .45, 'gale': .65}[kind]:
            p.tube([joint, mid, fork], [r*.54, r*.34, .002], BARK*.85, n=4)
        spray(p, joint, fork+(fork-mid)*.75, tint*u(.69, 1.05), False)
        tip = end+reach*(across*side*u(.16, .33)+UP*u(-.28, .17))
        spray(p, knee, tip, tint*u(.88, 1.14), False)
    if load:
        tint = .47*tint+.53*np.array([213, 230, 279])
    spray(p, (base+knee)*.5, end+(end-elbow)*.59, tint*u(.91, 1.14), True)
    if load:
        snow = np.array([211., 230., 282.])*u(.86, 1.18)
        spray(p, knee, end+UP*.18*reach, snow, True)
        spray(p, elbow, end+(end-elbow)*.65+UP*.08*reach, snow, False)


def grow(p, kind, whorls):
    h, u = p.spec['height'], p.u
    gale = kind == 'gale'
    phase = u(0, tau)
    bottom = {'gale': .47, 'black': .26, 'young': .17, 'rime': .26}[kind]

    def axis(t):
        drift = .26*t*t-.227*sin(t*2.85)-.14*(1-(1-t)**3) if gale else .05*t
        crook = (.052 if gale else .029)*sin(t*5)
        return UP*h*t+radial(.27)*drift+radial(phase+t*6)*crook

    # Bury the ends of the flared roots at the same elevation as the foot.
    for i in range(7):
        a = phase+tau*i/7+u(-.14, .14)
        root = radial(a)*u(.16, .29)
        # Keep the exposed root flare in one cell after the living tree growth.
        reach = .365 if gale else .41
        outer = radial(a+u(-.31, .31))*u(.28, reach)
        p.tube([axis(.072), root*.55+UP*.044, root+UP*.011, outer],
               [.055, .039, .015, .003], BARK*u(.83, 1.12), n=6)
    ages = np.r_[0., .029, .071, np.linspace(.14, 1, 14)]
    radius = (.068 if kind == 'young' else .089)*(1-ages)**1.11+.005
    radius[:2] *= [1.53, 1.19]
    p.tube([axis(t) for t in ages], radius, BARK*1.17, n=11)

    # The lower trunk records older whorls and snapped-off limbs.
    for j in range(11 if gale else 6):
        t = u(.14, bottom+.11)
        start = axis(t)
        direction = radial(phase+j*2.4)
        run = direction*u(.13, .32 if gale else .21)
        q = start+run*.68+UP*u(-.071, .038)
        tip = start+run+UP*u(-.021, .091)
        p.tube([start, q, tip], [.027, .018, .006], BARK*.87, n=5, split=.023)

    for i, count in enumerate(whorls):
        level = i/len(whorls)
        t = bottom+level*(1-bottom)+u(-.013, .013)
        phase += u(1.48, 2.97)
        for j in range(count):
            a = phase+tau*j/count+u(-.24, .24)
            # A broad flag crown on the gale pine and light gaps in the spruce spire.
            span = .49*(1-level)**(.46 if gale else .62)*u(.74, 1.15)
            if kind == 'black' and cos(a+3*level) > .71:
                span *= .64
            base = axis(t+u(-.026, .026))
            bough(p, kind, base, a, span, level, kind == 'rime' and u(0, 1) > .28)
    leader = np.array([188, 215, 248] if kind == 'rime' else [148, 182, 149])
    for j in range(8):
        t = .875+j*.014
        base = axis(t)
        tip = axis(t+.074)+radial(phase+j*2.4)*u(.06, .164)+UP*u(-.057, .047)
        spray(p, base, tip, leader*u(.85, 1.12), True)


def assemble(folder: Path):
    folder.mkdir(exist_ok=True, parents=True)
    for kind, (w, h, d, cap, whorls) in PINES.items():
        spec = dict(model='wild_pine_'+kind, family='treeline', width=w, height=h, depth=d,
                    bottom=0, planning=8000 if h <= 2 else 8500, intake=cap)
        p = Patch(spec)
        grow(p, kind, whorls)
        if p.count() > p.limit:
            raise ValueError(f'{p.name} exceeds {p.limit} triangles with {p.count()}')
        # Match SceneryModels.BaseScale at the catalogue scale, including LargeGrowth.
        p.save(folder, 1.18*.847458)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    assemble(parser.parse_args().folder)
