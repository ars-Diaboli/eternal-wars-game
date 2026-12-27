"""Dry scrub, coastal thickets and wind-cut trees, fitted by habitat_obstacles."""
from math import cos, sin, tau

import numpy as np

from obstacle_parts import BARK, FLINT, UP, paint, radial
from scrub_parts import BLEACHED, OLIVE, STRAW, blade, grasses, palm, pod, spray, succulents
from woodland_obstacles import roots


# Foliage crop, leaf colour, accent, number of shoots, radius, height.
# The colour multiplies the foliage image. Pale salt and sage leaves use the silvery pine crop.
SHRUBS = {
    'buckthorn':        ('needles', 'b3c393', 'ed9b37', 17, .39, .58),
    'chuparosa':        ('leaves',  'a6bd92', 'd55935', 16, .36, .51),
    'creosote':         ('leaves',  'a3b36c', 'eab941', 22, .39, .47),
    'creosote_ring':    ('leaves',  'a6b67a', 'd9a849', 21, .22, .36),
    'desert_sage':      ('needles', 'bed1cf', 'bb82a8', 18, .27, .49),
    'dune_rose':        ('leaves',  'a6b380', 'eeaca7', 19, .37, .49),
    'ruby_saltbush':    ('leaves',  'bfdde1', 'c64b37', 18, .37, .43),
    'silver_sage':      ('leaves',  'bddde0', 'cfbb8c', 21, .28, .53),
    'silver_saltbush':  ('leaves',  'd6ecf5', 'e3c78c', 22, .23, .46),
    'sage_crown':       ('needles', 'd9e8d9', 'b59162', 16, .31, .54),
    'sage_fault':       ('leaves',  'd0e0e1', 'a29572', 15, .26, .45),
}


def bloom(s, p, a, r, colour):
    """Five cupped petals around the ochre centre."""
    for j in range(5):
        direction = a+j*tau/5
        edge = radial(direction+tau/4)*r*.61
        tip = p+radial(direction)*r*s.u(.8, 1.24)+UP*r*s.u(.15, .71)
        core = s.point(p, colour*.64, (.51, .12))
        ends = [s.point(tip+edge*x+abs(x)*((p-tip)*.3+UP*.11*r), colour*(1.16+.1*x), (.5+.41*x, .85))
                for x in (-1, 0, 1)]
        s.tri('birch', core, ends[1], ends[0])
        s.tri('birch', core, ends[2], ends[1])
    pod(s, p, r*.39, r*.33, STRAW, n=4)


def bush(s, pos, scale=1.):
    k, u = s.name, s.u
    key, leaves, accent, shoots, spread, height = SHRUBS[k]
    h, r = scale*height, scale*spread
    ring = k == 'creosote_ring'
    for j in range(shoots):
        a = j*2.4+u(-.46, .46)
        t = u(.33, 1.)
        run = radial(a)*t*r
        offset = radial(a+tau/4)*u(-.26, .26)*h
        foot = pos+radial(a)*(u(.203, .32) if ring else u(0., .077))
        if k == 'silver_saltbush':
            foot[0] += .72*(j/shoots-.5)
        rise = h*u(.59, 1.37)*(1.12-.31*t)
        p = foot+run+offset+UP*rise
        crotch = foot+run*.31+UP*rise*.38
        bend = crotch*.48+p*.52+offset*.17
        wood = BARK if k not in ('ruby_saltbush', 'dune_rose') else paint('99614b')
        s.tube([foot, crotch, bend, p], [.022, .016, .009, .004], wood, n=4)
        for i in range(3):
            point = (crotch, bend, .31*bend+.69*p)[i]
            angle = a+(-1 if i%2 else 1)*u(.68, 1.67)
            fork = point+radial(angle)*h*u(.13, .32)+UP*h*u(.026, .18)
            s.tube([point, fork], [.009, .003], wood, n=3)
            for stagger in (-.68, -.04, .63):
                length = h*u(.24, .46)
                run = radial(angle+stagger)*u(.43, .94)+UP*u(-.45, .74)
                spray(s, point+(fork-point)*(.53+stagger*.61), run*length, .4*length,
                      paint(leaves)*u(.64, 1.21), key)
        colour = paint(accent)*u(.88, 1.14)
        if k in ('dune_rose', 'creosote', 'creosote_ring'):
            if j%3 or k == 'dune_rose':
                bloom(s, p, a, h*(.13 if k == 'dune_rose' else .081), colour)
        elif k in ('ruby_saltbush', 'buckthorn', 'chuparosa'):
            trumpet = k == 'chuparosa'
            for i in range(3):
                direction = a+2.4*i
                berry = p+(bend-p)*i*.12+radial(direction)*.009
                pod(s, berry, h*(.19 if trumpet else .091), h*.041, colour, n=4,
                    bend=u(.035, .092) if trumpet else .014)
        elif k == 'desert_sage':
            for i in range(2):
                bloom(s, p+UP*.039*i, a+i, h*(.134-i*.069), colour)
        else:
            seeds = p+UP*h*.21+radial(a)*.045
            s.tube([p, seeds], [.006, .002], colour, n=3)
            for i in range(4):
                blade(s, p+(seeds-p)*i*.25, a+i*2.4, .037, .044, .014, .014, colour)


