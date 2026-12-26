"""Wind-shaped trees rooted in jointed crags. Coordinates name trees, clefts and exposed roots."""
from math import cos, sin, tau

import numpy as np

from landmark_broadleaves import broadleaf
from obstacle_parts import BARK, FLINT, UP, paint, radial
from woodland_obstacles import fallen, roots, snag


# Species, prevailing lean, then x, z, height and lateral reach of individual trees.
GROVES = {
    'amber_larch': ('larch', .07, [(-.37, -.19, 1.94, .64), (.42, .04, 1.26, .44), (.23, -.42, .85, .3)]),
    'amber_rift': ('larch', -.09, [(-.16, -.09, 1.76, .63), (.28, .23, .62, .32)]),
    'birch_fan': ('birch', .22, [(-.37, -.1, 1.12, .53), (.22, -.15, .81, .47)]),
    'birch_fault': ('birch', -.12, [(.41, -.18, 1.38, .56), (.16, .08, .95, .38), (-.57, .07, .69, .31)]),
    'black_comb': ('spruce', -.24, [(-.54, -.18, .86, .32), (-.08, .06, 1.39, .41), (.49, -.09, 1.02, .38)]),
    'ember_copse': ('rowan', .12, [(-.51, 0, .86, .39), (-.04, -.11, 1.35, .58), (.39, .19, .75, .41)]),
    'fir_saddle': ('fir', .07, [(-.52, -.11, 1.84, .48), (.58, .02, 1.33, .45)]),
    'flag_juniper': ('juniper', .68, [(-.55, .02, 1.22, .61)]),
    'juniper_cascade': ('juniper', -.41, [(-.39, -.13, .84, .46), (.38, -.1, 1.41, .61), (.56, .19, .71, .35)]),
    'larch_hollow': ('larch', .08, [(-.56, .07, 1.62, .42), (.45, -.19, 1.24, .45), (-.13, -.31, .76, .32)]),
    'mugo_bank': ('pine', -.32, [(-.42, -.14, .72, .44), (.33, -.11, .96, .59), (.03, .31, .47, .38)]),
    'old_root': ('pine', -.32, [(-.21, -.17, 1.02, .54)]),
    'pine_gate': ('pine', -.12, [(-.57, -.17, 1.6, .48), (.53, -.07, 1.13, .41)]),
    'pine_saddle': ('pine', .21, [(-.62, -.08, 1.37, .49), (.59, .09, 1.08, .41), (.36, -.23, .61, .24)]),
    'pine_scour': ('pine', .41, [(-.26, .02, 1.35, .68)]),
    'rowan_cleft': ('rowan', -.07, [(.27, -.16, 1.53, .67), (-.39, .17, .92, .4)]),
    'spruce_bowl': ('spruce', .13, [(.41, -.12, 1.95, .64), (-.53, .09, 1.26, .5), (-.18, -.24, .86, .34)]),
    'stormfall': ('spruce', .37, [(.61, -.08, .75, .36)]),
    'tarn_rim': ('fir', -.08, [(-.44, -.14, 1.08, .47), (-.13, -.23, .68, .39)]),
    'wind_cut': ('juniper', -.51, [(.29, -.09, 1.27, .61), (-.36, .12, .69, .36)]),
}

TINTS = {'larch': (1.45, .97, .55), 'pine': (.64, .77, .59), 'spruce': (.52, .68, .63),
         'fir': (.68, .77, .65), 'juniper': (.63, .76, .62), 'rowan': (1.27, .61, .4),
         'birch': (1.13, .85, .49)}


