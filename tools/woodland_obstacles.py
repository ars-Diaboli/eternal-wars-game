"""One-cell woodland obstacles. Reuse torn wood, exposed roots and fruiting bodies at river edges."""
from math import cos, sin, tau

import numpy as np

from obstacle_parts import BARK, FLINT, MOSS, PEAT, UP, paint, radial


def fungus(s, pos, h, r, form, n=11):
    u = s.u
    colour = paint({'scarlet': 'b65138', 'funnel': 'd29a4d', 'puff': 'dbcba9', 'shelf': 'bd8457'}[form])
    phase = u(0, tau)
    bend = radial(phase)*r*u(.14, .42)
    stem = paint('f5e5c4')
    if form == 'puff':
        profile = [(0, .44), (.17, .81), (.57, 1), (.86, .84), (1, .34), (.94, .08)]
    else:
        crown = pos+UP*h+bend
        s.tube([pos, pos+UP*h*.47, crown], [r*.36, r*.23, r*.26], stem, 6)
        profile = [(-.08, .18), (.08, .68), (.14, .99), (.25, 1), (.55, .74), (.67, .38)]
        if form == 'funnel':
            profile = [(0, .2), (.33, .71), (.57, 1), (.69, .94), (.35, .59), (.03, .17)]
        elif form == 'shelf':
            profile = [(0, .2), (.03, .76), (.04, 1), (.17, .93), (.33, .45)]
    slope = u(-.29, .29)
    for k, (t, width) in enumerate(profile):
        ring = []
        lower = k < 3 and form != 'puff'
        colour_k = stem if lower else colour
        for j in range(n):
            a = tau*j/n
            shape = 1+.08*sin(4*a+phase)+.043*cos(3*a-phase)
            edge = radial(a)*width
            ripple = width*(.086*sin(3*a+phase)+slope*cos(a))
            if form == 'puff':
                p = pos+UP*(t*h+ripple*r)+bend*t
                value = .56+.5*t if k < 5 else .41
            else:
                p = crown+UP*(t+ripple)*r
                value = (.71+.11*k if lower else 1.14-.1*width)*u(.91, 1.08)
            uv = .5+.48*edge[[0, 2]]
            ring.append(s.point(p+edge*r*shape, colour_k*value, uv))
        if k:
            s.strip('gills' if lower else 'cap', prev+[prev[0]], ring+[ring[0]])
        if form == 'scarlet' and k in (4, 5) and n >= 12:
            for idx in ring[::2]:
                pt = np.asarray(s.points[idx][:3])
                row = [s.point(pt+radial(v*tau/3)*r*u(.044, .111), stem, (.53, .42)) for v in range(3)]
                s.tri('cap', *reversed(row))
        prev = ring
    pt = np.mean([s.points[i][:3] for i in prev], axis=0)
    tip = s.point(pt+UP*r*(-.09 if form in ('puff', 'funnel') else .035),
                  colour*(.21 if form == 'puff' else .86), (.5, .5))
    for j in range(n):
        s.tri('cap', prev[j-1], tip, prev[j])


def roots(s, centre, span, h, count, colour=BARK, *, collar=.05, y=.02):
    for j in range(count):
        a = j*tau/count+s.u(-.21, .21)
        end = radial(a)*span*s.u(.65, 1.11)
        foot = np.array([centre[0], y, centre[2]])
        path = [centre, foot+.32*end+UP*h*.61, foot+.57*end+radial(a+1.6)*.06+UP*h*.21, foot+end]
        s.tube(path, [collar, collar*.74, collar*.39, .004], colour*s.u(.74, 1.17))


def snag(s, pos, h, r, *, birch=False, hollow=True, char=False, forks=5):
    u = s.u
    wood = paint('ede3cf') if birch else paint('51433d') if char else BARK
    key = 'birch' if birch else 'bark'
    points = [pos+UP*h*t+radial(4*t)*r*t*.62 for t in (0, .19, .45, .68, 1)]
    s.tube(points, np.array([1.55, 1.16, 1, .91, .88])*r, wood, 12, key=key, split=r*.85, hollow=hollow)
    for j in range(forks):
        a = 2.4*j+u(-.35, .35)
        v = radial(a)*u(.19, .36)*h
        start = points[j%3+1]
        mid = start+v+UP*h*u(.03, .21)
        tip = mid+v*.39+UP*h*u(.1, .3)
        s.tube([start, mid, tip], [r*.43, r*.22, .008], wood, key=key, split=.041)
        s.tube([mid, mid+radial(a-.7)*.084+UP*.077], [r*.14, .002], wood, 4)
    roots(s, points[1], r*3.1, h*.14, 6, wood*.66, collar=r*.49)


