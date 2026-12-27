"""Dryland blockers. Keep the profile of each species clear above the desert floor."""
from math import cos, pi, sin, tau

import numpy as np

from habitats import unit
from obstacle_parts import BARK, UP, paint, radial
from woodland_obstacles import roots


STRAW = paint('d9af72')
UMBER = paint('805335')
LIMESTONE = paint('c69a73')
SCARLET = paint('d06745')


def thorn(s, foot, reach, width, colour):
    """Three planes meet at the tip. Use only on the outline or in small clusters."""
    axis = unit(reach)
    side = unit(np.cross(axis, UP if abs(axis[1]) < .9 else radial(0)))
    across = np.cross(side, axis)
    top = s.point(foot+reach, colour*1.21, (.46, .22))
    ring = []
    for j in range(3):
        a = j*tau/3
        edge = foot+width*(side*cos(a)+across*sin(a))
        ring.append(s.point(edge, colour*.83, (.46+.11*cos(a), .56+.1*sin(a))))
    for j in range(3):
        s.tri('birch', ring[j-1], top, ring[j])


def skin(s, path, radii, colour, n, *, angle=0, flat=1., ribs=False, clay=False):
    """Sweep folded, sun-faded skin around a bent stem, pad, or earthen chimney."""
    u = s.u
    key = 'soil' if clay else 'gills' if ribs else 'birch'
    axis = unit(path[-1]-path[0])
    side = radial(angle)
    if abs(axis@side) > .9:
        side = radial(angle+pi/2)
    facets = [u(.80, 1.18) if clay else u(.96, 1.04) for _ in range(n)]
    levels = []
    for j, (centre, r) in enumerate(zip(path, radii, strict=True)):
        axis = unit(path[min(j+1, len(path)-1)]-path[max(0, j-1)])
        across = unit(np.cross(side, axis))
        side = np.cross(axis, across)
        t = j/(len(path)-1)
        rim, ring = [], []
        for i in range(n):
            groove = ribs and i % 2
            a = tau*i/n+.16*t
            profile = (side*cos(a)+flat*across*sin(a))*facets[i]
            v = centre+profile*r*(.89 if groove else 1.)
            if clay:
                v += (UP*u(-.21, .22)+profile*u(-.15, .16))*r
            value = (.73+.41*t)*u(.91, 1.1)*(.69 if groove else 1)
            # Cork at the soil line, scabbed patches on older tissue.
            tint = UMBER if j == 0 or (t < .45 and u(0, 1) < .085) else colour
            ring.append(s.point(v, tint*value, (i/n, 1-t)))
            rim.append(v)
        ring.append(s.point(rim[0], s.points[ring[0]][3:], (1, 1-t)))
        if j:
            s.strip(key, prev, ring)
        prev = ring
        levels.append(rim)
    tip = s.point(centre+axis*r*.21, colour, (.52, .43))
    for i in range(n):
        s.tri(key, prev[i], tip, prev[i+1])
    return levels


def barrels(s):
    u = s.u
    # Older parent leaning downslope, pups at its base and one offset in the gravel.
    clump = [(-.077, -.097, .565, .245, 26), (.201, .102, .31, .155, 18),
             (-.164, .181, .242, .132, 16), (-.292, -.223, .18, .109, 12),
             (.276, -.152, .156, .088, 12), (.073, .288, .133, .078, 12)]
    for k, (x, z, h, r, n) in enumerate(clump):
        base = np.array([x, .002, z])
        axis = UP+radial(2.4*k+.6)*u(.07, .27)
        stem = [base+axis*h*t for t in (0, .23, .49, .72, .89, .97, .99)]
        rim = skin(s, stem, r*np.array([.59, .93, 1, .95, .76, .44, .23]),
                   paint('a3a456')*u(.88, 1.09), n, ribs=True)
        for j in range(2, 6):
            for i in range(0, n, 2 if not k else 4):
                p = rim[j][i]
                ray = unit(p-stem[j])
                direction = ray*.64+UP*(j*.25-.66)
                thorn(s, p, direction*r*u(.21, .29), r*.063, paint('edc07c'))
        if k < 2:
            for j in range(5-k*3):
                p = rim[-2][j*4]
                axis = UP*r*u(.11, .26)+radial(j*1.1)*r*.098
                skin(s, [p, p+axis*.71, p+axis], r*np.array([.039, .107, .052]),
                     SCARLET*u(.81, 1.16), 5)
            s.rock(stem[-1]-UP*r*.04, (.28*r, .13*r, .26*r), STRAW, 'soil')


