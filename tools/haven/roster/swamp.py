"""Reed marshes and the two hooded serpents of Dragon Utopia."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT, LINEN, METAL,
                  PALE, SHADOW, SIDES, TEAM, WOOD, X, Y, Z, Skin, blend, unit, v)

MOSS, JADE, SEA, REED = '647537', '28695c', '8bd4a8', 'b99f55'
BLOOD, INK, RUST = '802437', '16191e', 'bd5629'


def winding(m, joint, path, paint, belly, n=10):
    """Round coils. Transport the lateral axis so tight bends keep their belly stripe."""
    lateral = Z
    for i, (p, radius, *bind) in enumerate(path):
        tangent = unit(path[min(i+1, len(path)-1)][0] - path[max(i-1, 0)][0])
        lateral = unit(lateral - tangent*np.dot(tangent, lateral))
        under = np.cross(tangent, lateral)
        first = len(m.xyz)
        for j in range(n):
            a = tau*j/n
            q = p+radius*(cos(a)*lateral+sin(a)*under)
            m.point(bind[0] if bind else joint, q, belly if sin(a) > .56 else paint, CLOTH)
        if i:
            m.join(first-n, n)
        if i in (0, len(path)-1):
            for j in range(1, n-1):
                a, b = first+j, first+j+1
                m.tris.append((first, a, b) if i else (first, b, a))


def clawed(m, joint, p, paint, span=1, web=False):
    m.oval(joint, paint, p+.03*X, (.101*span, .055, .074*span), 7)
    for i in (-1, 0, 1):
        toe = p+span*v(.14-.027*abs(i), -.015, .068*i)
        m.tube(joint, paint, p+.02*X, toe, .034*span, .025*span, 5)
        if web:
            m.oval(joint, paint, toe, (.038, .031, .031), 5)
        else:
            m.spike(joint, LINEN, toe, toe+v(.054, -.027, .019*i), .024)


def legs(m, paint, ranks, height=.42, width=.145, bulk=.111):
    for s in SIDES:
        for i, x in enumerate(ranks):
            front = i == 0 and len(ranks) > 1
            hip = v(x, height, s*width)
            knee = hip+v(.08 if front else -.091, .201-height, .067*s)
            foot = knee+v(.058*s-.033 if front else .044-.043*s, -.156, .04*s)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s, str(i))
            shin = m.bone('Hock', leg, knee, s if front else -s, str(i))
            m.loft(leg, paint, [(knee, bulk*.53, bulk*.52), ((hip+knee)/2, bulk, bulk*.82),
                               (hip, bulk*1.22, bulk), (hip+.086*Y, bulk*.57, bulk*.61)], 9)
            m.oval(shin, paint, knee, (.07, .083, .071))
            m.tube(shin, paint, knee, foot, .071, .044, 7)
            clawed(m, shin, foot, paint, .9)


def torso(m, paint, size, y=.48, finish=CLOTH):
    length, height, width = size
    m.loft(0, paint, [(v(x*length, y+rise), ry*height, rz*width)
                      for x, rise, ry, rz in ((-1, .02, .44, .44), (-.77, .01, .84, .89),
                              (-.38, 0, .92, .99), (.05, 0, .94, .94), (.47, .031, 1.12, 1.04),
                              (.77, .043, 1, .92), (1, .039, .58, .69))], 14, finish, X, Y)


def tail(m, paint, belly, base, whip=False):
    joint = m.bone('Tail', 0, base)
    p = base+v(-.43, -.235, .09)
    path = [(base, .127), (base+v(-.207, -.124, .041), .092), (p, .058)]
    if whip:
        end = p+v(.051, .171, -.392)
        path += [(p+v(-.192, -.04, -.11), .043), (p+v(-.227, .012, -.308), .036),
                 (p+v(-.111, .078, -.406), .029), (end, .023)]
        m.vane(joint, end-.03*X, end+v(.189, .119), .055, Z, paint, belly)
        if m.name == 'wyvern-monarch':
            m.spike(joint, 'c1ff57', end+v(.155, .091), end+v(.165, .01), .017, LIGHT)
    else:
        path += [(p+v(-.136, -.031, .077), .032), (p+v(-.21, .018, .205), .008)]
    winding(m, joint, path, paint, belly, 8)


def reptile(m, parent, p, k, paint, throat, iris, crest, s=0, label=''):
    """A cheek hinge behind paired venom fangs. The crest follows the skull."""
    def at(x, y, z=0):
        return p+k*v(x, y, z)

    h = m.bone('Skull', parent, p, s, label)
    jaw = m.bone('Jaw', h, at(.023, -.034), s, label)
    m.loft(h, paint, [(at(-.079, .02), .073*k, .101*k), (at(.021, .031), .119*k, .153*k),
                      (at(.102, .03), .092*k, .132*k), (at(.18, .016), .05*k, .095*k),
                      (at(.255, .018), .051*k, .081*k), (at(.29, 0), .024*k, .062*k)],
           9, CLOTH, X, Y)
    m.loft(jaw, throat, [(at(-.026, -.047), .071*k, .113*k), (at(.116, -.086), .039*k, .119*k),
                         (at(.257, -.102), .023*k, .071*k)], 7, CLOTH, X, Y)
    m.tube(jaw, BLOOD, at(.045, -.035), at(.223, -.077), .046*k, .018*k)
    for side in SIDES:
        eye = at(.11, .069, .117*side)
        m.oval(h, iris, eye, (.04*k, .04*k, .022*k), 6, LIGHT)
        m.oval(h, INK, eye+k*v(.012, 0, .015*side), (.008*k, .032*k, .011*k), 5)
        m.tube(h, paint, at(.15, .081, .101*side), at(-.04, .135, .117*side), .018*k, .044*k)
        m.oval(h, SHADOW, at(.244, .048, .057*side), (.018*k, .011*k, .014*k), 5)
        for i in range(3):
            q = at(.232-i*.055, -.015, side*(.073+.014*i))
            m.spike(h, IVORY, q, q+k*v(-.023, -.134 if i == 0 else -.067), .023*k, CLOTH)
        if crest:
            for i in range(4):
                q = at(.015, .102-.043*i, .095*side)
                m.vane(h, q, q+k*v(-.214+.019*i, .177-.064*i, .067*side),
                       .045*k, side*Z, paint, crest, TEAM if i == 2 else CLOTH)
    return h


def hood(m, neck, p, k, paint, lining, royal=False):
    spread = {s: m.bone('Plume', neck, p+k*v(-.102, -.365, .07*s), s) for s in SIDES}
    start = len(m.xyz)
    m.loft(neck, paint, [(p+k*v(-.129, y), .085*k, z*k, colour)
                         for y, z, colour in ((-.493, .129, paint), (-.263, .323, paint),
                                  (.006, .415, lining), (.133, .324, paint), (.206, .135, lining))], 14)
    for i in range(start, len(m.xyz)):
        dz = m.xyz[i][2]-p[2]
        t = min(1, abs(dz)/(.29*k))
        m.bones[i] = (neck, spread[1 if dz > 0 else -1], 0, 0)
        m.weights[i] = (1-t, t, 0, 0)
    for s in SIDES:
        flap = spread[s]
        for i in range(7):
            a = p+k*v(-.083, -.413+.056*i, .063*s)
            b = p+k*v(-.089, -.211+.062*i, (.337+.052*sin(.66*i))*s)
            m.vane(flap, a, b, .053*k, X, lining, paint, METAL, .41)
            m.vane(flap, a-.111*k*X, b-.025*k*X, .053*k, -X, paint, lining, METAL, .65)
        mark = p+k*v(-.035, -.015, .256*s)
        m.tube(flap, INK, mark-.024*k*X, mark, .075*k, .069*k, 9)
        m.tube(flap, SEA, mark, mark+.023*k*X, .046*k, .029*k, 7, TEAM)
        if royal:
            for i in range(3):
                a = p+k*v(-.126, .141-.045*i, s*(.141+.077*i))
                m.spike(flap, GOLD, a, a+k*v(-.091, .211-.021*i, s*.104), .054*k)


def haspid(name):
    m = Skin(name, 2.45)
    royal = name == 'royal-haspid'
    paint, lining = ('186160', GOLD) if royal else ('485345', 'c18947')
    # A resting coil carries the weight. Its taper and rearing chest move independently.
    path = []
    for i in range(29):
        a = -.36 + 1.46*tau*i/28
        radius = .148 if i <= 20 else .148-.016*(i-20)
        q = v(-.093+.426*cos(a), .17+.023*sin(2*a)+.016*max(0, i-15), .314*sin(a))
        if i == 13:
            curl = m.bone('Tail', 0, q)
        if i == 23:
            tip = m.bone('Train', curl, q)
        path.append((q, radius, 0 if i < 13 else curl if i < 23 else tip))
    winding(m, 0, path, paint, lining, 14)
    hinge, p = v(.218, .33), v(.225, 1.065)
    spine = m.bone('Spine', 0, hinge)
    neck = m.bone('Neck', spine, v(.032, .655))
    winding(m, neck, [(path[0][0], .148, 0), (v(.285, .325), .171, blend(0, spine, .37)),
                      (v(.139, .477), .143, spine), (v(.032, .655), .135, blend(spine, neck, .57)),
                      (v(.048, .836), .15), (v(.113, .99), .152), (p, .132)], paint, lining, 14)
    hood(m, neck, p, 1.11 if royal else 1, lining, EDGE if royal else 'ddd6a2', royal)
    h = reptile(m, neck, p, 1.22, paint, lining, 'ffb423', None)
    tongue = m.bone('Pennon', h, p+v(.182, -.07))
    m.tube(tongue, BLOOD, p+v(.182, -.07), p+v(.387, -.117), .017, .011)
    for s in SIDES:
        m.spike(tongue, RUST, p+v(.387, -.117), p+v(.477, -.15, s*.052), .013)
    for i, (q, r, bind) in enumerate(path[:-4]):
        d = unit(v(q[0]+.093, 0, q[2]))
        for j in (-1, 0, 1):
            normal = unit(Y+j*d)
            b = q+r*normal
            m.vane(bind, b-.088*np.cross(Y, d), b+.104*np.cross(Y, d),
                   .069, normal, paint, lining if i % 4 == 0 else JADE, METAL, .24)
            if royal and i % 2 == 0 and not j:
                m.oval(bind, '47f0de', b+.022*Y, (.034, .032, .034), 6, METAL)
    if royal:
        m.vane(h, p+.081*Y, p+v(.058, .301), .06, X, BRONZE, GOLD, METAL)
        m.oval(h, '49edcf', p+v(.075, .182), (.038, .05, .037), 7, LIGHT)
    return m


def basilisk(name):
    m = Skin(name, 2.12)
    greater = name == 'greater-basilisk'
    paint, belly = ('145e60', SEA) if greater else ('576c57', 'c6cf8e')
    torso(m, paint, (.468, .226, .211), .356)
    legs(m, paint, (.28, -.006, -.295), .353, .16, .099)
    tail(m, paint, belly, v(-.387, .364))
    p = v(.469, .862 if greater else .805)
    neck = m.bone('Neck', 0, v(.269, .417))
    winding(m, neck, [(v(.213, .352), .167, 0), (v(.351, .54), .153),
                      (v(.364, .701), .135), (p, .133)], paint, belly)
    reptile(m, neck, p, 1.12, paint, belly, 'd7ff32' if greater else '74ff99', None if greater else belly)
    if greater:
        hood(m, neck, p, .872, paint, belly)
    for i in range(9):
        a = v(.291-.083*i, .572-.015*i)
        if not greater:
            m.vane(0, a-.047*Y, a+v(-.085, .17-.011*i), .053, Z, MOSS, LINEN)
        for s in SIDES:
            q = a+v(0, -.063, s*.132)
            m.oval(0, '91928c' if greater and i%3 == 1 else belly, q, (.081, .049, .064), 6)
    return m


def hydra(name):
    m = Skin(name, 3.25)
    chaos = name == 'chaos-hydra'
    paint, belly = ('20362c', 'af2947') if chaos else ('225438', '43d4bf')
    torso(m, paint, (.398, .198, .261), .357)
    legs(m, paint, (.216, -.269), .345, .182)
    tail(m, paint, belly, v(-.318, .365))
    for i in range(-2, 3, 1 if chaos else 2):
        s = int(np.sign(i))
        spread = abs(i)
        root = v(.074-.055*spread, .402, i*.076)
        p = v(.381-.057*spread, 1.173-.184*spread, i*(.262 if chaos else .187))
        neck = m.bone('Neck', 0, root, s, str(spread))
        bend = p+v(-.142, -.219, -.041*i)
        winding(m, neck, [(root, .112, 0), (root+v(.013, .174, .072*i), .103, blend(0, neck, .68)),
                          (bend, .087), (p+v(-.109, -.054), .083), (p, .076)], paint, belly, 8)
        k = (.84 if chaos else .971)-.048*spread
        h = reptile(m, neck, p, k, paint, belly, 'ecfc54', belly, s, str(spread))
        if chaos:
            m.spike(h, 'a4d652', p+k*v(.222, -.093, .074), p+k*v(.236, -.219, .074), .014, LIGHT)
        for j in range(3):
            a = bend+v(-.053, j*.052)
            m.spike(neck, belly, a, a+v(-.124, .064), .037)
    for i in range(6):
        for s in SIDES:
            p = v(.028-.075*i, .528-.007*i, s*.116)
            m.vane(0, p+.03*X, p+v(-.154, .083, .041*s), .084, Y, paint, LINEN if chaos else belly)
    return m


def wyvern(name):
    m = Skin(name, 2.64)
    king = name == 'wyvern-monarch'
    paint, lining = ('10585a', '79c8a9') if king else ('5d7237', 'c5b863')
    torso(m, paint, (.338, .149, .15), .479)
    legs(m, paint, (-.193,), .426, .105)
    tail(m, paint, lining, v(-.263, .486), True)
    p = v(.519, .795)
    neck = m.bone('Neck', 0, v(.226, .534))
    winding(m, neck, [(v(.166, .481), .135, 0), (v(.324, .53), .092),
                      (v(.356, .653), .073), (v(.31, .783), .068), (v(.39, .87), .081),
                      (p, .081)], paint, lining)
    h = reptile(m, neck, p, .863, paint, lining, 'f8bf37', lining)
    if king:
        for i in range(-2, 3):
            a = p+v(.025, .078, i*.052)
            m.spike(h, EDGE, a, a+v(-.08, .226-.022*abs(i), .047*i), .041)
    for i in range(5):
        a = v(.249+.025*cos(i), .82-.051*i)
        m.spike(neck, lining, a, a+v(-.121, .061), .023)
    for s in SIDES:
        root = v(.165, .512, .107*s)
        elbow = v(-.041, .399, .283*s)
        wrist = v(.316, .057, .383*s)
        wing = m.bone('Shoulder', 0, root, s)
        fan = m.bone('Wrist', wing, wrist, s)
        m.tube(wing, paint, root, elbow, .096, .055, 9)
        m.oval(wing, paint, elbow, (.071, .108, .074))
        m.tube(wing, paint, elbow, wrist, .065, .049, 9)
        clawed(m, fan, wrist, paint)
        # Scallops between five raised metacarpals. Bow each panel between its stiff ribs.
        tips = [v(x, y, z*s) for x,y,z in ((.167, 1.283, .56), (-.199, 1.431, .682),
                 (-.58, 1.254, .71), (-.794, .962, .677), (-.763, .653, .53), (-.324, .45, .197))]
        for i, tip in enumerate(tips):
            knuckle = .42*wrist+.58*tip+v(.049, .053, s*.035)
            m.tube(fan, paint, wrist, knuckle, .045 if i == 0 else .024, .022, 7)
            m.tube(fan, lining, knuckle, tip, .023, .008, 7)
            m.spike(fan, IVORY, tip-.034*Y, tip+v(-.042, .066), .021)
            if not i:
                continue
            start = len(m.xyz)
            for j in range(7):
                t = j/6
                edge = (1-t)*tips[i-1]+t*tip
                for a in range(6):
                    r = (.063+.183*a)*(1-.158*sin(t*tau/2))
                    q = wrist+r*(edge-wrist)+sin(tau*r/2)*v(.049, .053, s*(.035-.043*sin(t*tau/2)))
                    m.point(fan, q, lining if a in (2, 5) else ('327472' if king else '948844'), CLOTH)
                    if a and j:
                        b = start+j*6+a
                        for tri in ((b-7, b-6, b), (b, b-1, b-7)):
                            m.tris.append(tri if s > 0 else tri[::-1])
    return m


def insect(name):
    m = Skin(name, 1.33)
    fly = name == 'serpent-fly'
    paint, trim = ('94602d', 'eab843') if fly else ('437929', 'adcf4b')
    spine = m.bone('Spine', 0, v(0, .56))
    m.loft(spine, paint, [(v(-.118, .424), .098, .093), (v(-.023, .635), .13, .159, trim),
                          (v(.074, .818), .068, .081), (v(.136, .991), .094, .095, trim)], 10)
    if fly:
        coil = m.bone('Tail', 0, v(-.114, .487))
        path = [(v(-.076, .535), .106, 0), (v(-.261, .383), .099),
                (v(-.262, .216), .089), (v(-.056, .116, .03), .078),
                (v(.204, .066, .091), .063), (v(.31, .153, .132), .044),
                (v(.302, .259, .131), .024)]
        winding(m, coil, path, paint, 'edcb79', 12)
        for i in range(1, len(path)-1):
            p, r = path[i]
            d = unit(path[i+1][0]-path[i-1][0])
            for j in range(-1, 2):
                for s in SIDES:
                    q = p+r*(.951*s*Z+.51*j*d)
                    m.vane(coil, q-.45*r*d, q+.54*r*d, r*.367, s*Z, paint, trim, METAL, .21)
        m.spike(coil, SHADOW, v(.302, .253, .131), v(.185, .381, .135), .042)
    else:
        abdomen = m.bone('Tail', 0, v(-.115, .495))
        m.loft(abdomen, paint, [(v(-.623, .694), .012, .012), (v(-.479, .529), .114, .12),
                    (v(-.261, .473), .119, .132), (v(-.072, .496), .084, .089, trim)], 10, CLOTH, X, Y)
        for i in range(5):
            a = v(-.11-.083*i, .486+.026*i)
            m.tube(abdomen, trim, a, a-.022*X, .108, .121, 9)
        for s in SIDES:
            for i in range(5):
                a = v(-.11, .562+.013*i, .023*s*i)
                b = v(-.629+.025*i, .695-.019*i, .032*s*i)
                m.vane(abdomen, a, b, .053, Y+s*Z, paint, trim, METAL, .6)
    h = m.bone('Skull', spine, v(.12, .954))
    m.loft(h, trim, [(v(.244, .913), .065, .064), (v(.189, 1.034), .142, .188),
                     (v(.122, 1.119), .082, .132, paint)], 8)
    jaw = m.bone('Jaw', h, v(.207, .96))
    for s in SIDES:
        z = s*Z
        eye = v(.237, 1.062)+.14*z
        m.oval(h, '303a29', eye, (.089, .136, .074), 9, METAL)
        m.oval(h, 'd4f67f', eye+.067*X, (.025, .065, .049), 7, LIGHT)
        for j in range(4):
            q = eye+.061*z+v(.029*sin(j), .033*j-.055)
            m.oval(h, 'bbc460', q, (.018, .02, .014), 5, METAL)
        for j in range(3):
            a = v(-.042+.044*j, .614+.079*j)+(.116-.015*j)*z
            m.vane(spine, a+.056*X, a+v(-.129, .105), .078, z, trim, paint, METAL, .27)
        m.spike(jaw, SHADOW, v(.251, .953)+.054*z, v(.349, .874)-.011*z, .044)
        a = v(.161, 1.101)+.044*z
        m.tube(h, paint, a, a+v(-.087, .189)+.085*z, .016, .009)
        m.spike(h, trim, a+v(-.087, .189)+.085*z, a+v(.072, .275)+.168*z, .014)
        root = v(.097, .829)+.069*z
        bend = v(.118, .518)+.232*z
        hinge = v(.434, .937)+.261*z
        tip = v(.582, .546)+.266*z
        limb = m.bone('UpperArm', spine, root, s)
        blade = m.bone('Sword', limb, hinge, s)
        m.tube(limb, paint, root, bend, .062, .043)
        m.vane(limb, bend-.043*Y, hinge+.035*Y, .091, z, paint, trim, METAL)
        m.tube(limb, paint, bend, hinge, .044, .034)
        m.oval(limb, trim, hinge, (.052, .08, .052), 7, TEAM)
        m.vane(blade, hinge+.047*Y, tip, .069, z, trim, IVORY, METAL, .34)
        for i in range(5):
            a = hinge+(.22+i*.124)*(tip-hinge)
            m.spike(blade, IVORY, a, a+v(-.095+.01*i, -.061), .021)
        for i in range(2):
            a = v(-.024-.12*i, .613-.131*i)+.092*z
            if fly:
                b = v(-.345-.37*i, 1.253-.454*i)+(.961-.235*i)*z
                wing = m.bone('Wing', spine, a, s, str(i))
                m.vane(wing, a, b, .131, z+Y, 'db993a', 'f7edb6', METAL, .33)
                m.tube(wing, paint, a, b, .019, .008, 6)
                for j in range(3):
                    q = a+(.24+.183*j)*(b-a)
                    edge = unit(np.cross(z+Y, b-a))
                    for side in SIDES:
                        m.tube(wing, BRONZE, q, q+.099*side*edge+.09*(b-a), .009, .004, 4)
            else:
                b = v(.173-.612*i, .631-.074*i)+.294*z
                c = v(.268-.791*i, .027)+.367*z
                leg = m.bone('Thigh', 0, a, s if i else -s, str(i))
                lower = m.bone('Shin', leg, b, s if i else -s, str(i))
                m.tube(leg, paint, a, b, .044, .057)
                m.oval(leg, trim, b, (.063, .081, .058))
                m.tube(lower, paint, b, c, .039, .023)
                m.spike(lower, trim, c, c+.136*X, .03)
                for j in range(4):
                    q = b+(.18+j*.175)*(c-b)
                    m.spike(lower, trim, q, q+v(-.058, .042), .015)
    return m


def owlbear(name):
    m = Skin(name, 2.15)
    elder = name == 'elder-owlbear'
    coat, disc, edge = ('3b2425', '744529', 'ff9d38') if elder else ('804528', 'efe3bd', BOOT)
    torso(m, coat, (.408, .264, .269), .503, FUR)
    neck = m.bone('Bite', 0, v(.188, .594))
    m.oval(neck, coat, v(.252, .684), (.286, .382, .273), 11, FUR)
    h = m.bone('Skull', neck, v(.328, .801))
    jaw = m.bone('Jaw', h, v(.498, .766))
    m.oval(h, coat, v(.382, .827), (.233, .35, .304), 13, FUR)
    m.loft(h, GOLD, [(v(.524, .825), .062, .073), (v(.669, .788), .054, .05),
                     (v(.697, .704), .011, .012, BOOT)], 7, METAL, X-Y, Z)
    m.spike(jaw, BRONZE, v(.489, .728), v(.649, .674), .069)
    for s in SIDES:
        z = s*Z
        eye = v(.587, .852)+.119*z
        m.oval(h, edge, eye-.088*X, (.107, .271, .171), 11, FUR)
        m.oval(h, disc, eye-.061*X, (.095, .239, .149), 11, FUR)
        for j, colour in enumerate((INK, 'ffe83e' if elder else 'ff8a17', INK)):
            r = .09-j*.026
            m.oval(h, colour, eye+(.023+.027*j)*X, (.045, r*1.24, r), 9, LIGHT if j==1 else CLOTH)
        m.vane(h, eye+v(.093, .004)-.093*z, eye+v(-.125, .198)+.18*z, .063, X, INK, BOOT, FUR)
        for i in range(4):
            a = v(.382-.029*i, .939)+.171*z
            m.vane(h, a, a+v(-.146, .293-i*.03)+.142*z, .061, z, coat, edge, FUR)
        for i in range(6):
            a = v(.447-.035*i, .691)+(.03+.043*i)*z
            m.vane(neck, a, a+v(.051, -.238+.014*i)+.052*z, .083, X+z, RUST, IVORY if elder else LINEN, FUR)
        for i in range(7):
            for j in range(4):
                a = v(.258-i*.074, .798-.074*j-.013*i)+(.085+.056*j)*z
                m.vane(0, a, a+v(-.184, .128-.067*j)+.058*z, .084, Y+z, RUST, coat, FUR, .58)
        for front in (False, True):
            root = v(.197 if front else -.245, .526)+.183*z
            lifted = front and s > 0
            bend = root+v(.142 if lifted else -.079, -.219)+.066*z
            foot = v(.545, .339, .346) if lifted else bend+v(.096, -.241)
            limb = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
            leg = m.bone('Hock', limb, bend, s if front else -s, 'fore' if front else 'rear')
            fur = IVORY if elder and front else coat
            m.tube(limb, coat, root, bend, .172, .114, 9, FUR)
            m.oval(limb, coat, root, (.167, .22, .152), 9, FUR)
            m.tube(leg, fur, bend+.043*Y, foot, .132, .076, 9, FUR)
            m.oval(leg, fur, foot, (.143, .081, .128), 9, FUR)
            for j in range(5):
                a = bend+.109*z+.034*(j-2)*X
                m.vane(leg, a+.071*Y, a-.128*Y, .041, z, coat, fur, FUR)
            if front:
                m.tube(leg, RUST, bend, bend+.178*(foot-bend), .136, .134, 9, TEAM)
            for j in range(4):
                a = foot+.076*X+.061*(j-1.5)*Z
                b = a+(.098 if elder else .064)*X
                m.tube(leg, SHADOW, a, b, .036, .028)
                m.spike(leg, INK, b, b+v(.031, -.063), .029)
    return m


def gorgon(name):
    m = Skin(name, 2.43)
    mighty = name == 'mighty-gorgon'
    coat, plate, rump = ('16292b', '26716d', '782736') if mighty else ('373727', '75703e', '665537')
    torso(m, coat, (.465, .28, .263), .54)
    # Fit the scutes along the shoulder hump and smaller hip radius.
    for i in range(8):
        x = -.376+i*.102
        shade = plate if i >= 4 else ('574147' if mighty and i == 3 else rump)
        for j in range(-5, 6):
            a = .386*j
            d = cos(a)*Y + sin(a)*Z
            q = v(x, .552+.026*cos(i*.98+1)) + (.266-.027*(i in (0, 7)))*d
            if mighty:
                m.vane(0, q+.089*X, q-.151*X+.078*d, .097, d, shade, shade, METAL, .34)
            else:
                m.oval(0, shade, q, (.075, .082, .084), 6, METAL)
    base = v(-.431, .581)
    tailbone = m.bone('Tail', 0, base)
    tuft = v(-.632, .224)
    winding(m, tailbone, [(base, .044), (v(-.562, .489), .04), (tuft, .026)], rump, coat, 7)
    for i in range(-2,3):
        m.vane(tailbone, tuft+.043*Y, tuft+v(-.089+i*.028, -.173, .022*i), .043, Z, rump, INK, FUR)
    neck = m.bone('Ram', 0, v(.24, .634))
    m.loft(neck, plate, [(v(.131, .611), .247, .186), (v(.298, .714), .271, .23),
                         (v(.447, .768), .216, .188)], 12, METAL, X, Y)
    h = m.bone('Skull', neck, v(.466, .741))
    m.loft(h, plate, [(v(.398, .831), .134, .149), (v(.519, .817), .191, .201),
                      (v(.642, .717), .162, .162), (v(.735, .601), .126, .136)],
           11, METAL, X-Y, Z)
    m.oval(h, DARK, v(.737, .601), (.126, .119, .163), 10)
    jaw = m.bone('Jaw', h, v(.564, .574))
    m.oval(jaw, coat, v(.672, .529), (.13, .065, .127), 8)
    for s in SIDES:
        z = s*Z
        m.oval(h, SHADOW, v(.832, .626)+.08*z, (.035, .043, .033), 7)
        m.oval(h, 'ff9335', v(.622, .795)+.171*z, (.044, .034, .021), 7, LIGHT)
        m.vane(h, v(.698, .785)+.106*z, v(.434, .911)+.219*z, .052, z, coat, plate, METAL)
        m.vane(h, v(.445, .796)+.14*z, v(.331, .715)+.347*z, .078, z, plate, coat)
        horn = v(.492, .896)+.13*z
        winding(m, h, [(horn, .083), (horn+v(.013, .038)+.132*z, .086),
                      (horn+v(.084, .092)+.261*z, .061), (horn+v(.166, .213)+.296*z, .032),
                      (horn+v(.208, .343)+.247*z, .005)], LINEN, IVORY)
        m.tube(h, BRONZE, horn+.077*z, horn+.117*z, .099, .095, 9, TEAM)
        for front in (False, True):
            root = v(.275 if front else -.282, .559)+.168*z
            knee = root+v(.029 if front else -.086, -.306)+.023*z
            ankle = knee+v((.028 if front else .072)+.057*s, -.156)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
            shin = m.bone('Hock', leg, knee, s if front else -s, 'fore' if front else 'rear')
            colour = plate if front else rump
            m.tube(leg, colour, root, knee, .137, .074, 9)
            m.tube(shin, colour, knee+.053*Y, ankle, .082, .054, 9)
            for i in range(3):
                a = root-(.027+.083*i)*Y
                m.tube(leg, coat, a, a-.026*Y, .149-.016*i, .147-.016*i, 9, METAL)
            for j in SIDES:
                p = ankle+.036*j*Z
                m.loft(shin, INK, [(p+v(.035, -.097), .09, .04), (p+v(.027, -.043), .085, .039),
                                   (p, .06, .029, DARK)], 7)
    return m


def kappa(name):
    m = Skin(name, 1.15)
    elder = name == 'kappa-shaman'
    paint, shell = ('3d603c', '344d31') if elder else ('898140', '664a2f')
    spine = m.bone('Spine', 0, v(0, .385))
    m.oval(spine, paint, v(.007, .531), (.277, .414, .259), 11)
    m.oval(spine, LINEN, v(.148, .553), (.191, .361, .207), 9)
    # Ridged carapace with a thick rolled rim and overlapping scutes.
    base = v(-.163, .578)
    k = 1 if elder else .728
    m.loft(spine, shell, [(base+k*v(x, y), ry*k, rz*k, col)
            for x, y, ry, rz, col in ((-.313, 0, .109, .11, MOSS), (-.215, .021, .329, .26, shell),
                    (-.048, 0, .419, .339, shell), (0, 0, .422, .356, REED), (.07, 0, .354, .306, shell))],
           12, CLOTH, X, Y)
    for i in range(10):
        a = i*tau/10
        p = base+k*v(-.195, .23*cos(a), .196*sin(a))
        m.oval(spine, MOSS if i%2 else shell, p, k*v(.104, .142, .116), 6)
        if elder:
            m.vane(spine, p, p+v(-.124, -.163-.05*sin(i)), .047, -X+Z, MOSS, 'a3a944', FUR)
    neck = m.bone('Gaze' if elder else 'Neck', spine, v(.139, .699))
    h = m.bone('Skull', neck, v(.225, .835))
    m.tube(neck, LINEN, v(.126, .572), v(.229, .882), .162, .134, 9)
    m.oval(h, paint, v(.263, .897), (.227, .202, .241), 10)
    jaw = m.bone('Jaw', h, v(.246, .838))
    m.oval(jaw, 'd4c582', v(.326, .783), (.183, .062, .192), 9)
    m.oval(h, SHADOW, v(.357, .823), (.158, .032, .194), 9)
    if elder:
        m.loft(h, REED, [(v(.384, .898), .091, .164), (v(.516, .874), .064, .093),
                         (v(.56, .813), .013, .026, BOOT)], 8, CLOTH, X-Y, Z)
        m.bone('Grip', h, v(.552, .787), label='muzzle')
        m.oval(jaw, SEA, v(.45, .806), (.076, .023, .079), 7, LIGHT)
    else:
        m.oval(h, paint, v(.361, .867), (.149, .045, .211), 9)
    for s in SIDES:
        z = s*Z
        eye = v(.346, .988)+.169*z
        m.oval(h, paint, eye-.032*X, (.106, .131, .093), 8)
        m.oval(h, GOLD, eye+.028*X, (.078, .094, .073), 9, METAL)
        m.oval(h, INK, eye+.087*X+.019*z, (.028, .059, .037), 6)
        for j in range(4):
            q = eye+v(-.065*j, -.109+.023*sin(j))+.046*z
            m.oval(h, SEA if elder else shell, q, (.034, .027, .036), 5, LIGHT if elder else CLOTH)
        hip = v(-.067, .383)+.137*z
        knee = v(.142, .342)+.263*z
        heel = v(-.196, .103)+.276*z
        leg = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', leg, knee, s)
        m.tube(leg, paint, hip, knee, .147, .124, 9)
        m.oval(leg, paint, knee, (.152, .158, .127), 9)
        m.tube(shin, paint, knee, heel, .104, .071, 8)
        m.tube(shin, paint, heel, heel+v(.131, -.054), .069, .058)
        clawed(m, shin, heel+v(.131, -.054), paint, 1.29, not elder)
        root = v(.076, .619)+.211*z
        elbow = v(.027, .385)+.376*z
        foot = v(.329, .062)+.351*z
        limb = m.bone('Foreleg', spine, root, s)
        hand = m.bone('Hock', limb, elbow, s)
        m.tube(limb, paint, root, elbow, .103, .074, 8)
        m.oval(limb, paint, elbow, (.086, .097, .08))
        m.tube(hand, paint, elbow, foot, .082, .051, 8)
        m.tube(hand, SEA, elbow, elbow+.24*(foot-elbow), .088, .081, 7, TEAM)
        clawed(m, hand, foot, paint, 1, not elder)
    return m


def javelin(m, joint, base, end, barbed):
    axis = unit(end-base)
    m.tube(joint, WOOD, base, end, .016, .014, 6)
    m.tube(joint, BELT, end-.092*axis, end, .023, .019, 6)
    m.vane(joint, end-.029*axis, end+.169*axis, .038, Z, LINEN, IVORY, METAL)
    if barbed:
        for i in SIDES:
            m.spike(joint, IVORY, end+.061*axis, end-.036*axis+.059*i*np.cross(Z, axis), .019)
    return end+.169*axis


def shell_shield(m, arm, fist):
    p = fist+v(.072, .023, .068)
    axis = unit(X+Z)
    m.loft(arm, LINEN, [(p-.076*axis, .136, .111), (p, .274, .213, 'bb664b'),
                         (p+.029*axis, .282, .215, IVORY), (p+.106*axis, .167, .118),
                         (p+.126*axis, .064, .048, REED)], 16, CLOTH, axis, Y, .09)
    for i in range(-4, 5):
        d = unit(X-Z)
        a = p-.207*Y+.047*axis
        q = p+axis*.128+.026*i*d
        b = p+.03*axis+(.258-.009*i*i)*Y+.043*i*d
        m.tube(arm, IVORY, a, q, .012, .018, 5)
        m.tube(arm, IVORY, q, b, .018, .013, 5)


def staff(m, arm, hand, doctor):
    joint = m.bone('Relic', arm, hand)
    fork = hand+v(.115, .439 if doctor else .321)
    head = fork+v(.044, .111)
    m.loft(joint, WOOD, [(v(.166, .044, hand[2]), .019, .022), (hand-.21*Y, .032, .027),
                       (hand, .022, .027), (fork-.066*Y, .028, .03), (fork, .046, .044)], 7)
    for side in SIDES:
        bend = head+v(.104*side, -.029)
        m.tube(joint, BELT, fork, bend, .037, .025)
        m.spike(joint, WOOD, bend, bend+v(-.049*side, .169), .033)
        pendant = bend-.158*Y
        m.tube(joint, BOOT, bend, pendant, .009, n=4)
        m.oval(joint, RUST if doctor else LINEN, pendant, (.037, .061, .031), 6)
        m.spike(joint, IVORY, pendant, pendant-.094*Y, .024)
    m.oval(joint, IVORY, head, (.113, .132, .075), 9)
    for j in range(12):
        a = j*.677
        q = head+v((.088-.006*j)*cos(a), (.088-.006*j)*sin(a), -.067)
        if j:
            m.tube(joint, BRONZE, prev, q, .011, n=4)
        prev = q
    m.bone('Grip', joint, head+.097*X, label='muzzle')


def cowl(m, spine, doctor):
    h = m.bone('Skull', spine, v(.083, .916))
    m.loft(h, '48472b', [(v(.016, .817), .183, .218), (v(.101, .977), .181, .175),
                          (v(.102, 1.137), .15, .142), (v(-.028, 1.193), .054, .061)], 12, folds=.15)
    if doctor:
        m.loft(h, IVORY, [(v(.251, .819), .04, .058), (v(.254, .911), .049, .103, BLOOD),
                          (v(.267, 1.061), .062, .159), (v(.233, 1.23), .051, .132, BLOOD)], 8, METAL)
        m.vane(h, v(.316, 1.198), v(.328, .921), .048, X, LINEN, BLOOD)
        for i in range(-3,4):
            q = v(.229, 1.184, .039*i)
            m.spike(h, IVORY, q, q+v(-.036, .168-.014*abs(i), .02*i), .028)
    else:
        m.loft(h, INK, [(v(.176, 1.005), .162, .154, REED), (v(.298, 1.01), .145, .131, MOSS),
                         (v(.306, 1.01), .114, .107)], 10, CLOTH, X, Y)
    for s in SIDES:
        z = s*Z
        if doctor:
            m.oval(h, '64ede0', v(.312, 1.035)+.081*z, (.022, .024, .044), 5, LIGHT)
            for i in range(6):
                a = v(.21, 1.14-.045*i)+.105*z
                m.vane(h, a, a+v(-.146, .227-i*.065)+.174*z, .06, X, BLOOD, INK, FUR, .68)
        for j in range(6):
            a = v(.09-.043*j, .938)+.119*z
            m.vane(spine, a, a+v(-.087, -.217+.058*sin(j))+.144*z, .066, z, DARK, PALE, FUR)
        for i in range(3):
            q = v(.207-.017*i, .726+.045*i)+(.026+.046*i)*z
            if doctor:
                m.oval(spine, IVORY, q, (.038, .054, .043), 6)
                m.oval(spine, BOOT, q+.036*X, (.013, .02, .021), 4)
            m.spike(spine, LINEN, q, q+v(.01, -.113), .027, CLOTH)


def lizardfolk(name):
    caster = name in ('shaman', 'witch-doctor')
    doctor = name == 'witch-doctor'
    warrior = name == 'lizard-warrior'
    m = Skin(name, 1.69 if warrior or doctor else 1.51)
    paint = '827044' if caster else ('27624b' if warrior else '538146')
    spine = m.bone('Spine', 0, v(0, .447))
    m.loft(spine, paint, [(v(-.071, .342), .106, .129, paint, 0), (v(-.033, .529), .113, .114),
                          (v(.009, .708), .146, .187), (v(.038, .816), .152, .214 if warrior else .19),
                          (v(.061, .918), .107, .117)], 10)
    tail(m, paint, REED, v(-.088, .427))
    m.loft(spine, JADE, [(v(-.058, .324), .165, .19), (v(-.038, .48), .146, .151),
                         (v(-.034, .521), .127, .141)], 10, TEAM, folds=.13)
    m.tube(spine, BOOT, v(-.039, .479), v(-.03, .529), .158, .145, 10)
    if caster:
        cowl(m, spine, doctor)
        mantle = m.bone('Mantle', spine, v(0, .829))
        m.loft(mantle, '515431', [(v(-.148, .206), .171, .273, MOSS), (v(-.081, .559), .151, .188),
                                  (v(-.022, .812), .192, .243), (v(.041, .908), .132, .156)], 14, folds=.16)
    else:
        reptile(m, spine, v(.086, 1.003), .829, paint, LINEN, GOLD, RUST if warrior else REED)
        m.tube(spine, BELT, v(-.157, .457, -.151), v(-.183, .857, .121), .053, .071, 7)
        for j in range(2):
            a = v(-.149-.041*j, .166, -.319+.026*j)
            javelin(m, spine, a, v(-.173-.063*j, 1.169, .291+.087*j), warrior)
        if warrior:
            for i in range(3):
                for j in range(-2,3):
                    a = v(.173-.016*abs(j)-.016*i, .819-.074*i, .064*j)
                    m.vane(spine, a+.051*Y, a-.103*Y, .049, X, JADE, SEA, METAL, .34)
    # The unshielded spearman's hands share one shaft. Blend his elbows back into the shoulders.
    throw = None if caster else m.bone('Throw', spine, v(.051, .734, -.134), -1)
    for s in SIDES:
        z = s*Z
        hip = v(-.064, .407)+.108*z
        knee = v(.119+.052*s, .261)+.141*z
        foot = v(-.041+.099*s, .045)+.174*z
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        m.tube(thigh, paint, hip, knee, .112, .073, 7)
        m.oval(thigh, paint, knee, (.087, .108, .077), 6)
        m.tube(shin, paint, knee, foot, .078, .041, 7)
        clawed(m, shin, foot, paint, .79)
        shoulder = v(.025, .796)+.161*z
        elbow = shoulder+v(-.029, -.215)+.118*z
        if caster:
            arm = m.bone('Prayer' if s < 0 else 'Cast', spine, shoulder, s)
            fist = v(.321, .725 if s < 0 else .843)+.275*z
        elif warrior and s > 0:
            arm = m.bone('Shield', spine, shoulder, s)
            fist = v(.204, .649)+.331*z
        else:
            arm = throw
            fist = v(.158, .611, -.232) if s < 0 else v(.414, .678, -.112)
        m.tube(spine, paint, shoulder, elbow, .089, .059, 7, tip=arm)
        m.oval(arm, paint, elbow, (.071, .08, .069), 6)
        m.tube(arm, paint, elbow, fist, .072, .042, 7)
        m.tube(arm, BELT, .41*elbow+.59*fist, .143*elbow+.857*fist, .064, .054)
        m.oval(arm, paint, fist, (.066, .081, .054), 6)
        if caster:
            if s < 0:
                staff(m, arm, fist, doctor)
            elif doctor:
                m.tube(arm, IVORY, fist+.024*Y, fist+.113*Y, .06, .128, 9)
                m.tube(arm, BLOOD, fist+.111*Y, fist+.119*Y, .108, .111, 9)
            else:
                for j in range(-1, 2):
                    a = fist+.039*j*Z
                    m.spike(arm, LINEN, a, a+v(.031, .128, .02*j), .023)
        elif s < 0:
            d = unit(v(1, .283, 0) if warrior else v(.256, .067, .12))
            end = javelin(m, arm, fist-.603*d, fist+.797*d, warrior)
            m.bone('Grip', arm, end, label='muzzle')
        elif warrior:
            shell_shield(m, arm, fist)
    return m


def model(name):
    for build, pair in ((lizardfolk, ('lizardman', 'lizard-warrior', 'shaman', 'witch-doctor')),
                        (kappa, ('kappa', 'kappa-shaman')), (insect, ('mantis', 'serpent-fly')),
                        (gorgon, ('gorgon', 'mighty-gorgon')), (haspid, ('haspid', 'royal-haspid')),
                        (basilisk, ('basilisk', 'greater-basilisk')), (owlbear, ('owlbear', 'elder-owlbear')),
                        (wyvern, ('wyvern', 'wyvern-monarch')), (hydra, ('hydra', 'chaos-hydra'))):
        if name in pair:
            return build(name)
    raise ValueError(name)
