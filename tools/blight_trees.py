"""Broken crowns, pollards, stranglers and silk-draped deadwood on cursed ground."""
from math import pi, sin, tau

import numpy as np

from blight_webs import spider_site, veil
from obstacle_parts import BARK, FLINT, UP, paint, radial
from woodland_obstacles import roots


ASH = paint('998b7e')
ROT = paint('735647')
BLEACHED = paint('d0bf9e')
SILT = paint('d3cabb')


def bole(s, path, radii, wood, *, strands=6, split=.087, spread=.49, key='bark'):
    """Old wound rolls, twisting buttresses and splintered rim follow the living grain."""
    u = s.u
    path = np.asarray(path)
    s.tube(path, radii, wood, 15, key=key, hollow=True, split=split)
    roots(s, path[1], spread, path[1][1], 9, wood, collar=radii[0]*.37, y=.003)
    for j in range(strands):
        angle = j*tau/strands+u(-.27, .27)
        furrow = [p+radial(angle+k*.25)*r*.88 for k, (p, r) in enumerate(zip(path, radii))]
        tip = furrow[-1]+UP*u(.018, split*1.86)+radial(angle)*u(-.021, .04)
        s.tube(furrow+[tip], [r*u(.13, .32) for r in radii]+[.002], wood*u(.74, 1.36), 5, key=key)
        fork = furrow[1]+radial(angle)*.12
        s.tube([path[1], fork, radial(angle+.42)*spread*.87+path[0]+UP*.011],
               [.057, .028, .004], wood*.85, 5)
    return path


def limb(s, base, angle, reach, rise, width, colour, *, forks=4, fracture=False):
    """An old branch grows out from the bole, turns into the light, then forks."""
    u = s.u
    run, side = radial(angle), radial(angle+pi/2)
    bend = u(-.29, .29)
    path = [base+run*reach*(t+u(-.09, .09))+side*reach*(bend*sin(t*pi)+u(-.09, .09))
            +UP*(rise*t+reach*u(-.21, .149)) for t in (.23, .42, .61, .83, 1)]
    path.insert(0, base)
    radii = [1, .84, .64, .5, .36, .29 if fracture else .065]
    s.tube(path, np.array(radii)*width, colour, 7, split=.042 if fracture else 0)
    for i in range(forks):
        root = path[1+i%4]
        a = angle+(-1)**i*u(.55, 1.59)
        v = radial(a)*u(.21, .57)*reach
        tip = root+v+UP*u(.077, .251)
        joint = root+v*.78+UP*u(.022, .107)
        twig = tip+radial(a+.87)*reach*.214+UP*u(-.042, .12)
        s.tube([root, joint, tip, twig], [.35*width, .187*width, .011, .002], colour*u(.8, 1.2), 5)
        for p in (joint, tip):
            v = radial(a+u(1.11, 3.8))*u(.051, .133)
            s.tube([p, p+v*.58+UP*.07, p+v+UP*u(.076, .16)], [.009, .005, .001], colour, 3)
    return path


def brackets(s, point, angle, r, count):
    """Overlapping conks, the old dark upper tiers edged with a strip of new growth."""
    u = s.u
    for tier in range(count):
        direction = angle+u(-.48, .48)
        base = point-UP*tier*r*.46+radial(direction)*r*.34
        scale = r*u(.59, 1.16)
        edge = [u(.91, 1.09) for _ in range(11)]
        for j, (reach, y, colour) in enumerate([(.04, -.11, 'ac835c'), (.95, -.04, 'cfaa74'),
                                               (1, .08, 'ecd39c'), (.8, .14, 'b46937'), (.03, .37, '6f4129')]):
            row = []
            for i, t in enumerate(np.linspace(-1.6, 1.6, len(edge))):
                p = base+radial(direction+t)*reach*scale*edge[i]
                p += UP*scale*(y+.107*sin(t*4+direction)*reach)
                row.append(s.point(p, paint(colour)*u(.88, 1.08), (i/10, j/4)))
            if j:
                s.strip('birch', prev, row)
            prev = row


def stumps(s):
    u = s.u
    elder = s.name == 'blighted_elder'
    pollard = s.name == 'knuckle_hornbeam'
    w = .197 if elder else .143
    wood = BARK if elder else ROT
    path = bole(s, [[0, 0, 0], [.016, .15, -.04], [-.043, .35, 0], [.021, .48, .013],
                    [-.04, .66 if elder else .583, .05]], [w*1.54, w*1.21, w, w*.96, w*.87],
                wood, strands=11, split=.206 if elder else .12)
    for j in range(8 if elder else 5):
        a = j*2.4
        start = path[2+j%2]
        elbow = start+radial(a)*u(.21, .34)+UP*u(.02, .13)
        knuckle = elbow+radial(a+.39)*.071+UP*u(.071, .167)
        s.tube([start, elbow, knuckle], [.116, .072, .077 if pollard else .046],
               wood*u(.76, 1.28), 9, split=.071, hollow=j%2 == 0)
        if pollard:
            for k in range(6):
                ray = radial(a+k*2.4)*u(.086, .219)
                height = u(.194, .612)
                switch = [knuckle+ray*t+UP*t*height+radial(k+5*t)*.037 for t in (0, .34, .57, .81, 1)]
                s.tube(switch, [.021, .015, .011, .007, .001], BARK*u(.64, 1.24), 5)
                s.tube([switch[2], switch[2]+ray*.5+UP*.134], [.009, .001], ROT, 4)
        elif elder or j%2:
            limb(s, knuckle, a+.59, .183, u(.113, .248), .041, wood, forks=3)
        if pollard and j%2:
            brackets(s, elbow, a, .115, 3)
    for j in range(4 if not pollard else 1):
        a = .83+j*1.901
        base = path[3]+radial(a)*w*.83
        brackets(s, base+UP*u(-.08, .159), a, .152 if not elder else .122, 3+j%2)
        if s.name == 'blister_stump':
            foot = radial(a)*.437
            veil(s, base, path[3], foot, foot+radial(a+1.55)*.17, .082)
            s.rock(foot, (.14, .196, .127), FLINT*.86, n=10)