def saguaro(s):
    u = s.u
    green = paint('809350')

    def arm(start, angle, reach, height, r, n):
        outward = radial(angle)
        stem = [start+outward*reach*x+UP*height*y for x, y in
                [(0, 0), (.52, .04), (.87, .14), (.99, .32), (1.01, .66),
                   (1.09, .90), (1.08, .98), (1.07, 1)]]
        radii = r*np.array([.74, .82, .96, .93, 1.04, .91, .59, .23])
        ring = skin(s, stem, radii, green*u(.87, 1.1), n, angle=angle+pi/2, ribs=True)
        for j in (3, 4, 5, 6):
            for i in range(0, n, 2 if n >= 18 else 4):
                p = ring[j][i]
                thorn(s, p, unit(p-stem[j]+UP*.039)*r*.273, r*.079, paint('dfbf8a'))
        return stem[-1]

    top = arm(UP*.002, 2.4, .041, 1.25, .103, 24)
    arm(UP*.33, .09, .282, .557, .076, 18)
    arm(UP*.61, 2.98, .316, .451, .073, 18)
    arm(UP*.74, 1.38, .181, .231, .052, 14)
    arm(np.array([-.139, .003, -.163]), 3.86, .046, .42, .079, 16)
    arm(np.array([.186, .002, .092]), .95, .026, .204, .052, 12)
    for j in range(5):
        thorn(s, top+radial(j*1.3)*.035, UP*u(.022, .051), .014, paint('e2d4a0'))


def pear(s):
    """Flattened pads alternate planes as the parent loses sap and hardens."""
    u = s.u

    def pad(start, angle, length, tilt, *, old=False, fruit=False):
        rise = (UP*cos(tilt)+radial(angle)*sin(tilt))*length
        stem = [start+rise*t for t in (0, .16, .43, .73, .90, .985)]
        width = length*u(.29, .365)
        skin(s, stem, width*np.array([.22, .64, .97, 1, .72, .29]),
             paint('89844f' if old else '9aa666')*u(.9, 1.12), 12, flat=.315, angle=angle)
        lateral = unit(np.cross(radial(angle), UP))
        for j in range(2, 5):
            for sign in (-1, 1):
                thorn(s, stem[j]+lateral*sign*width*(.255 if j < 4 else .18),
                      lateral*sign*.026+UP*.012, .0076, STRAW)
        if fruit:
            for j, delta in enumerate([-.44, .23]):
                root = start+rise*.914+radial(angle)*width*delta
                tip = unit(unit(rise)+UP)*u(.052, .086)+radial(angle)*delta*.063
                skin(s, [root, root+tip*.61, root+tip], [.011, .021, .014],
                     paint('b0434c' if not j else 'ba5946'), 6, angle=angle)
        return start+rise*.895

    for i, (x, z, angle) in enumerate([(-.045, .032, 3.46), (.049, -.065, .17), (.009, .062, 1.62)]):
        p = pad(np.array([x, .002, z]), angle, .251, .55, old=True)
        q = pad(p, angle+.45, .33 if not i else .268, u(.13, .39))
        pad(q, angle-.24, u(.209, .291), .45, fruit=True)
        pad(p, angle-.61, .213, 1.02, fruit=True)
        if i != 2:
            pad(q, angle+1.86, .195, .81, fruit=True)