def sage_ledge(s):
    high = s.name == 'sage_crown'
    for j, (x, z) in enumerate([(0, -.17), (-.54, .08), (.6, .11), (.04, .35)]):
        h = [.92 if high else .57, .41, .32, .19][j]
        p = np.array([x, -.014, z])
        rock = paint('baa587') if high else FLINT
        s.rock(p, (.54, h, .41), rock, n=17, lean=-.26)
        for i in range(6):
            v = radial(i*2.4)*s.u(.23, .52)
            r = s.u(.09, .24)
            s.rock(p+v, (r, h*s.u(.17, .68), r*.86), rock*s.u(.72, 1.12), n=9, lean=-.26)
        bush(s, p+UP*h*.75-radial(0)*.086, [1.32, .84, 1., .64][j])


def lanterns(s):
    for j in range(8):
        a = 2.4*j
        p = radial(a)*s.u(.02, .22)
        stem = [p+radial(a+t)*.183*t+UP*t*s.u(.61, .83) for t in (0, .38, .67, 1)]
        s.tube(stem, [.017, .011, .008, .004], STRAW, n=5)
        for i in range(1, 4):
            side = radial(a+i*2.4)*.107
            tip = stem[i]+side+UP*.077
            s.tube([stem[i], tip], [.007, .004], STRAW, n=3)
            base = tip-UP*.158
            pod(s, base, .166, s.u(.043, .075), paint('dd9344')*s.u(.84, 1.28), n=8, husk=True)
            blade(s, stem[i-1], a+i*2.4, .21, .03, .097, .042, STRAW, fold=.53)


def holly(s):
    chalk = s.name == 'holly_chalk'
    if chalk:
        for x, h in ((-.37, .19), (-.19, .51), (.14, .29), (.38, .18)):
            s.rock([x, -.016, -.09], (.213, h, .16), paint('d6d1bc'), n=11, lean=-.46)
    for j in range(4 if chalk else 2):
        p = np.array([-.45+.28*j, 0, .139]) if chalk else radial(j*3.5)*.136
        colour = paint('94baba')
        for i in range(12):
            blade(s, p, 2.4*i, s.u(.113, .241), s.u(.031, .142), .052, .038, colour,
                  edge=paint('bfd6cb'), fold=.43, drift=.033*sin(i*3.8))
        for i in range(3):
            head = p+radial(i*2.4)*.109+UP*s.u(.197, .412)
            s.tube([p, (p+head)*.41+UP*.051, head], [.012, .009, .005], colour, n=4)
            pod(s, head, s.u(.088, .128), .032, paint('6e7ea5')*s.u(.87, 1.24), n=8, husk=True)
            for a in range(7):
                blade(s, head, a*tau/7, s.u(.049, .099), s.u(-.041, .037), .016, .012, paint('869fba'))
            for a in range(5):
                shoot = head+UP*(.036+.012*a)
                s.tube([shoot, shoot+radial(a*2.4)*.036+UP*.023], [.009, .001],
                       paint('bbc6d8'), n=3, key='birch')