def fallen(s, x, z, y, angle, length, r, *, hollow=True, forks=6):
    v = radial(angle)*length
    pos = np.array([x, y, z])
    cross = radial(angle+tau/4)
    path = [pos+v*t+UP*r*.24*cos(t*7)+cross*.041*sin(6*t) for t in (-.5, -.27, 0, .29, .5)]
    s.tube(path, [r*w for w in (1, .93, 1, .88, .83)], BARK, 13, split=r*.98, hollow=hollow)
    for j in range(forks):
        start = path[1+j%3]
        end = start+cross*s.u(.1, .34)*(-1 if j%2 else 1)+UP*r*s.u(.1, 1.49)
        s.tube([start, end-v*.065, end+UP*.027], [r*.41, r*.2, .009], BARK, split=.024)
    return path


def nest(s, centre, radius, count):
    for j in range(count):
        a = j*2.399
        pos = centre+UP*radius*(j/count)*.41
        path = [pos+radial(a+t)*radius*(.54+.34*j/count)+UP*radius*s.u(-.12, .1)
                for t in (-1, -.62, 0, .61, 1.04)]
        s.tube(path, [.006, .014, .016, .009, .004], BARK*s.u(.59, 1.48), 4)


def build(s):
    k, u = s.name, s.u
    origin = np.zeros(3)
    s.bed(x=u(.33,.45), z=u(.28,.42), y=.071, moss=k not in ('charred_fork', 'autumn_mound', 'branch_tangle'))
    if k in ('fungal_bloom', 'puffball_bank', 'scarlet_caps'):
        s.finish = 'agaric'
        form = {'fungal_bloom': 'funnel', 'puffball_bank': 'puff', 'scarlet_caps': 'scarlet'}[k]
        group = [(-.16, -.09, .35, .17), (.115, .01, .26, .133), (-.09, .21, .17, .093),
                 (.24, -.18, .155, .107), (-.31, .12, .118, .068), (.17, .25, .079, .062)]
        for j, (x, z, h, r) in enumerate(group):
            fungus(s, np.array([x, .031, z]), h*u(.65, 1.08), r*u(.99, 1.12), form, 15 if j < 2 else 8)
        s.tuft([-.22, .04, -.23], .16, .17, 7)
    elif k in ('hollow_sentinel', 'charred_fork', 'split_stump', 'snapped_birch'):
        tall = k in ('charred_fork', 'snapped_birch')
        snag(s, origin, .88 if tall else .55, .094 if tall else .172,
             birch=k == 'snapped_birch', char=k == 'charred_fork', forks=7 if tall else 2)
        if k == 'split_stump':
            s.tube([[-.06, .01, .04], [-.23, .36, .05], [-.29, .51, .01]], [.13, .073, .06], split=.19)
            fungus(s, np.array([-.137, .16, .12]), .025, .097, 'shelf', 10)
            fungus(s, np.array([-.19, .23, .109]), .019, .069, 'shelf', 8)
        elif k == 'snapped_birch':
            s.tube([[.04, .03, -.01], [.15, .26, .03], [.31, .55, .09]], [.087, .069, .05],
                   paint('e2d8be'), 8, key='birch', split=.12)
        elif k == 'hollow_sentinel':
            for j in range(4):
                fungus(s, radial(.4+j*.61)*.107+UP*(.08+j*.061), .024, .106-.01*j, 'shelf', 9)
        if k in ('snapped_birch', 'split_stump'):
            for j in range(5):
                a = j*2.4
                p = radial(a)*.151+UP*.039
                s.tube([p, p+radial(a+.24)*.082+UP*.042, p+radial(a-.18)*.144],
                       [.021,.012,.008], paint('c6a785'), 5)
                s.tuft(p, .109, .091, 3)
        if k == 'charred_fork':
            # A fire scar climbs one side. Carbonised roots break off at the ash line.
            for j in range(7):
                a = 1.53+j*.62
                p = radial(a)
                ring = [p*.075+UP*u(.25, .42), p*.124+UP*.116, radial(a+.26)*u(.21, .41)+UP*.026]
                s.tube(ring, [.014, .042, .017], paint('493f38')*u(.68, 1.33), 7, split=.063)
            for j in range(6):
                s.rock(radial(2.4*j)*.22, (.113, .082, .09), paint('69625b'), 'soil')
        else:
            s.tuft([.15, .06, .16], .26, .22)
    elif k in ('hollow_elder', 'nurse_log', 'uprooted_fir', 'fallen_spruce_crown'):
        path = fallen(s, 0, 0, .143, .38 if k == 'hollow_elder' else -.16, .94, .114)
        if k == 'uprooted_fir':
            roots(s, path[0], .32, .33, 11, y=.02)
            s.rock(path[0]-UP*.08, (.087, .37, .31), PEAT, 'soil')
        elif k == 'hollow_elder':
            for j, pos in enumerate(path[1:4]):
                fungus(s, pos+UP*.075, .051, u(.05, .09), 'shelf', 8)
        for j in range(7 if k == 'fallen_spruce_crown' else 4):
            s.tuft(path[1+j%3]+UP*.08+radial(2.4*j)*.065, u(.13, .38), .28, 8,
                   key='needles' if k == 'fallen_spruce_crown' else 'fern')
    elif k in ('ivy_boulder', 'vine_spire', 'strangler_roots'):
        height = .84 if k == 'vine_spire' else .4
        s.rock([0, .01, 0], (.31, height, .29), FLINT, n=12, lean=-.26)
        s.rock([.21, 0, -.09], (.21, height*.52, .23), FLINT*.81, n=8)
        for j in range(8):
            angle = j*2.4
            path = [radial(angle+1.57*t)*(.39-.26*t*t)+UP*height*t+np.array([-.09*t, 0., 0.])
                    for t in (0., .19, .47, .72, .94)]
            r = .045 if k == 'strangler_roots' else .023
            s.tube(path, [r*w for w in (.36, .86, 1, .73, .24)], BARK*.77)
            for t in (2, 4):
                s.tuft(path[t], .17, .19, 4, key='leaves', tint=(165, 190, 132))
    elif k == 'earth_root_plate':
        s.rock([0, 0, -.07], (.4, .48, .175), PEAT, 'soil', 14)
        for j in range(22):
            p = radial(j*2.4)
            end = np.array([p[0], p[2], u(-.6, .6)])*.411+UP*.32
            s.tube([UP*.27, .7*end+UP*.146, end], [.053, .029, .004])
        s.tube([[0, .22, 0], [.05, .21, .28], [.11, .13, .43]], [.21, .15, .1], split=.084)
    elif k == 'abandoned_nest':
        fallen(s, 0, .07, .109, .41, .83, .079)
        nest(s, UP*.191, .268, 38)
        s.tuft([.17, .04, -.18], .28, .3)
    elif k == 'autumn_mound':
        for j in range(15):
            pt = radial(j*2.4)*u(.03, .36)+UP*.053
            s.tuft(pt, u(.075, .22), .18, 8, key='leaves', tint=(255, u(96, 188), 69))
    elif k in ('branch_tangle', 'bramble_wall', 'thorn_brake'):
        thorn = k == 'thorn_brake'
        for j in range(13 if thorn else 17):
            t = j*2.4
            base = radial(t)*u(.12, .4)
            h = u(.16, .32) if k == 'branch_tangle' else u(.19, .53)
            tip = base+radial(t+2.3)*.338+UP*h
            mid = (base+tip)*.5+UP*.127
            s.tube([base, mid, tip, tip+radial(t)*.12], [.028, .019, .011, .004], n=4)
            for x in range(4):
                p = mid+(tip-mid)*x/4
                s.tube([p, p+radial(t+x)*.1+UP*.087], [.013, .001], n=3)
            if k != 'branch_tangle':
                s.tuft(mid, .175, .189, 4 if thorn else 8, key='leaves')
    else:
        raise ValueError(k)
    s.rubble(9, y=.018)