def blade(s, base, angle, span, rise, width, colour, *, swan=False, teeth=False):
    """Fold a fleshy blade around its central groove. The margins bleach first."""
    vector, side = radial(angle), radial(angle+pi/2)
    curl = s.u(-.23, .23)
    profile = (.08, .31, .72, 1, .91, .54, .033) if swan else (.36, .76, 1, .8, .37, .027)
    for j, w in enumerate(profile):
        t = j/(len(profile)-1)
        arch = span*(.35 if swan else .165)
        p = base+vector*span*t+UP*(rise*t+arch*sin(pi*t))
        normal = unit(UP*span-vector*(rise+pi*arch*cos(pi*t)))
        p += side*curl*t*t*span
        row = []
        for x, y, value in [(1, 0, 1.24), (0, -.15, 1), (-1, -.02, 1.19), (0, -.62, .68)]:
            edge = p+(side*x+normal*y)*max(.04, w)*width
            shade = colour*(.65+.51*t)*value
            if j == len(profile)-1 and not swan:
                shade = UMBER
            row.append(s.point(edge, shade, (.5+.48*x, 1-t)))
            if teeth and j in (2, 3, 4) and x:
                thorn(s, edge, (side*x*.86+vector*.48)*width*.24, width*.072, UMBER)
        if j:
            s.strip('gills', prev+[prev[0]], row+[row[0]])
        prev = row
    if teeth:
        thorn(s, p, unit(vector*span+UP*(rise-pi*arch))*.042, .006, UMBER)


def agave(s, swan):
    u = s.u
    base = np.array([-.051, .036, -.031])
    colour = paint('90ae86' if swan else '689591')
    count = 27 if swan else 32
    for j in range(count):
        a = j*2.39996+u(-.12, .12)
        t = j/count
        length = (.50-.40*t*t)*u(.81, 1.21)
        height = (.05+.52*t)*u(.79, 1.08)
        tint = STRAW*.71 if j < 3 else colour*u(.83, 1.16)
        blade(s, base, a, length, height*(.72 if swan else 1),
              (.113 if swan else .059)*u(.72, 1.19), tint, swan=swan, teeth=not swan and 4 <= j < 21)
    if swan:
        # A bending, tapering raceme with honey-coloured blooms and dry lower bracts.
        path = [base+np.array([.55*t*t, .97*sin(t*2.21)*.78, -.13*t]) for t in np.linspace(0, 1, 24)]
        s.tube(path, np.linspace(.035, .012, len(path)), colour, 7, key='birch')
        for j in range(8, len(path)):
            axis = unit(path[j]-path[j-1])
            across = unit(np.cross(axis, radial(1.57)))
            for k in range(7):
                a = k*tau/7+j*2.4+u(-.16, .16)
                outward = across*cos(a)+np.cross(across, axis)*sin(a)
                r = .083-.0019*j
                thorn(s, path[j]+outward*r*.16, (outward*.71+axis*.73)*r*u(.53, 1.28),
                      r*u(.42, .61), paint('d6c77e' if j >= 11 else 'b99057')*u(.77, 1.11))
    else:
        for j in range(11):
            blade(s, np.array([.307, .006, .249]), j*2.4, .175-.011*j, .021+.014*j,
                  .024, colour*u(.86, 1.15))


def spear(s, start, vector, side, bend, width, colour):
    """A narrow, creased spear. Close both sides for the drooping dead leaf skirts."""
    ridge = unit(np.cross(vector, side))*.44*width
    a = s.point(start, colour*.65, (.5, .99))
    b = s.point(start+vector, colour*1.14, (.5, .01))
    mid = start+vector*.43+bend
    row = [s.point(mid+v, colour*w, uv) for v, w, uv in
           [(side*width, 1.05, (.91, .57)), (-ridge, .76, (.51, .57)), (-side*width, 1, (.11, .57))]]
    for j in range(3):
        s.tri('birch', a, row[j-1], row[j])
        s.tri('birch', b, row[j], row[j-1])


