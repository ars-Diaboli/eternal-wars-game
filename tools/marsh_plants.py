"""Waterline plants with folded blades, floating pads, iris standards and arum spathes."""
from math import cos, sin, tau

import numpy as np

from landmark_broadleaves import broadleaf
from obstacle_parts import BARK, FLINT, MOSS, PEAT, UP, paint, radial
from woodland_obstacles import fallen, fungus, snag

REED = paint('9f9b50')
GREEN = paint('879141')
LILY = paint('f0d7b7')


def blade(s, start, end, width, colour, *, side=None, bow=.16, broad=False):
    """Fold around a central vein. Close the underside for views from either bank."""
    start, end = np.array(start), np.array(end)
    run = end-start
    if side is None:
        side = np.cross(run, UP)
        side /= max(.001, np.linalg.norm(side))
    ridge = np.cross(run, side)
    ridge /= max(.001, np.linalg.norm(ridge))
    for j, (t, scale) in enumerate(((0, .13 if broad else .57), (.38, 1), (.77, .57), (1, .014))):
        pt = start+t*run+UP*bow*sin(t*tau*.5)
        size = scale*width
        ring = [s.point(pt+size*(side*a+ridge*b), colour*v*(.75+.39*t), (.5+.48*a, 1-t))
                for a, b, v in ((-1, 0, 1), (0, .18, 1.17), (1, 0, .89), (0, -.09, .63))]
        if j:
            s.strip('birch', prev+[prev[0]], ring+[ring[0]])
        prev = ring


def bloom(s, tip, species):
    iris = species == 'iris'
    for j in range(6):
        a = j*tau/6
        outer = j%2 != 0
        shade = paint('e2ad35') if iris else paint('edc5bb') if species == 'lotus' else LILY
        v = radial(a)*(.091 if outer else .039)
        blade(s, tip, tip+v+UP*(.012 if outer else .098), .041, shade*s.u(.91, 1.17),
              side=radial(a+1.57), broad=True, bow=.041)
    s.rock(tip, (.031,.059,.034), paint('dd9228'), 'birch', 5)


def rushes(s, pos, height, *, count=9, species='sedge', wind=.04):
    u = s.u
    pos = np.asarray(pos, float)
    bush = species in ('arum', 'arrow', 'pickerel')
    for j in range(count):
        a = 2.4*j+u(-.33,.33)
        foot = pos+radial(a)*height*u(.018, .13)
        tip = foot+UP*height*u(.23, .79)+height*radial(a)*u(.12, .53)+[wind, 0, 0]
        if bush:
            s.tube([foot, tip], [.009, .004], GREEN, 4)
            end = tip+radial(a)*.098+UP*.11
            blade(s, tip-UP*.029, end, .074, GREEN*u(.72, 1.2), broad=True, bow=.011)
            if species == 'arrow':
                for sign in (-1, 1):
                    blade(s, tip+.026*UP, tip-UP*.088+radial(a+sign*1.6)*.055,
                          .034, GREEN, bow=.017)
        else:
            width = (.035 if species == 'iris' else .017)*u(.68, 1.41)
            blade(s, foot, tip, width, REED*u(.71, 1.42), bow=height*u(.061, .24))
    if species == 'sedge':
        return
    tip = pos+UP*height+[wind, 0, 0]+radial(u(0, tau))*height*.16
    s.tube([pos, (pos+tip)*.5+UP*.038, tip], [.014, .009, .005], GREEN, 4)
    if species == 'reed':
        s.tube([tip-UP*.141, tip-UP*.063, tip], [.016, .023, .017], paint('956039'), 6)
    elif species == 'iris' or species == 'arrow' and pos[0] == 0:
        bloom(s, tip, species)
    elif species == 'arrow':
        s.rock(tip, (.021, .034, .018), LILY, 'birch', 5)
    elif species == 'papyrus':
        for j in range(10):
            blade(s, tip, tip+radial(j*2.4)*.154+UP*u(-.05, .025), .013, GREEN, bow=.039)
    elif species == 'arum':
        blade(s, tip-.133*UP, tip+[.045, .031, 0], .052, LILY, bow=.026, broad=True)
        s.tube([tip-UP*.112, tip], [.018, .011], paint('dfbf58'), 5)
    elif species == 'pickerel':
        for j in range(5):
            s.rock(tip-j*.023*UP, (.022+.004*j, .043, .024+.003*j), paint('9b8cb3'), 'birch', 5)
    elif species == 'cotton':
        s.rock(tip-.041*UP, (.039, .074, .041), paint('faf2dd'), 'birch', 7)
    elif species == 'rice':
        for a in range(3):
            bend = radial(a*2.4)*.107
            s.tube([tip-.112*UP, tip+bend*.45, tip+bend-UP*.036], [.004, .011, .005], paint('d4a65c'), 4)
    else:
        raise ValueError(species)