def conifer(s, x, z, y, h, r, budget, species, lean):
    """Broken leaders and needle fans on tapered, bare inner limbs."""
    u = s.u
    pine = species in ('pine', 'juniper')
    shift = np.array([lean[0], 0, lean[1]])
    foot = np.array([x, y-.07, z])
    phase = u(0, tau)

    def axis(t):
        return foot+UP*h*t+shift*t**1.45+radial(phase+5*t)*sin(t*3.14)*r*.117

    steps = np.linspace(0, 1., 9)
    s.tube([axis(t) for t in steps], h*(.041*(1.-steps)**1.37+.003), n=7)
    start = .25 if pine else .12
    fan_count = 3 if budget < 1500 else 4
    count = min((budget-126)//(16+4*fan_count), 43 if pine else 54)
    for j in range(count):
        f = (j+u(.01,.94))/count
        t = start+(1-start)*f
        a = phase+2.4*j+u(-.56, .56)
        cross = radial(a+tau/4)
        span = r*(.19+.93*(1-f)**(.44 if pine else .8))*u(.51, 1.17)
        run = (radial(a)+shift*.86)*span
        fall = u(-.38, .08) if not pine else u(-.22, .39)
        root = axis(t)
        shoulder = root+run*.48+UP*fall*span*.55
        end = root+run+UP*span*(fall+u(.08, .39)) + cross*u(-.21, .22)*span
        s.tube([root, shoulder, end], [.014*h, .008*h, .002], BARK*.88, 4)
        for i in range(fan_count):
            weight = u(.69, 1.12)
            shade = np.array([235, 231, 205])*weight
            reach = (i+u(.11,.96))/fan_count
            offset = (-1 if i%2 else 1)*span*u(.18, .41)
            tip = shoulder+(end-shoulder)*reach+cross*offset+UP*u(-.22, .2)*span
            base = root+(shoulder-root)*(.21+.75*reach)
            direction = tip-base
            side = np.cross(direction, UP)
            side += UP*u(-.24, .24)*span
            side *= u(.38, .66)
            for k, v in enumerate([0, .48, 1]):
                mid = base+v*direction+UP*.11*span*sin(v*3.14)
                ring = [s.point(mid+side*w, shade*(.72+.35*v), ((w+1)*.5, 1-v)) for w in (-1, 1)]
                if k:
                    s.strip('needles', prev, ring)
                prev = ring


def crag(s, x, z, h, span, slope, colour):
    """Expose the same fault plane on adjacent blocks, with scree down the low side."""
    u = s.u
    for j in range(4):
        width = span*u(.35, .53)
        pt = np.array([x+(j-1.6)*span*.392, .034, z+u(-.14, .14)])
        lift = h*(.57+.32*sin(j*1.04))*u(.54, 1.33)
        s.rock(pt, (width, lift, width*1.41), colour*u(.83, 1.15), n=11, lean=slope)
        if j%2:
            s.rock(pt+[.042, .015, .18], (width*.83, lift*.47, width), colour*.89, lean=slope)
    for i in range(9):
        r = span*u(.11, .32)
        pt = np.array([x+span*u(-1, 1), .024, z+u(.16, .32)])
        s.rock(pt, (r, r*u(.63, 1.98), r*.74), colour*u(.73, 1.18), n=7, lean=slope)


def build(s):
    k, u = s.name, s.u
    species, wind, trees = GROVES[k]
    s.tint = np.array(TINTS[species])
    broad = species in ('birch', 'rowan')
    big = float(s.spec['depth'])/float(s.spec['width']) > .74
    s.bed(.99, .76 if big else .54, .147, n=22, moss=species not in ('spruce', 'juniper'))
    stone = paint('877f78') if species in ('spruce', 'juniper') else FLINT
    slope = u(-.46, .22)
    rail = k in ('pine_gate', 'fir_saddle', 'pine_saddle', 'larch_hollow', 'spruce_bowl')
    if rail:
        crag(s, -.52, .02, .66, .339, slope, stone)
        crag(s, .49, -.02, .51, .32, slope, stone)
    elif k in ('old_root', 'pine_scour', 'flag_juniper', 'tarn_rim'):
        crag(s, .23, -.06, .69, .58, slope, stone)
    else:
        crag(s, -.17, .067, .41 if big else .51, .63, slope, stone)
    if k == 'stormfall':
        fallen(s, -.07, .21, .29, .26, 1.67, .11, forks=14)
        snag(s, np.array([-.61, 0, -.12]), .47, .097)
        roots(s, np.array([-.86, .28, 0]), .35, .61, 13)
    if k in ('old_root', 'pine_scour', 'wind_cut', 'flag_juniper', 'black_comb'):
        snag(s, np.array([trees[0][0]+.16, 0, .09]), .84, .068, char=True, forks=6)
    if k == 'tarn_rim':
        for j in range(5):
            s.rock([.41+u(-.26, .3), .043, .38+u(-.17, .1)], (.175, .104, .134), paint('628487'), n=11)
    budget = min(2330, (s.limit-s.count()-440)//len(trees)-190)
    if k == 'rowan_cleft':
        broadleaf(s, -.1, .073, .09, .61, .325, 1420, species='birch', lean=(.16, -.09))
    for j, (x, z, h, r) in enumerate(trees):
        y = .126 if rail else .085
        lean = (wind*u(.74, 1.14), u(-.109, .126))
        if broad:
            broadleaf(s, x, z, y, h, r, budget, species='birch', lean=lean)
        else:
            conifer(s, x, z, y, h, r, budget, species, lean)
        roots(s, np.array([x, y+.143, z]), .42, .27, 6, BARK*.88, collar=.038)
    if k in ('old_root', 'pine_gate', 'fir_saddle'):
        for j in range(7):
            a = j*.49
            start = -.31 if k == 'old_root' else -.59
            trail = [[start, .29, -.09], [start+.12*cos(a), u(.39,.55), .095],
                     [start+.3*cos(a), u(.3, .46), .24], [start+.34*cos(a+.17), .12, .29],
                     [start+.43*cos(a+.31), .037, .46]]
            s.tube(trail, [.044, .037, .027, .018, .003], BARK*u(.56, .96), 6)
    # Low fern clumps occupy isolated cracks. Never pack the saddle shut.
    for j in range(9):
        if s.count()+70 > s.limit:
            break
        s.tuft([u(-.7, .69), .058, u(.24, .41)], u(.11, .23), .22, 6)
    s.rubble(26, span=.72, r=.119, y=.002)