def twisted(s):
    u = s.u
    locust = s.name == 'crook_locust'
    fork = s.name == 'ashen_fork'
    if locust:
        path = [[0, 0, 0], [-.082, .148, .06], [-.221, .289, .02], [.031, .439, .018],
                [.203, .576, -.023], [.105, .704, -.053], [.269, .829, -.023]]
    else:
        path = [[0, 0, 0], [.049, .14, .03], [-.067, .313, .07], [.011, .457, .02],
                [-.043, .652, -.005], [-.017, .8, -.089], [-.12, .913, -.06]]
    colour = ASH if fork else BARK if locust else ROT*1.22
    girth = .111 if fork else .123 if locust else .168
    path = bole(s, path, girth*np.array([1.37, 1.17, .92, .87, .73, .47, .24]),
                colour, strands=9, split=.095)
    arms = []
    for j in range(9 if locust else 12):
        angle = j*2.4+u(-.21, .21)
        base = path[2+j%5]
        rise = u(.34, .76) if fork else u(.133, .51)
        reach = u(.39, .873) if locust else u(.34, .693)
        branch = limb(s, base, angle, reach, rise, u(.038, .074), colour*u(.81, 1.28),
                      forks=5 if fork else 6, fracture=j%4 == 2)
        arms.append((angle % tau, branch))
        if s.name == 'widow_oak':
            for k in range(3):
                p = branch[k+1]
                droop = min(p[1]-.041, u(.161, .617))
                v = radial(angle+k*2.4)
                chain = [p+v*.037*sin(t*pi*3)-UP*droop*t for t in (0, .25, .6, .82, 1)]
                s.tube(chain, [.018, .013, .011, .005, .001], paint('84805b'), 4)
                if k == 1:
                    s.tuft(chain[2], .095, .126, 4, tint=(146, 121, 97))
    if fork:
        arms.sort(key=lambda pair: pair[0])
        for j, (a, branch) in enumerate(arms):
            if j%3 != 1:
                neighbour = arms[j-1][1]
                veil(s, branch[4], neighbour[3], branch[1], neighbour[1], .113)
            if j%4 == 0:
                rock = radial(a)*.596
                s.rock(rock, (.163, .166, .128), FLINT*.89, n=9)
                veil(s, branch[4], branch[1], rock+UP*.102, path[1], .066)
    elif locust:
        for j in range(4):
            limb(s, path[3+j%3], 2.71+j*.453, .69, u(.065, .231), .043, ASH*.94, forks=4)
    else:
        brackets(s, path[2]+radial(1.7)*.127, 1.7, .103, 4)


def willow(s):
    u = s.u
    leaf = s.name == 'mourning_broom'
    if leaf:
        s.tint = np.array([1.18, 1.09, 1.43])
    wood = ASH if not leaf else BARK*.78
    path = bole(s, [[0, 0, 0], [.087, .162, 0], [-.105, .38, .048], [-.055, .581, .061],
                    [.039, .78, -.019]], [.201, .168, .143, .103, .077], wood, strands=8)
    for j in range(11 if leaf else 12):
        a = j*2.4+u(-.25, .25)
        origin = path[2+j%3]
        reach = radial(a)*u(.362, .712)
        side = radial(a+pi/2)
        h = u(.167, .398)
        bough = [origin+reach*t+UP*(sin(t*pi)*h-.097*t)+side*.076*sin(7*t)
                 for t in np.linspace(0, 1, 8)]
        s.tube(bough, [.07, .061, .044, .034, .032, .027, .017, .009], wood*u(.77, 1.28), 8)
        for k in range(3 if leaf else 4):
            start = bough[4+k]
            v = side*u(-.26, .246)+reach*u(.11, .49)
            hang = u(.34, .92)*start[1]
            strand = [start+v*t+UP*(.074*sin(pi*t)-hang*t*t) for t in np.linspace(0, 1, 7)]
            s.tube(strand, [.022, .017, .013, .01, .007, .004, .001], wood, 4)
            if leaf:
                for n in range(1, 6):
                    base = strand[n]
                    axis = radial(n*2.4+k+a)
                    fall = min(base[1]-.014, u(.126, .246))
                    colour = SILT*u(.76, 1.19)
                    width = u(.073, .111)
                    for m, t in enumerate([0, .5, 1.]):
                        p = base-UP*fall*t+axis*width*sin(2*t)
                        row = [s.point(p+side*width*x+axis*abs(x)*.025, colour, ((1+x)/2, t))
                               for x in (-1, 0, 1)]
                        if m:
                            s.strip('leaves', prev, row)
                        prev = row
            elif k:
                if (j+k)%3:
                    veil(s, other[0], start, other[-1], strand[-1], .054)
                s.tube([strand[3], strand[4]+side*.07, strand[-1]+side*.115],
                       [.012, .008, .001], wood, 4)
            other = strand
        if not leaf:
            limb(s, bough[2], a+.61, .237, u(.021, .172), .033, wood, forks=2)