def pads(s, x, z, count, spread, y, *, seed=False):
    u = s.u
    for j in range(count):
        a = 2.4*j
        p = np.array([x, y+.005*j, z])+radial(a)*spread*(j/count)**.61
        r = u(.116, .191)
        tone = paint('86944c')*u(.68, 1.16)
        centre = s.point(p, tone*.74)
        for k in range(15):
            b = a+k*(tau-.45)/14
            edge = p+radial(b)*r*u(.91, 1.04)+UP*u(.006, .024)
            v = s.point(edge, tone*u(.88, 1.18), (k/14, 1))
            if k:
                s.tri('birch', centre, v, prev)
            prev = v
        if j%4 == 0:
            tip = p+UP*(u(.27, .49) if seed else u(.086, .18))
            s.tube([p-UP*.15, tip], [.014, .009], GREEN, 5)
            if seed:
                s.tube([tip, tip+UP*.087], [.023, .073], paint('ad8146'), 9)
                for k in range(6):
                    s.rock(tip+UP*.083+radial(k*1.047)*.041, (.012, .014, .013), PEAT*.48, n=4)
            else:
                bloom(s, tip, 'lotus')


def knees(s, x, z, count):
    for j in range(count):
        a = j*2.4
        p = np.array([x, -.092, z])+radial(a)*s.u(.12,.5)
        h = s.u(.21,.57)
        s.tube([p, p+UP*h*.45, p+UP*h+radial(a)*.05], [.093, .051, .012], PEAT, 7, split=.043)


def canopy(s, x, z, height, willow, budget):
    """Lift the root crown and let buttresses descend separately into the water."""
    u = s.u
    cypress = 'cypress' in s.name
    foot = (.08 if cypress or willow else .176)*height
    if willow:
        s.foliage = 'willow'
    s.tint = np.array([.74, .82, .64] if willow else [.58, .73, .55])
    if s.name == 'copper_cypress':
        s.tint = np.array([1.16,.63,.4])
    if s.name == 'bald_cypress':
        s.tint = np.array([.85,.94,.86])
    first = len(s.faces.get('leaves', []))
    broadleaf(s, x, z, foot, height*.83, height*(.48 if willow else .44), budget,
              species='willow' if willow else 'birch', lean=(u(-.16, .15), u(-.13, .11)))
    stem = np.array([x, foot, z])
    s.tube([stem-UP*(foot+.12), stem, stem+UP*.19, stem+UP*height*.34],
           [.152, .116, .072, .029])
    for j in range(10):
        a = j*2.4
        v = radial(a)*height*u(.09, .27) if cypress or willow else radial(a)*height*u(.15, .41)
        root = stem+UP*u(.05, .18)
        path = [root, root+v*.48-UP*.03, stem+v*.87-UP*foot*.5,
                np.array([x, -.133, z])+v+radial(a+.9)*.048]
        s.tube(path, [.048, .036, .019, .008], BARK*u(.65, 1.08), 5)
    if willow or cypress:
        # Anchor the trailing shoots in real canopy points, never an enclosing sphere.
        tips = np.asarray(s.points)[np.asarray(s.faces['leaves'][first:])[:, 0], :3]
        outer = np.linalg.norm(tips[:, [0, 2]]-[x, z], axis=1)
        tips = tips[outer > np.median(outer)]
        for i in range(117 if willow else 71):
            start = s.rng.choice(tips)
            a = u(0, tau)
            span = height*u(.09,.32) if willow else height*u(.061,.164)
            span = min(span, start[1]*.83)
            centre = start+radial(a)*span*.21
            side = radial(a+1.57)*height*u(.027,.069)
            for j, t in enumerate((0,.48,1)):
                pt = centre*t+start*(1-t)-UP*span*t+radial(a)*sin(t*3.14)*.047
                row = [s.point(pt+side*sign, np.array([209,220,172])*(.72+.41*t),
                               ((sign+1)*.5, 1-t)) for sign in (-1, 1)]
                if j:
                    s.strip('leaves', prev, row)
                prev = row