def joshua(s):
    u = s.u
    knot = np.array([-.112, .63, -.015])
    fork = np.array([.021, 1.02, .041])
    heel = np.array([-.104, .139, .009])
    s.tube([UP*.002, heel, [-.137, .395, .021], knot, [-.05, .86, -.02], fork],
           [.174, .149, .104, .12, .09, .077], BARK, 13)
    roots(s, heel, .38, .18, 8, collar=.072)
    for start, x, y, z, size in [(knot, -.434, .894, .127, .87), (knot, .334, .829, .255, .76),
                                 (fork, .262, 1.349, -.21, 1.12), (fork, -.202, 1.24, -.195, .93),
                                 (fork, .066, 1.149, .267, .73)]:
        crown = np.array([x, y, z])
        elbow = start*.28+crown*.72-UP*.135
        s.tube([start, elbow, crown-UP*.108, crown], [.088, .067, .055, .074], BARK, 9)
        # Weathered, shredded fans below the live spears.
        for j in range(78):
            angle = j*2.4+u(-.24, .24)
            blade_axis = radial(angle)
            level = j/78
            length = size*u(.166, .315)
            t = -.92*pi/2+level*pi
            reach = (blade_axis*cos(t)+UP*sin(t))*length
            tint = paint('ce955a' if j < 19 else '858747' if j < 32 else 'a7b869')
            spear(s, crown, reach, radial(angle+pi/2), blade_axis*length*(1-level)*.27,
                  u(.012, .023), tint*u(.69, 1.17))
    s.tube([knot, knot+radial(4)*.172, knot+radial(4)*.242+UP*.088], [.077, .061, .044],
           paint('b09979'), 9, split=.081, hollow=True)


def palm(s):
    u = s.u
    # Diamond stubs of old frond bases spiral up the curved stem.
    path = [UP*.88*t+radial(2.77)*.175*t*t for t in np.linspace(0, 1, 13)]
    s.tube(path, [.075+.036*(1-t)**3+.021*t**4 for t in np.linspace(0, 1, 13)], BARK, 13)
    for j, p in enumerate(path[1:]):
        for k in range(7):
            v = radial(k*tau/7+j*2.28)
            thorn(s, p+v*.071, v*u(.05, .083)+UP*.06, .048, paint('b88a5a')*u(.79, 1.16))
    for j in range(16):
        angle = j*2.4+u(-.16, .16)
        v, side = radial(angle), radial(angle+pi/2)
        t = j/16
        colour = paint('cfad75' if j < 3 else '97a859')*u(.83, 1.12)
        reach = v*(.841-.44*t*t)*u(.87, 1.11)+UP*(t*.91-.432)
        def spine(x):
            return path[-1]+reach*x+UP*sin(pi*x)*(.245-.141*t)
        s.tube([spine(k/7) for k in range(8)], np.linspace(.016, .002, 8), colour*1.27, 4)
        for sign in (-1, 1):
            for k in range(13):
                x = .134+.066*k+u(-.017, .017)
                width = .204*(.88+.23*sin(5*x)-.49*x*x)*u(.79, 1.1)
                ray = (side*sign+v*(.34+x*.56)+UP*u(-.51, -.18))*width
                spear(s, spine(x), ray, unit(v-side*sign*.54), UP*width*.24,
                      .024*(1-.28*x), colour*u(.87, 1.19))
    for i in range(3):
        end = path[-1]+radial(i*2.4)*.163-UP*u(.19, .28)
        s.tube([path[-1], end+UP*.13, end], [.014, .011, .006], STRAW, 4)
        for k in range(10):
            v = radial(k*2.4)*u(.02, .045)
            thorn(s, end+UP*.01*k+v, v*.18-UP*.069, .019, paint('c9873d')*u(.76, 1.21))


def ocotillo(s):
    u = s.u
    for j in range(16):
        angle = j*2.4+u(-.22, .22)
        v, side = radial(angle), radial(angle+pi/2)
        height = u(.67, 1.13)
        reach = u(.11, .43)
        path = [v*(.043+reach*t)+UP*t*height+side*u(-.03, .03) for t in np.linspace(0, 1, 9)]
        s.tube(path, np.linspace(.024, .006, 9), paint('807342')*u(.88, 1.27), 6)
        for k in range(1, 8):
            stem = path[k]
            thorn(s, stem, radial(k*2.4+j)*.063+UP*.019, .011, STRAW)
            if j % 4:
                for sign in (-1, 1):
                    spear(s, stem, side*sign*.054+UP*u(.031, .088), v, v*.008,
                          .021, paint('a3a452')*u(.76, 1.14))
        if j in (1, 7, 12):
            continue
        # Stagger the red tubular flowers along the panicle. Last year's spikes are bare.
        for k in range(16):
            stem = path[-1]+(path[-2]-path[-1])*(k/16)
            tip = radial(k*2.4+j)*(.014+k*.0023)+UP*u(.042, .081)
            thorn(s, stem, tip, .021, SCARLET*u(.78, 1.21))