def wind_tree(s):
    k, u = s.name, s.u
    # Acacia crowns rise to a shared upper plane. Coastal shoots flag downwind.
    acacia = k == 'flat_top'
    tamarisk = k == 'salt_tamarisk'
    evergreen = k in ('wind_juniper', 'gale_cedar')
    forks, colour = {
        'flat_top': (11, '9c9b64'), 'flag_scrub': (5, 'bd9365'), 'gale_cedar': (10, '989065'),
        'wind_juniper': (7, '779a77'), 'salt_tamarisk': (8, '98b89a'),
    }[k]
    key = 'needles' if evergreen else 'willow' if tamarisk else 'leaves'
    base = np.array([-.226 if acacia else -.654, 0., 0.])
    offset = np.array([.261, .71, .02]) if acacia else np.array([.39, .405, .023])
    trunk = [base+t*offset+radial(t*7)*.09*sin(t*3.14) for t in (0., .28, .51, .79, 1.)]
    s.tube(trunk, [.177, .133, .092, .081, .046], n=10)
    roots(s, trunk[1], .36, .22, 6, BARK*.88, collar=.059)
    for j in range(forks):
        a = j*2.4
        if acacia:
            tip = radial(a)*u(.51, .94)+UP*u(.84, 1.09)
        else:
            tip = np.array([u(-.02, .86), .61+.286*cos(a), sin(a)*.448])
        t = trunk[2+j%3]
        shoulder = (t+tip)*.5+UP*u(-.135, .23)+radial(a)*.122
        s.tube([t, shoulder, tip], [.047, .029, .011], BARK, n=6)
        for i in range(6 if acacia else 5):
            root = shoulder+(tip-shoulder)*i/5
            angle = a+i*2.39
            spread = radial(angle)*u(.16, .42) if acacia else np.array([u(.24, .52), u(-.14, .11), .21*sin(angle)])
            end = root+spread
            if acacia:
                end[1] = 1.07+u(-.084, .089)
            if tamarisk:
                end[1] -= .16
            knee = (root+end)*.5+UP*.085
            s.tube([root, knee, end], [.022, .013, .005], n=4)
            for lobe in range(7):
                side = radial(lobe*2.4)
                t = lobe/7
                p = root+(end-root)*t+UP*.085*(1-abs(2*t-1))
                run = side*.28+UP*u(-.018, .171) if acacia else spread*.72+side*.184
                if tamarisk:
                    run -= UP*.185
                spray(s, p, run, u(.046, .119), paint(colour)*u(.67, 1.24), key, arch=.51)
            if tamarisk:
                pod(s, end-UP*.23, .241, .027, paint('d896a6'), n=5)
    for j in range(6):
        p = base+radial(j*2.4)*u(.16, .383)
        s.rock(p, (.16, u(.052, .29), .144), FLINT*u(.62, 1.24), n=9, lean=-.31)


def thorn(s):
    k, u = s.name, s.u
    old = k == 'thorn_matriarch'
    ivory = k == 'ivory_thorn'
    bark = paint('ad9071') if ivory else paint('854f3e')
    shoots = 9 if old else 8 if ivory else 20
    for j in range(shoots):
        angle = j*2.4
        length = u(.7, 1.15) if old else u(.19, .56)
        p = radial(angle)*(.172 if old else .076)
        if k == 'hookthorn_brake':
            p[0] += (j/shoots-.5)*1.46
        run = radial(angle)*length
        h = u(.58, 1.21) if old else u(.29, .55)
        points = [p+UP*h*t+run*t**1.19+radial(angle+t*7)*.127*t for t in
                  (0, .12, .23, .34, .46, .59, .71, .86, 1.)]
        radii = (.122*(1-np.linspace(0, 1, 9))**1.44+.006)*(1.67 if old else .56)
        s.tube(points, radii, bark*u(.74, 1.17), n=8 if old else 6)
        for i in range(1, 5):
            start = points[i*2-1]
            end = start+radial(angle+i*2.4)*length*.43+UP*u(.063, .197)
            mid = (start+end)*.5+UP*.022
            s.tube([start, mid, end], [.035 if old else .018, .012, .004], bark, n=4)
            for index in range(6 if old else 4):
                t = index/(6 if old else 4)
                p = start+(end-start)*t+UP*.022*(1-abs(2*t-1))
                side = radial(angle+i*2.4+(-1 if index%2 else 1))*(.157 if old else .073)
                s.tube([p, p+side+UP*u(.04, .124)], [.019, .001], BLEACHED*u(.69, 1.13), n=3)
            if old:
                tip = end+UP*.17+radial(angle-i*2.4)*.094
                s.tube([end, tip-UP*.084, tip], [.017, .011, .003], bark, n=4)
                for n in range(3):
                    s.tube([end, end+radial(n*2.4)*.118+UP*.112], [.026, .001], BLEACHED, n=3)
    if old:
        roots(s, UP*.16, .89, .14, 11, bark, collar=.112)