def build(s):
    k, u = s.name, s.u
    s.bed(.44, .36, .088 if k != 'peat_bluff' else .264, n=21, moss=k != 'reed_shingle')
    if k == 'antler_mire':
        for sign in (-1, 1):
            v = np.array([sign, 0., 0.])
            path = [v*t*.44+UP*(.087+.28*t*t)+radial(1.7)*.09*sin(6*t) for t in np.linspace(0, 1, 8)]
            s.tube(path, np.linspace(.044, .003, 8), paint('bca481'), 7)
            for pt in path[1:-1]:
                s.tube([pt, pt+UP*.131, pt+UP*.231+v*.071], [.024,.014,.002], paint('dac5a1'))
        s.rock([0, .063, 0], (.135, .152, .214), LILY, n=10)
        rushes(s, [.12,.041,-.26], .431)
    elif k == 'beaver_dam':
        for j in range(11):
            a = u(-.33, .38)
            p = np.array([u(-.125,.125), .055+.018*j, u(-.17,.17)])
            v = radial(a)*u(.24,.54)
            s.tube([p-v, p+UP*.06, p+v], [.039,.045,.026], PEAT*u(.85,1.43), 6, split=.04)
            s.tube([p, p+radial(a+1.1)*.23+UP*.12], [.027,.004], PEAT)
        rushes(s, [-.31,.04,.13], .27)
    elif k == 'bog_snag':
        snag(s, np.zeros(3), .86, .126, forks=8)
        knees(s, .05,.05, 6)
        rushes(s, [.23,.061,.14], .433, species='reed')
    elif k == 'cypress_knees':
        knees(s, 0, 0, 23)
        for i in range(3):
            rushes(s, radial(i*2.1)*.18+UP*.061, .36)
    elif k == 'fungus_raft':
        fallen(s, 0, 0, .129, .235, 1.1, .111)
        for j in range(9):
            pt = np.array([u(-.41,.4), .185, u(-.09,.08)])
            fungus(s, pt, u(.061,.192), u(.054,.11), 'shelf', 8)
    elif k == 'cranberry_mat':
        for j in range(12):
            p = radial(2.4*j)*u(.06, .376)+UP*.081
            s.tuft(p, .191, .21, 8, key='leaves', tint=(158, 194, 118))
            for n in range(2):
                s.rock(p+UP*u(.043, .109)+radial(n*3.14+j)*.047,
                       (.021,.033,.021), paint('9f392e')*u(.68, 1.17), 'birch', 4)
    elif k == 'lily_shoal':
        pads(s, 0, 0, 13, .396, .101)
        rushes(s, [.16,.052,-.15], .327, count=5)
    elif k == 'pitcher_bog':
        for j in range(12):
            p = radial(j*2.4)*u(.09, .34)+UP*.051
            v = UP*u(.21, .53)+radial(j*2.4)*.145
            s.tube([p, p+v*.47, p+v*.9, p+v], [.022, .059, .038, .064],
                   paint('bd6651')*u(.65, 1.21), 9, key='birch', hollow=True)
            blade(s, p+v, p+v+UP*.062+radial(j)*.065, .053, MOSS, bow=.016)
    elif k in ('mangrove_islet', 'weeping_willow'):
        canopy(s, 0, 0, .98, k == 'weeping_willow', 1910)
    elif k in ('peat_bluff', 'cotton_hummock', 'swamp_arum', 'yellow_flag', 'reed_shingle'):
        species = {'peat_bluff': 'sedge', 'cotton_hummock': 'cotton', 'swamp_arum': 'arum',
                   'yellow_flag': 'iris', 'reed_shingle': 'reed'}[k]
        count = {'cotton': 10, 'sedge': 7, 'reed': 8}.get(species, 5)
        for j in range(count):
            p = radial(2.4*j)*u(.085,.35)+UP*(.207 if k == 'peat_bluff' else .053)
            rushes(s, p, u(.21,.53), count=7, species=species)
        if k == 'peat_bluff':
            for j in range(8):
                s.rock([u(-.32, .32), 0, .24], (.117,u(.12,.31),.103), PEAT, 'soil')
    else:
        raise ValueError(k)
    s.rubble(17, span=.391, r=.091, y=.004)