def mound(s):
    """Buttressed clay fins around a weathered central chimney."""
    u = s.u
    clay = paint('be8151')
    for j in range(12):
        a = j*2.4
        v = radial(a)
        p = v*u(.149, .263) if j else np.zeros(3)
        height = u(.33, .79) if j else .99
        r = u(.093, .163) if j else .199
        lean = radial(j+2)*.132
        path = [p+UP*height*t+lean*t+v*(.112*(1-t)**3+.037*sin(11*t+j))
                for t in (0, .14, .43, .69, .79, .93, 1)]
        skin(s, path, r*np.array([1.43, 1.19, .87, .72, .43, .51, .19]), clay*u(.74, 1.16),
             12 if j == 0 else 9, angle=a, flat=.71, clay=True)
        if j:
            s.rock(p+v*.125, (.11, height*.47, .12), clay*.84, 'soil', n=7, lean=-.26)
    for j in range(6):
        a = j*2.4
        p = radial(a)*.184+UP*u(.091, .224)
        s.tube([p, p+UP*.083+radial(a)*.122, p+UP*.155+radial(a)*.201],
               [.093, .071, .052], clay*.94, 8, hollow=True, split=.026)


def relic(s):
    """Wind-pruned desert thorn. Retain a dead fork on the exposed side."""
    u = s.u
    path = [UP*.006, [-.046, .17, .013], [.111, .302, .07], [.076, .432, .044], [.24, .59, 0]]
    s.tube(path, [.119, .091, .073, .058, .03], BARK, 11, split=.04, hollow=True)
    roots(s, np.array(path[1]), .417, .19, 9, BARK*.88, collar=.054)
    for j in range(10):
        a = j*2.399
        stem = np.array(path[j%3+1])
        tip = stem+radial(a)*u(.304, .509)+UP*u(.121, .283)+radial(0)*.087
        mid = stem*.41+tip*.59-UP*u(.04, .13)
        s.tube([stem, mid, tip], [.045, .023, .008], BARK, 7)
        for k in range(4):
            base = mid+(tip-mid)*(k/4)
            ray = radial(a+(-1)**k*1.27)
            twig = base+ray*.137+UP*u(.055, .172)
            s.tube([base, twig, twig+UP*.045+radial(0)*.075], [.018, .008, .002], BARK, 4)
            thorn(s, base, ray*.082-UP*.039, .01, STRAW)
            thorn(s, twig, ray*.072+UP*.014, .009, STRAW)
            if j not in (1, 4) and k != 2:
                s.tuft(twig, u(.061, .119), .117, 5, key='leaves', tint=(201, 185, 106))


def build(s):
    u = s.u
    # A shallow apron of wind-blown grit with clustered chips, never a ring of stones.
    s.rock([0, -.012, 0], (.269, .067, .263), LIMESTONE*.76, 'soil', n=14, broken=.24)
    if s.name == 'barrel_colony':
        barrels(s)
    elif s.name == 'saguaro_fork':
        saguaro(s)
    elif s.name == 'prickly_pear':
        pear(s)
    elif s.name in ('blue_agave', 'swan_agave'):
        agave(s, s.name == 'swan_agave')
    elif s.name == 'joshua_fork':
        joshua(s)
    elif s.name == 'date_palm':
        palm(s)
    elif s.name == 'ocotillo':
        ocotillo(s)
    elif s.name == 'termite_spire':
        mound(s)
    elif s.name == 'thorn_relic':
        relic(s)
    else:
        raise ValueError(s.name)
    phase = u(0, tau)
    for j in range(2):
        if s.count()+54 > s.limit:
            break
        p = radial(phase+j*1.72)*u(.235, .326)
        for k in range(9):
            a = k*2.4
            spear(s, p, radial(a)*u(.039, .124)+UP*u(.028, .128), radial(a+pi/2),
                  UP*.03, .009, STRAW*u(.67, 1.14))
    for j in range(12):
        if s.count()+54 > s.limit:
            break
        p = radial(phase+j%3*2.38+u(-.37, .37))*u(.208, .413)
        r = u(.06, .134) if j < 3 else u(.021, .057)
        s.rock(p, (r, r*u(.52, 1.12), r*.71), LIMESTONE*u(.64, 1.04), n=7)
