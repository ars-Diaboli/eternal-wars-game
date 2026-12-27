"""Broken and weathered trunks, petrified wood and winter deadfall."""
from math import cos, sin, tau

import numpy as np

from habitats import unit
from obstacle_parts import BARK, UP, paint, radial
from stone_tors import block, debris
from woodland_obstacles import roots


def trunk(p, path, radii, colour, *, n=21, tear=.54, hollow=True, frost=False,
          fossil=False, birch=False, scorched=False):
    """Track bark ridges, splinter lengths and fissures along a continuous grain."""
    path = np.array(path)
    u = p.u
    grain = [u(.78, 1.15) for _ in range(n)]
    phase = u(0, tau)
    ends = []
    for j, (centre, radius) in enumerate(zip(path, radii, strict=True)):
        t = j/(len(path)-1)
        axis = unit(path[min(j+1, len(path)-1)]-path[max(j-1, 0)])
        if j == 0:
            side = UP if abs(axis[1]) < .8 else radial(phase)
        across = unit(np.cross(side, axis))
        side = np.cross(axis, across)
        ring, rim = [], []
        for i in range(n):
            a = tau*i/n+.25*sin(3*t)+t*.36
            ray = side*cos(a)+across*sin(a)
            crack = (i == n//3 or i == n-3) and t > .26
            width = radius*(.91+.14*grain[i]+.095*sin(4*a+phase)+u(-.038, .038))
            split = u(-.19, 1.08)*radius*tear if j == len(path)-1 else 0
            if j == 0:
                split = -u(.02, .44)*radius*tear
            pt = centre+ray*width*(.69 if crack else 1)+axis*split
            tone = colour*grain[i]*(.82+.24*t)*(.44 if crack else 1)
            if scorched:
                if i in (0, 1, n-1, n-2, n//3):
                    tone = paint('352c28')*grain[i]
                elif i in (2, n-3) or split > .27*radius:
                    tone = paint('d1a26d')*grain[i]
            if frost and ray[1] > .62+u(-.19, .21):
                pt += UP*radius*u(.16, .43)
                tone = paint('f0f7ff')
            rim.append(pt)
            ring.append(p.point(pt, tone, (i/n, 1-t)))
        ring.append(p.point(rim[0], p.points[ring[0]][3:], (1, 1-t)))
        if j:
            p.strip('birch' if birch else 'bark', prev, ring)
        if j == len(path)-1 or j == 0 and not (birch or scorched):
            direction = 1 if j else -1
            ends.append((centre, radius, axis*direction, rim[::direction], ring[:-1][::direction]))
        prev = ring

    # Thin pale sapwood surrounds exposed growth rings or a hollow, carbonised heart.
    if fossil:
        bands = ((.94, .02, '743d31'), (.83, .03, 'bc7452'), (.71, .06, 'd9b786'),
                 (.64, .06, 'ad5e37'), (.42, .08, 'cf996d'), (.35, .074, '9a573c'),
                 (.16, .12, 'd5b484'))
    elif hollow:
        bands = ((.88, .04, 'cfac79'), (.71, .09, '9c724f'), (.61, .13, 'b18c64'),
                 (.53, .42, '60412e'), (.43, .85, '33241d'))
    else:
        bands = ((.87, .04, 'd2b988'), (.72, .07, 'a47a54'),
                 (.6, .05, 'c9a175'), (.32, .09, '9b6447'))
    for centre, r, axis, rim, prev in ends:
        for width, depth, code in bands:
            ring = []
            for i, point in enumerate(rim):
                pt = centre+(point-centre)*width-axis*r*depth
                tone = paint(code)*(.47 if i % 9 == 2 else u(.95, 1.16))
                ring.append(p.point(pt, tone))
            p.strip('rock' if fossil else 'soil', prev+[prev[0]], ring+[ring[0]])
            prev = ring
        core = p.point(centre-axis*r*depth, paint(code)*.71)
        for i in range(n):
            p.tri('soil', prev[i-1], core, prev[i])
    return path


def bough(p, start, reach, r, colour, *, forks=2, birch=False):
    side = unit(np.cross(reach, UP))*np.linalg.norm(reach)
    key = 'birch' if birch else 'bark'
    bend = side*p.u(-.21, .21)
    path = [start+reach*t+bend*sin(t*4)+UP*r*sin(t*8)+side*p.u(-.06, .06)*t for t in (0, .28, .59, .87, 1)]
    p.tube(path, [r, r*.76, r*.51, r*.32, r*.21], colour, 7, key=key, split=r*.51)
    for j in range(forks):
        begin = path[1+j%3]
        tip = begin+reach*p.u(.21, .48)+side*(-1 if j%2 else 1)*p.u(.2, .47)
        tip += UP*np.linalg.norm(reach)*p.u(.03, .37)
        mid = (begin+tip)*.5+bend*.51-UP*r*.36
        p.tube([begin, mid, tip], [r*.46, r*.29, .004], colour, key=key)
        p.tube([mid, mid+reach*.22+UP*r*1.14], [r*.26, .002], colour, 4, key=key)


def bank(p, sites, *, snow=False, ash=False):
    for x, z, w, h in sites:
        colour = p.rng.choice(('727174', '958e86', 'a4a49a', '858a8d'))
        block(p, x, z, w, w*p.u(.61, 1.02), h, colour, (6, 5, 6), y=-.015,
              dip=w*p.u(-.37, .37), angle=p.u(-1, 1), lichen=.22 if not ash else 0,
              snow=p.u(.035, .096) if snow else 0)


def litter(p, sites, *, snow=False):
    """Dry branch fragments caught between stones and tufts of winter grass."""
    for x, z in sites:
        start = np.array([x, .038, z])
        block(p, x, z, .163, .109, .112, '887056', (4, 3, 3), key='soil', snow=.045 if snow else 0)
        p.tuft(start, p.u(.097, .159), .116, count=6, tint=(181, 154, 102))
        end = start+radial(p.u(0, tau))*.276
        p.tube([start, (start+end)*.5+UP*.04, end], [.027, .019, .008], BARK, split=.024)


def avalanche(p):
    p.bed(1.37, .686, .224, n=25)
    bank(p, [(-1.06, -.27, .412, .62), (-.89, .057, .319, .466),
             (-.371, -.55, .46, .456), (-.019, -.41, .335, .568),
             (.73, .02, .378, .381), (1.17, .157, .365, .485),
             (.6, -.335, .431, .59), (.021, .384, .554, .247),
             (.411, .502, .353, .287), (-.818, .453, .387, .186)], snow=True)
    for j, (x, z, height, angle, length, radius, lift) in enumerate((
            (.084, -.023, .388, -.43, 2.933, .135, -.29),
            (.29, .091, .412, .434, 1.935, .112, -.267),
            (-.042, .257, .297, -.121, 2.647, .103, .226),
            (-.58, .317, .518, .61, 1.83, .109, -.225),
            (.103, .184, .669, -.397, 2.718, .155, .16))):
        start = np.array([x, height, z])
        axis = radial(angle)*length+UP*lift
        side = radial(angle+tau/4)
        path = [start+axis*t+UP*radius*.32*sin(7*t)+side*.047*cos(6*t) for t in np.linspace(-.5, .5, 9)]
        points = trunk(p, path, np.linspace(radius, radius*.77, 9), BARK*p.u(.72, 1.16),
                       tear=.94, hollow=j % 2 == 0, frost=True)
        for k in range(5):
            arm = side*(-1 if k%2 else 1)*p.u(.12, .43)+UP*p.u(.038, .198)
            bough(p, points[1+k], arm+axis*.05, radius*.33, BARK*.77, forks=k % 2)
    debris(p, ['a6a6a3', '817e7b'], [(-1.133, .478, -.44), (1.086, -.3, -.35)], 8, .192, snow=True)
    litter(p, [(-.583, .624), (.437, -.662), (.762, .469), (-1.256, -.119)], snow=True)


def petrified(p):
    p.bed(.656, .392, .079)
    for x, z, y, angle, length, r, lift in ((-.413, -.105, .177, .337, .663, .208, .044),
                                             (.184, -.062, .21, .93, .483, .21, .134),
                                             (.55, .243, .144, 1.277, .234, .164, .108),
                                             (-.304, .306, .107, 1.486, .29, .102, .148)):
        axis = radial(angle)*length+UP*lift
        pos = np.array([x, y, z])
        path = [pos+axis*t+UP*r*.053*sin(t*4) for t in np.linspace(-.5, .5, 8)]
        trunk(p, path, np.linspace(r, .879*r, 8), paint('b37b5e')*p.u(.81, 1.09),
              n=21, fossil=True, tear=.23)
    block(p, -.266, -.294, .183, .157, .291, '945543', (5, 5, 4), lean=-.102)
    block(p, .366, -.253, .218, .147, .211, 'bb7f54', (5, 4, 4), lean=.079)
    block(p, -.114, .14, .231, .173, .198, 'b18e73', (5, 3, 4), key='soil')
    debris(p, ['b58760', '9c7359', 'a46b46'], [(.051, .19, -.19), (-.564, .113, 1.812)], 6, .116)


def uprooted(p):
    p.bed(.859, .406, .099, n=22)
    bank(p, [(.371, -.234, .398, .513), (.685, -.239, .316, .427),
             (-.39, .313, .293, .301), (.693, .32, .229, .163)])
    base = np.array([-.671, .423, -.091])
    block(p, -.764, -.086, .208, .58, .737, '694e39', (6, 9, 9), key='soil', lean=.129)
    path = [base+np.array([1.749*t, -.247*t+.056*sin(8*t), .276*t]) for t in np.linspace(0, 1, 11)]
    wood = paint('ad8460')
    trunk(p, path, [.271, .21, .184, .162, .149, .151, .144, .133, .126, .114, .11],
          wood, n=27, tear=1.36)
    for i in range(18):
        a = i*tau/18+p.u(-.091, .091)
        ray = np.array([0, cos(a), sin(a)])
        end = ray*p.u(.473, .821)+np.array([p.u(-.467, -.105), 0, 0])
        reach = np.array([end[0], max(end[1], -.402), end[2]])
        bend = np.array([-.107, p.u(-.092, .092), p.u(-.117, .117)])
        start = path[1]+ray*.101
        arm = [start, base+.374*reach, base+.61*reach+bend, base+.857*reach, base+reach]
        p.tube(arm, [.119, .088, .065, .038, .016], wood*p.u(.53, .86), 7, split=.082)
        for k in (1, 2):
            tip = arm[k]+reach*.38+radial(a+k*3.1)*p.u(.076, .218)
            tip[1] = max(.01, tip[1])
            p.tube([arm[k], (tip+arm[k])*.5+bend*.41, tip], [.036, .019, .003], wood*.615)
    for i in (2, 4, 7, 8):
        bough(p, path[i], radial(i*2.7)*.414+UP*.173, .061, wood, forks=1)
    debris(p, ['8d7256', '73614e'], [(-.639, .497, -.11), (.826, -.158, .07)], 7, .163)
    litter(p, [(-.165, .37), (.59, .44), (-.069, -.406)])


def lightning(p):
    p.bed(.763, .658, .144, n=21)
    bank(p, [(-.521, .271, .361, .334), (.536, -.224, .382, .524),
             (-.634, -.328, .317, .437), (.175, -.533, .273, .431),
             (.271, .592, .313, .186), (.662, .299, .293, .24)], ash=True)
    wood = paint('766053')
    path = [np.array([.193*cos(t*6), t*2.017, .114*sin(t*8)]) for t in np.linspace(0, 1, 17)]
    radii = [.395, .339, .302, .259, .214, .196, .178, .169, .157,
             .161, .154, .143, .144, .129, .116, .106, .098]
    trunk(p, path, radii, wood, n=31, tear=2.8, scorched=True)
    # Scorched ribbons of bark curl away from the lightning scar.
    for j in range(9):
        a = j*tau/9
        length = p.rng.randrange(9, 17)
        stripe = [path[k]+radial(a+k*.082)*radii[k]*.936 for k in range(length)]
        stripe[-1] += radial(a)*.098+UP*p.u(.072, .359)
        p.tube(stripe, np.linspace(.072, .007, length), paint('473931' if j%3 else 'c69664'), 6)
    for j in range(9):
        a = 2.39*j
        reach = radial(a)*p.u(.517, .856)+UP*p.u(.237, .61)
        bough(p, path[4+j], reach, .078, wood*p.u(.72, 1.13), forks=3)
    roots(p, path[3], 1.037, .423, 14, wood*.86, collar=.143)
    debris(p, ['73665d', '6b6458'], [(-.313, .673, -.202), (.56, -.602, 1.1)], 7, .217)
    litter(p, [(.684, .423), (-.586, .478), (-.455, -.612), (.211, -.744)])


def silver(p):
    p.bed(.757, .429, .091)
    bank(p, [(-.621, .263, .357, .424), (-.169, .155, .316, .273),
             (-.379, -.318, .36, .445), (.17, -.253, .329, .361),
             (.515, .363, .311, .374), (.837, -.128, .267, .287)])
    for x, z, h, r, phase in ((-.419, .012, 1.381, .106, 0), (.413, .041, 1.036, .086, 2.6)):
        wood = paint('e2d8be')
        path = [np.array([x+.068*sin(t*6)+t*x*.27, h*t, z+.078*cos(t*7)]) for t in np.linspace(0, 1, 13)]
        trunk(p, path, np.linspace(r*1.35, r*.29, 13), wood, n=17, tear=1.35, birch=True)
        for j in range(11):
            a = j*2.4+phase
            span = (1-j*.041)*h
            reach = (radial(a)*p.u(.263, .476)+UP*p.u(.144, .316))*span
            bough(p, path[3+j%9], reach, r*(.429-.024*j), wood*p.u(.79, 1.06),
                  forks=3 if j < 5 else 2, birch=True)
        roots(p, path[3], .471, .26, 8, paint('937e68'), collar=r*.5)
    debris(p, ['857a68', 'a59c92'], [(-.581, .453, -.21), (.669, -.321, .11)], 7, .157)
    litter(p, [(-.192, .417), (.631, -.432), (-.797, -.135), (.293, .383)])


def build(p):
    recipes = dict(avalanche_jam=avalanche, fossil_timber=petrified, root_plate=uprooted,
                   thunder_snag=lightning, white_snags=silver)
    recipes[p.name](p)
    # Seat torn fibres, roots and the foot of the standing snags on the same soil line.
    p.points = [(x, max(-.016, y), z, *rgb) for x, y, z, *rgb in p.points]
    # The woodland atlas has birch bark in the mineral atlas's crystal quadrant.
    if 'crystal' in p.faces:
        p.faces['rock'].extend(p.faces.pop('crystal'))