def strangler(s):
    path = bole(s, [[0, 0, 0], [0, .152, .013], [.04, .282, -.048], [-.125, .514, 0],
                    [.029, .743, .04]], [.136, .097, .082, .101, .064], ROT, strands=4)
    for j in range(15):
        angle = j*2.4
        bough = path[-1]+radial(angle)*s.u(.177, .481)+UP*s.u(-.19, .13)
        fork = bough+radial(angle+.32)*.132+UP*.162
        s.tube([path[3], path[-1], bough, fork], [.06, .048, .032, .012], BARK*.75, 6, split=.037)
        # A lattice of aerial roots tightens around the dead host.
        height = bough[1]
        twist, width, foot = s.u(-2.41, 2.41), s.u(.031, .078), s.u(.127, .495)
        root = [UP*height*t+radial(angle+twist*(1-t))*(.17+foot*(1-t)**3+.04*sin(t*9+j))
                for t in np.linspace(0, .88, 9)]
        s.tube(root+[bough], np.linspace(width, .016, 10), ASH*s.u(.69, 1.32), 7)
        if j%2:
            foot = bough*1.24
            foot[1] = .006
            s.tube([bough, .5*(bough+foot)+radial(j)*.04, foot], [.026, .017, .009], ASH, 5)
        else:
            limb(s, fork, angle+.45, .263, .179, .041, ROT, forks=3)


def larch(s):
    u = s.u
    s.tint = np.array([1., .96, 1.09])
    path = [UP*1.5*t+radial(4*t)*.077 for t in np.linspace(0, 1, 14)]
    s.tube(path, np.linspace(.106, .013, 14), BARK, 12, split=.112)
    roots(s, path[2], .344, .231, 10, ROT)
    for j in range(31):
        a = j*2.4
        t = 2+j%11
        base = path[t]
        v = radial(a)*u(.34, .611)*(1-t/18)
        elbow = base+v*.57-UP*.084
        tip = base+v+UP*u(-.048, .114)
        s.tube([base, elbow, tip], [.036, .021, .005], BARK, 5)
        for k in range(3):
            twig = elbow+(tip-elbow)*k*.36
            end = twig+radial(a+(-1)**k*1.1)*.142+UP*.052
            s.tube([twig, end], [.011, .002], ASH, 4)
            if (j+k)%2:
                s.tuft(end, .109, .114, 3, key='needles', tint=(158, 136, 97))
        if j%3:
            veil(s, elbow, tip, elbow-UP*.126, tip-UP*u(.054, .165), .042)


def aspens(s):
    u = s.u
    for j in range(5):
        a = j*2.4
        p = radial(a)*u(.174, .392)
        spread = radial(a+u(-.67, .67))*u(.074, .309)
        h = u(.872, 1.391)
        path = [p+UP*h*t+spread*t**2+radial(5*t+j)*.04 for t in np.linspace(0, 1, 9)]
        s.tube(path, np.linspace(.083, .022, 9), BLEACHED*u(.83, 1.19), 9, key='birch', split=.063)
        roots(s, path[1], .185, .129, 5, ASH, collar=.03, y=.004)
        for k in range(4):
            limb(s, path[4+k], a+k*2.4, u(.131, .224), u(.092, .255), .024, ASH,
                 forks=1 if k != 2 else 2)
        centre = path[5]
        for k in range(13):
            tip = centre+radial(k*2.4)*u(.053, .161)+UP*u(.071, .284)
            s.tube([centre, (centre+tip)*.5+radial(k)*.054, tip], [.012, .007, .001], ROT, 3)


def build(s):
    s.bed(.36, .337, .077)
    if s.name in ('blister_stump', 'blighted_elder', 'knuckle_hornbeam'):
        stumps(s)
    elif s.name in ('ashen_fork', 'crook_locust', 'widow_oak'):
        twisted(s)
    elif s.name in ('lace_willow', 'mourning_broom'):
        willow(s)
    elif s.name == 'strangler_fig':
        strangler(s)
    elif s.name == 'shroud_larch':
        larch(s)
    elif s.name == 'witch_aspen':
        aspens(s)
    else:
        spider_site(s)
    s.rubble(10, span=.354, r=.082, y=.003)