def tumble(s, centre, radius, boughs):
    """Each weed branches from its broken stalk, with lighter, open hooks at the tips."""
    u = s.u
    wind = u(0, tau)
    for j in range(boughs):
        a = j*2.4
        axis = radial(wind+u(-.44, .44))
        across = np.cross(UP, axis)
        amount = u(1.86, 3.78)
        radius_j = radius*u(.53, 1.21)
        branch = []
        for t in (0, .171, .37, .58, .81, 1):
            spin = a+t*.91
            tilt = (UP*cos(spin)+across*sin(spin))*sin(t*amount)
            pt = centre+radius_j*(tilt-axis*cos(t*amount))
            branch.append(pt+radial(a)*radius*t*u(-.25, .25))
        wood = BLEACHED*u(.62, 1.14)
        s.tube(branch, [.012, .009, .008, .006, .004, .002], wood, n=3)
        for i in (2, 4):
            start = branch[i]
            fork = across*radius*u(-.7, .7)+UP*radius*u(-.51, .51)
            s.tube([start, start+fork+axis*.029], [.008, .002], wood, n=3)


def snare(s):
    k, u = s.name, s.u
    long = k in ('drift_fence', 'rootwheel')
    length = 2.45 if long else 1.
    high = k == 'rootwheel'
    path = [np.array([length*(t-.5), .077+.051*sin(7*t)+(.51*(1-t)**3 if high else .0), -.13*cos(4*t)])
            for t in (0., .19, .36, .56, .71, .87, 1.)]
    s.tube(path, np.linspace(.163 if high else .047, .019, 7), BARK*.79, n=9, hollow=True, split=.047)
    for j in range(22 if long else 6):
        p = path[j%6]
        run = radial(2.4*j)*u(.08, .37)
        reach = u(.17, .66) if long else u(.11, .36)
        hook = [p+run*t+UP*t*reach+radial(t*6)*.09*t for t in (0, .33, .71, 1.)]
        s.tube(hook, [.031, .021, .011, .002], BARK*.66, n=5)
        s.tube([hook[2], hook[2]-run*.51+UP*.08], [.016, .002], BARK, n=3)
    count = 6 if long else 3
    for j in range(count):
        r = (u(.22, .39) if long else u(.137, .21))*(.86 if j%2 else 1.09)
        centre = np.array([length*((j+.5)/count-.5), r*1.09, u(.05, .23)*(-1 if j%2 else 1)])
        tumble(s, centre, r, 30 if long else 17)


def build(s):
    k = s.name
    wide = s.spec['mask'] in ('BB', 'BBB')
    if k in ('sage_crown', 'sage_fault'):
        sage_ledge(s)
    elif k in SHRUBS:
        bush(s, np.zeros(3))
    elif k in ('sea_holly', 'holly_chalk'):
        holly(s)
    elif k == 'lantern_husks':
        lanterns(s)
    elif k in ('candle_grove', 'yucca_bells', 'striped_agave'):
        succulents(s)
    elif k == 'fan_palm':
        palm(s)
    elif k in ('dry_bunchgrass', 'grass_pedestal', 'oat_hummock', 'rye_scarp', 'straw_skirt',
               'straw_hummocks', 'plume_bank'):
        grasses(s)
    elif k in ('hookthorn_brake', 'thorn_matriarch', 'ivory_thorn'):
        thorn(s)
    elif k in ('snagged_weed', 'rootwheel', 'drift_fence', 'tumble_snare'):
        snare(s)
    elif k in ('flat_top', 'gale_cedar', 'wind_juniper', 'salt_tamarisk', 'flag_scrub'):
        wind_tree(s)
    else:
        raise ValueError(k)
    # Root collars and windblown stems may pass below the soil. Embed them near the
    # lowest pebble so the fitted origin cannot lift the surrounding stones off the ground.
    for i, (x, y, z, *colour) in enumerate(s.points):
        if y < 0:
            s.points[i] = (x, y*.056, z, *colour)
    s.rubble(19 if wide else 10, span=.53 if wide else .29, r=.059, y=.0)
