"""Combat skins of the lightless deep and the two reed-stalking jungle cats."""
from math import cos, sin, tau

import numpy as np

from arms import direction, shoulder
from beasts import barrel, lion_leg
from skin import (BELT, BOOT, BRONZE, CLOTH, FUR, GOLD, IVORY, LIGHT, LINEN,
                  METAL, PALE, SIDES, STEEL, TEAM, WOOD, Skin, X, Y, Z,
                  blend, unit, v)

INK, SLATE, PLATE, EDGE = '181526', '49516c', '322848', '928aba'
ELF, VIOLET, IRIS, BLOOD = '8494aa', '7031ae', 'd986ff', '952541'
BONE, CYAN, MOUTH = 'dfc99e', '79ebdd', '321428'


def curve(m, bone, paint, points, radii, n=6, finish=CLOTH, end=None):
    """Sweep circular rings normal to the path, carrying the section around bends."""
    first = len(m.xyz)
    u = None
    for i, (p, r) in enumerate(zip(points, radii, strict=True)):
        d = unit(points[min(i+1, len(points)-1)] - points[max(0, i-1)])
        if u is None or abs(np.dot(u, d)) > .99:
            u = Z if abs(d[2]) < .9 else X
        u = unit(u - d*np.dot(u, d))
        w = np.cross(d, u)
        for j in range(n):
            angle = tau*j/n
            col = end if end and i == len(points)-1 else paint
            m.point(bone, p+r*(cos(angle)*u+sin(angle)*w), col, finish)
        if i:
            m.join(first+(i-1)*n, n)
    last = first+(len(points)-1)*n
    for i in range(1, n-1):
        m.tris.extend([(first, first+i+1, first+i), (last, last+i, last+i+1)])


def muzzle(m, parent, p):
    m.bone('Grip', parent, p, label='muzzle')


def bolt_case(m, short, full):
    a, b = v(-.08, .39, .157), v(-.18, .575, .19)
    m.tube(0, BOOT, a, b, .049, .064, 7)
    m.tube(0, EDGE, b-.028*Y, b+.004*Y, .068, n=6, finish=METAL)
    for i in range(5 if full else 3):
        base = b + v(.019*(i-2), -.02, .014*(-1)**i)
        d = unit(v(-.9+.16*i, 1, .1))
        end = base+d*(.167 if short else .235)
        m.tube(0, WOOD, base, end, .009, n=4)
        m.vane(0, end-.08*d, end+.013*d, .022, Z, VIOLET, PALE)


def elf_face(m, chest, p, flesh, mask=False, hood=False, helm=False):
    head = m.bone('Skull', chest, p-.092*Y, label='elf')
    m.loft(head, flesh, [(p+v(.054, -.11), .043, .049), (p-.051*Y, .106, .085),
                         (p+.029*Y, .106, .098), (p+.091*Y, .076, .072)], 8)
    m.spike(head, flesh, p+.095*X, p+v(.128, -.041), .021, CLOTH)
    if hood:
        m.loft(head, INK, [(p+v(-.048, -.126), .123, .135, PLATE),
                           (p+v(-.046, .016), .14, .132),
                           (p+v(-.013, .089), .141, .124),
                           (p+v(-.032, .141), .083, .062)], 8)
    if mask:
        m.loft(head, PLATE, [(p+v(.046, -.123), .078, .066, INK),
                             (p+v(.03, -.067), .104, .093),
                             (p+v(.025, -.023), .101, .097, INK)], 7)
    else:
        m.oval(head, INK, p+v(.103, -.064), (.009, .009, .034), 5)
    for s in SIDES:
        eye = p+v(.096, .007, .045*s)
        m.tube(head, INK, eye-.021*s*Z, eye+v(-.019, .017, .039*s), .021, .015, 5)
        m.tube(head, IRIS, eye+v(.016, -.002, -.012*s), eye+v(-.004, .011, .04*s),
               .011, .007, 5, LIGHT)
        if not hood:
            m.spike(head, flesh, p+.076*s*Z, p+v(-.083, .071, .175*s), .031, CLOTH)
        if flesh == ELF:
            m.vane(head, p+v(.057, .077, .081*s), p+v(-.044, -.171, .136*s),
                   .044, Z*s, PALE, STEEL, FUR, .46)
    if not hood:
        m.oval(head, PLATE if helm else PALE if flesh == ELF else flesh,
               p+v(-.027, .057), (.126, .105, .11), 9, METAL if helm else CLOTH)
    return head


def elf_legs(m, witch):
    for s in SIDES:
        hip = v(0, .508, s*.07)
        knee = v(.043+s*.049, .313, s*.108)
        ankle = v(s*(.087 if witch else .142)-.044, .079, s*.125)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        boot = m.bone('Hoof', shin, ankle, s)
        m.tube(thigh, PLATE, hip, knee, .084, .054, 7)
        m.loft(shin, INK, [(ankle-.03*Y, .046, .044), (.38*ankle+.62*knee, .067, .055),
                           (knee, .06, .053), (knee+.031*Y, .065, .065, EDGE)], 7)
        m.vane(shin, knee+.054*X, ankle+.046*X, .041, X, SLATE, INK, METAL)
        m.loft(boot, INK, [(ankle+v(.042, -.077), .119, .061),
                           (ankle+v(.052, -.049), .124, .056, PLATE),
                           (ankle, .061, .044)], 7)
        if witch:
            m.vane(thigh, hip+v(.063, .053, .049*s), ankle+v(.093, .015, .068*s),
                   .089, X+s*Z, INK, BLOOD, bend=.46)


def court(m, witch, medusa, elite, flesh):
    chest = m.bone('Spine', 0, v(0, .536))
    m.loft(chest, PLATE, [(v(0, .445), .098, .137, INK, 0), (v(0, .53), .111, .155, PLATE, 0),
                         (v(0, .666), .088, .102), (v(.011, .815), .127, .156),
                         (v(0, .893), .105, .178, SLATE), (v(0, .95), .071, .086, EDGE)], 10, METAL)
    m.tube(0, VIOLET, v(0, .521), v(0, .597), .152, .134, 9, TEAM)
    m.tube(0, EDGE, v(.126, .558), v(.158, .558), .043, .029, 4, METAL)
    m.tube(chest, flesh, v(0, .907), v(.026, 1.029), .068, .059)
    for s in SIDES:
        for i in range(3):
            m.vane(chest, v(.117, .61+i*.078), v(.011, .698+i*.079, (.13+i*.016)*s),
                   .034, X+s*Z, EDGE, INK, METAL, .34)
    if not medusa:
        elf_legs(m, witch)
        if not witch or elite:
            cape = m.bone('Mantle', chest, v(-.078, .904))
            m.loft(cape, INK, [(v(-.361, .111 if elite else .371), .047, .239, BLOOD if witch else PLATE),
                               (v(-.213, .57), .052, .177), (v(-.086, .911), .042, .186, SLATE)],
                   10, folds=.17)
            for i in range(-2, 3):
                m.vane(cape, v(-.209, .594, .066*i), v(-.449, (.06 if elite else .296)+abs(i)*.041, .139*i),
                       .077, X, PLATE, BLOOD if witch else INK)
        m.tube(chest, INK, v(0, .916), v(0, .986), .118, .145, 8)
    return chest


def sleeve(m, s, arm, elbow, hand, glove, elite, magic=False, hinge=None):
    root = shoulder(s)
    fore = m.bone(hinge or 'Forearm', arm, elbow, s)
    grip = m.bone('Grip', fore, hand, s) if glove is None else glove
    m.tube(arm, INK, root, elbow, .063, .049, 6, tip=fore)
    m.tube(fore, SLATE, elbow, hand, .061, .033, 7, METAL, grip)
    m.oval(grip, INK, hand, (.052, .05, .047), 6)
    m.loft(arm, PLATE, [(root-.051*Y, .089, .087, EDGE), (root+.026*Y, .093, .113),
                        (root+.074*Y, .048, .068, SLATE)], 7, METAL)
    if elite:
        m.spike(arm, EDGE, root+v(-.016, .043, s*.062), root+v(-.139, .154, s*.177), .043)
    if magic:
        for i in range(-1, 2):
            a = hand+v(.019, -.014, .029*i)
            curve(m, grip, INK, [a, a+v(.067, -.018, i*.02), a+v(.081, .046, i*.013)],
                  [.019, .015, .002], 4)
    return grip


def scout(m, elite):
    chest = court(m, False, False, elite, ELF)
    head = elf_face(m, chest, v(.042, 1.066), ELF, mask=True, hood=True)
    for s in SIDES:
        arm = m.bone('UpperArm', chest, shoulder(s), s)
        hand = v(.213, .565 if s > 0 else .719, .241*s)
        blade = sleeve(m, s, arm, v(-.052, .67, .238*s), hand, None, elite, hinge='Elbow')
        sword = m.bone('Sword', blade, hand, s)
        d = direction(.18 if s > 0 else .89)
        u = np.cross(Z, d)
        guard = hand+.083*d
        m.tube(sword, INK, hand-.107*d, guard, .022, n=6)
        m.vane(sword, guard-.096*u, guard+.107*u, .031, Z, EDGE, PALE, METAL)
        tip = guard+(.615 if elite else .477)*d+.094*u
        m.loft(sword, PLATE if elite else STEEL, [(guard, .033, .018), (guard+.184*d-.023*u, .044, .015),
                                               (tip-.133*d-.068*u, .044, .014), (tip, .002, .003, PALE)],
               4, METAL, d, u)
        if elite:
            m.vane(sword, guard+.021*s*Z, tip-.064*d-.047*u+.013*s*Z, .012, Z, PALE, STEEL, METAL)
            m.vane(head, v(.134, 1.034, s*.043), v(.142, .952, .011*s), .027, X, SLATE, INK, METAL)
    if elite:
        # A pivot on the shoulder sling leaves both swords in the hands.
        bolt_case(m, True, False)
        base = v(-.146, .99, -.193)
        stock = m.bone('Stock', chest, base)
        axis = direction(-.32)
        nose = base+.446*axis
        m.tube(stock, BOOT, base-.123*axis, nose, .046, .028, 6)
        m.tube(stock, STEEL, base, nose+.029*Y, .019, n=5, finish=METAL)
        for s in SIDES:
            tip = nose+v(-.096, .209*s, .067*s)
            m.tube(stock, SLATE, nose, tip, .029, .012, 5, METAL)
            m.tube(stock, LINEN, tip, base+.162*axis, .006, n=4)
        muzzle(m, stock, nose+.029*Y)


def witch(m, elite):
    chest = court(m, True, False, elite, ELF)
    p = v(.018, 1.069)
    head = elf_face(m, chest, p, ELF)
    tie = p+v(-.076, .12)
    pony = m.bone('Plume', head, tie)
    for i in range(-2, 3):
        curve(m, pony, PALE, [tie, tie+v(-.105, .041, i*.022), tie+v(-.202, -.096, i*.029),
                             tie+v(-.312, -.306, i*.042)], [.029, .034, .028, .004], 5, FUR, STEEL)
        if elite:
            m.vane(head, p+v(.093, .033, .043*i), p+v(-.105, .324-abs(i)*.048, i*.119),
                   .058, X, SLATE, INK, METAL, .62)
    for s in SIDES:
        active = elite or s == 1
        arm = m.bone('Cast' if active else 'Shield', chest, shoulder(s), s)
        hand = v(.405, .704, .209*s) if active else v(.042, .474, s*.225)
        grip = sleeve(m, s, arm, v(.105 if active else -.079, .666, .248*s), hand, None, elite, active)
        if active:
            centre = hand+v(.067, .082)
            for j in range(2):
                points = [centre+v(.021*i-.054, .068*sin(.85*i+j*tau/2), .068*cos(.85*i+j*tau/2))
                          for i in range(9)]
                curve(m, grip, VIOLET, points, [.006, .013, .017, .022, .021, .017, .015, .009, .001],
                      4, LIGHT, IRIS)
            if s == 1:
                muzzle(m, grip, centre+.092*X)


def medusa(m, elite):
    flesh, belly = ('bcc694', 'e4d8ac') if elite else ('398871', 'a4c679')
    chest = court(m, False, True, elite, flesh)
    tail = m.bone('Tail', 0, v(-.101, .273))
    points = [v(-.037, .531), v(-.104, .317), v(-.013, .144), v(.223, .121, -.065),
              v(.192, .112, -.269), v(-.135, .105, -.263), v(-.364, .092, -.041),
              v(-.322, .082, .225), v(-.08, .067, .292), v(.217, .045, .261), v(.352, .113, .207)]
    curve(m, tail, flesh, points, [.139, .137, .146, .121, .115, .103, .091, .082, .065, .038, .006], 9)
    for i in range(5):
        a = v(.044+.013*i, .358-.037*i)
        m.tube(tail, belly, a-.073*Z, a+.073*Z, .023, n=5)
    p = v(.03, 1.064)
    head = elf_face(m, chest, p, flesh)
    for i in range(-3, 4):
        a = p+v(-.023, .074, i*.023)
        end = p+v(.023-abs(i)*.019, .243-abs(i)*.065, .089*i)
        snake = m.bone('Plume', head, a, label=str(i+3))
        curve(m, snake, flesh, [a, a+v(-.113, .082, i*.039), end-.092*X, end],
              [.034, .033, .022, .027], 5, end=belly)
        m.oval(snake, flesh, end, (.046, .043, .036), 5)
        m.spike(snake, IRIS, end+.03*X, end+.049*X, .013, LIGHT)
        if elite:
            m.spike(snake, CYAN, end+.027*X, end+v(.037, -.063), .012, LIGHT)
    bolt_case(m, False, elite)
    origin = shoulder(0)
    axis, up = direction(-.48), direction(tau/4-.48)
    hand, string = origin+.529*axis, origin+.314*axis
    bow = m.bone('Bow', chest, origin)
    nock = m.bone('Nock', bow, string)
    left = m.bone('Support', bow, shoulder(-1), -1)
    right = m.bone('DrawArm', chest, shoulder(1), 1)
    sleeve(m, -1, left, v(.225, .695, -.108), hand, None, elite)
    rear = string+.027*Z
    sleeve(m, 1, right, v(.035, .666, .19), rear, m.bone('Grip', nock, rear, 1), elite)
    for s in SIDES:
        limb = s*up*(.51 if elite else .405)
        tip = hand+limb-.104*axis
        curve(m, bow, BONE if elite else INK, [hand, hand+.51*limb-.038*axis,
              tip-.094*axis-.176*limb, tip], [.031, .025, .02, .012], 6, end=STEEL)
        m.tube(bow, LINEN, tip, string, .006, n=4, tip=nock)
    m.tube(nock, WOOD, string, string+.555*axis, .011, n=5)
    m.spike(nock, STEEL, string+.553*axis, string+.621*axis, .022)
    muzzle(m, nock, string+.621*axis)


def saurianskull(m, parent, p, hide, trim, blind, elite):
    head = m.bone('Skull', parent, p)
    jaw = m.bone('Jaw', head, p+v(.029, -.066))
    m.loft(head, hide, [(p-.14*X, .079, .091), (p-.061*X, .137, .142),
                        (p+.063*X, .119, .137), (p+v(.141, -.019), .059, .101),
                        (p+v(.273, -.033), .051, .098), (p+v(.318, -.037), .044, .079)], 9,
           axis=X, across=Y)
    m.loft(jaw, hide, [(p+v(-.031, -.074), .062, .128), (p+v(.119, -.122), .036, .107),
                       (p+v(.272, -.156), .031, .092), (p+v(.301, -.154), .022, .064, trim)],
           8, axis=X, across=Y)
    m.tube(jaw, MOUTH, p+v(.038, -.075), p+v(.286, -.134), .061, .031, 7)
    for s in SIDES:
        side = s*Z
        if not blind:
            eye = p+v(.083, .031, .116*s)
            m.oval(head, INK, eye, (.046, .044, .023), 7)
            m.oval(head, CYAN, eye+.016*side, (.032, .027, .014), 7, LIGHT)
            m.oval(head, INK, eye+.028*side, (.006, .021, .004), 5)
            m.tube(head, trim, eye+v(-.094, .061), eye+v(.064, .009, -.026*s), .046, .016, 7, METAL)
            m.spike(head, trim, p+v(-.026, .082, .084*s), p+v(-.205, .161, .144*s), .049)
        m.oval(head, MOUTH, p+v(.28, -.02, .087*s), (.022, .013, .011), 5)
        for i in range(7):
            a = p+v(.083+i*.035, -.067-.001*i, s*(.091-.002*i))
            m.spike(head, IVORY, a, a+v(.007, -.049-.019*(i % 2)), .015, CLOTH, 4)
            b = a+v(.017, -.051-.004*i)
            m.spike(jaw, BONE, b, b+v(-.01, .033), .013, CLOTH, 4)
    if elite and not blind:
        m.loft(head, PLATE, [(p+v(-.164, .059), .095, .137), (p+v(-.012, .089), .076, .159),
                             (p+v(.154, .026), .024, .077, EDGE)], 7, METAL, X, Y)
        m.vane(head, p+v(-.059, .171), p+v(.178, .041), .064, Y, VIOLET, PALE, TEAM)
    return head


def scaly_legs(m, hip, skin, claws, mount, elite):
    for s in SIDES:
        root = hip+.127*s*Z
        knee = root+v(.193+.061*s, -.146, .073*s)
        hock = v(-.189+.13*s, .178, s*.227)
        ankle = hock+v(.082, -.113)
        thigh = m.bone('Thigh', 0, root, s)
        shin = m.bone('Shin', thigh, knee, s)
        foot = m.bone('Hoof', shin, ankle, s)
        radius = .148 if mount else .113
        m.loft(thigh, skin, [(knee-.044*Y, .059, .059), (knee, .082, .074),
                             (.46*knee+.54*root, radius, .105), (root, radius, radius*.86),
                             (root+.112*Y, .083, .074)], 9)
        m.tube(shin, skin, knee, hock, .078, .041, 8)
        m.oval(shin, skin, hock, (.051, .066, .047), 7)
        m.tube(shin, skin, hock, ankle, .051, .046)
        m.oval(foot, skin, ankle+.029*X, (.102, .065, .071), 7)
        for i in range(-1, 2):
            end = ankle+v(.161-.027*abs(i), -.039, i*.076)
            m.tube(foot, skin, ankle+.036*X, end, .034, .023, 5)
            m.spike(foot, claws, end-.017*X, end+v(.064, -.021, i*.012), .027, CLOTH)
        if mount:
            for i in range(4):
                a = root+v(.023*i, .044-.033*i, .104*s)
                m.vane(thigh, a, a+v(-.109, -.04, s*.031), .039, s*Z, SLATE, INK, METAL)
            if elite:
                m.oval(thigh, PLATE, knee+.042*s*Z, (.094, .116, .072), 8, METAL)
                m.spike(thigh, EDGE, knee+v(.016, .009, .083*s), knee+v(.091, .037, .182*s), .046)
        else:
            m.tube(shin, BELT, .21*knee+.79*hock, .35*knee+.65*hock, .058, .065)


def spear(m, grip, hand, angle, reach, elite, mounted):
    d = direction(angle)
    u = np.cross(Z, d)
    point = hand+reach*d
    butt = hand-(.418 if mounted else .53)*d
    m.tube(grip, INK if mounted else WOOD, butt, point, .023, .017, 7)
    m.tube(grip, EDGE if mounted else BELT, point-.093*d, point+.014*d, .033, .027, 7)
    m.spike(grip, STEEL, butt+.04*d, butt-.072*d, .026)
    blade = (.327 if mounted else .236)*d + (.103 if mounted else 0)*u
    m.loft(grip, SLATE if mounted else '92847a', [(point, .035, .024), (point+.21*blade, .069, .019),
                                               (point+.76*blade-.021*u, .039, .017, STEEL),
                                               (point+blade, .002, .003, PALE)], 5, METAL, d, u)
    if elite:
        for i in range(2):
            a = point+(.24+.27*i)*blade
            for s in SIDES:
                m.spike(grip, BONE if not mounted else EDGE, a, a+.117*s*u-.098*d, .04)
    for i in range(3):
        a = point-(.029*i+.023)*d
        m.tube(grip, PALE if mounted else LINEN, a-.012*d, a, .033, .034, 5)


def reptile(m, elite):
    skin, trim = ('9c4939', 'f6ad64') if elite else ('7fabb6', 'b5dce1')
    hip = v(-.121, .479)
    scaly_legs(m, hip, skin, BONE, False, elite)
    chest = m.bone('Spine', 0, hip)
    m.loft(chest, skin, [(hip-.093*Y, .139, .154, skin, 0), (hip, .17, .162, skin, 0),
                         (v(-.152, .598), .153, .124), (v(-.108, .786), .181, .197),
                         (v(-.044, .878), .169, .171), (v(.042, .961), .097, .127)], 10)
    m.loft(0, BELT, [(hip-.146*Y, .197, .214), (hip+.048*Y, .178, .183, BOOT)], 10, folds=.089)
    m.tube(0, VIOLET, hip+.02*Y, hip+.081*Y, .193, .18, 9, TEAM)
    neck = m.bone('Neck', chest, v(.013, .848))
    m.tube(neck, skin, v(-.02, .85), v(.159, .978), .145, .116, 9)
    head = saurianskull(m, neck, v(.208, .99), skin, trim, True, elite)
    for i, (bone, x, y) in enumerate([(head, .236, 1.091), (head, .149, 1.104),
                                     (neck, .059, 1.026), (chest, -.062, .952),
                                     (chest, -.169, .886), (chest, -.238, .814),
                                     (chest, -.272, .741), (chest, -.28, .667)]):
        a = v(x, y)
        tip = a+v(-.049-.02*i, .154-.019*i)* (1.51 if elite else 1)
        m.spike(bone, trim, a, tip, .047, CLOTH)
    for s in SIDES:
        root = v(-.041, .786, .158*s)
        elbow = v(-.154 if s > 0 else .023, .534, s*.273)
        hand = v(.172, .479, .298) if s > 0 else v(.344, .437, -.215)
        arm = m.bone('UpperArm', chest, root, s)
        fore = m.bone('Elbow', arm, elbow, s)
        grip = m.bone('Sword' if s > 0 else 'Grip', fore, hand, s)
        m.oval(arm, skin, root, (.092, .12, .086), 8)
        m.tube(arm, skin, root, elbow, .073, .051, 7)
        m.tube(fore, skin, elbow, hand, .068, .04, 7)
        m.oval(grip, skin, hand, (.075, .068, .054), 6)
        for i in range(-1, 2):
            a = hand+v(.027, .023*i, .029*s)
            b = a+v(.054, -.027, -.067*s) if s > 0 else a+v(.121, -.047, i*.022)
            curve(m, grip, skin, [a, b+.031*Y, b-.025*Y], [.015, .014, .002], 4, end=BONE)
        if s > 0:
            spear(m, grip, hand, .906, .735, elite, False)
        if elite:
            for i in range(2):
                a = elbow+.193*(1+i)*(hand-elbow)
                m.tube(fore, BELT, a-.019*X, a+.019*X, .069, .073)
                m.spike(fore, BONE, a+s*.041*Z, a+v(-.097, .019, s*.156), .031)


def raider(m, elite):
    hip = v(-.116, .498)
    scaly_legs(m, hip, INK, STEEL, True, elite)
    barrel(m, INK, [(-.36, .51, .088, .102), (-.201, .495, .17, .182),
                    (.031, .5, .15, .175), (.203, .538, .179, .173), (.354, .639, .109, .112)])
    tail = m.bone('Tail', 0, v(-.268, .519))
    curve(m, tail, INK, [v(-.232, .507), v(-.417, .494), v(-.62, .419),
                         v(-.833, .451), v(-.956, .537)], [.123, .095, .061, .043, .005], 9, end=SLATE)
    for i in range(6):
        a = v(-.305-.097*i, .561-.026*i)
        m.spike(tail, SLATE, a, a+v(-.078, .104-.008*i), .034)
    neck = m.bone('Neck', 0, v(.254, .558))
    m.loft(neck, INK, [(v(.223, .494), .129, .151), (v(.337, .644), .143, .143),
                        (v(.42, .772), .119, .118), (v(.497, .818), .126, .113, SLATE)], 10)
    head = saurianskull(m, neck, v(.497, .835), INK, EDGE, False, elite)
    for s in SIDES:
        for i in range(4):
            a = v(.287+i*.049, .537+i*.051, s*.107)
            m.vane(neck, a+.084*X, a+v(-.051, -.054, s*.056), .053, Z*s, EDGE, PLATE, METAL, .34)
            if elite:
                m.spike(neck, STEEL, a+.034*s*Z, a+v(-.053, .068, s*.131), .038)
        arm = m.bone('Arm', 0, v(.215, .498, .123*s), s)
        wrist = v(.354, .392, .157*s)
        curve(m, arm, INK, [v(.198, .532, .127*s), v(.191, .383, .174*s), wrist],
              [.061, .042, .028])
        for i in (-1, 1):
            m.spike(arm, BONE, wrist, wrist+v(.058, -.076, i*.024), .017)
        m.tube(head, BELT, v(.538, .758, .142*s), v(.678, .845, .103*s), .02, n=5)
    m.loft(0, VIOLET, [(v(-.069, .355), .174, .225), (v(-.069, .517), .195, .243),
                       (v(-.069, .65), .149, .175, PLATE)], 12, TEAM)
    m.oval(0, BELT, v(-.081, .654), (.191, .084, .179), 8)
    rider = m.bone('Rider', 0, v(-.092, .676))
    m.loft(rider, PLATE, [(v(-.093, .669), .102, .119), (v(-.103, .796), .076, .092),
                          (v(-.055, .987), .104, .146, SLATE), (v(-.041, 1.044), .068, .079, EDGE)],
           9, METAL)
    m.tube(rider, VIOLET, v(-.1, .745), v(-.103, .798), .108, .101, 8, TEAM)
    m.tube(rider, ELF, v(-.046, 1.015), v(-.03, 1.113), .059)
    skull = elf_face(m, rider, v(-.026, 1.154), ELF, mask=True, helm=elite)
    plume = m.bone('Plume', skull, v(-.049, 1.232))
    for i in range(-2, 3):
        m.vane(plume, v(-.04, 1.211), v(-.384, 1.321-abs(i)*.047 if elite else 1.047, .051*i),
               .069, Y, VIOLET if elite else PALE, IRIS if elite else STEEL, FUR, .99)
    for s in SIDES:
        knee, boot = v(.073, .571, .242*s), v(-.062, .359, .268*s)
        m.tube(0, INK, v(-.103, .693, .088*s), knee, .084, .052, 7)
        m.tube(0, SLATE, knee, boot, .068, .043, 7, METAL)
        m.oval(0, INK, boot+.034*X, (.101, .064, .047), 7)
        m.oval(0, EDGE, knee+.021*s*Z, (.063, .074, .063), 7, METAL)
        root = v(-.057, .984, s*.139)
        elbow = root+v(-.07, -.159, s*.066)
        hand = v(.121, .82, .294) if s > 0 else v(.11, .863, -.132)
        arm = m.bone('Arm' if s > 0 else 'Rein', rider, root, s, 'rider')
        m.oval(arm, PLATE, root, (.095, .108, .091), 8, METAL)
        m.tube(arm, INK, root, elbow, .064, .046)
        m.tube(arm, SLATE, elbow, hand, .054, .031, 7, METAL)
        m.oval(arm, INK, hand, (.052, .058, .046))
        if s > 0:
            lance = m.bone('Lance', arm, hand, s)
            spear(m, lance, hand, .391, .738, elite, True)
        else:
            m.tube(arm, BELT, hand, v(.539, .76, -.144), .012, n=5, tip=head)


def minotaur(m, elite):
    hair, rust = ('352126', '966045') if elite else ('382d36', '85635c')
    chest = m.bone('Spine', 0, v(0, .54))
    m.loft(chest, hair, [(v(-.048, .406), .126, .164, hair, 0), (v(-.036, .594), .13, .177),
                         (v(-.036, .774), .189, .269), (v(-.059, .919), .217, .299),
                         (v(-.094, 1.032), .171, .18), (v(-.088, 1.134), .124, .096)], 12, FUR)
    neck = m.bone('Ram', chest, v(.017, .948))
    m.tube(neck, hair, v(-.038, .936), v(.182, 1.098), .202, .164, 10, FUR)
    head = m.bone('Skull', neck, v(.156, 1.101))
    m.loft(head, rust, [(v(.061, 1.084), .123, .146, hair), (v(.173, 1.103), .172, .191, hair),
                        (v(.277, 1.092), .142, .154), (v(.337, 1.032), .097, .112),
                        (v(.426, .998), .071, .108)], 11, FUR, X, Y)
    m.oval(head, INK, v(.409, .997), (.076, .081, .119), 9)
    jaw = m.bone('Jaw', head, v(.223, .984))
    m.tube(jaw, hair, v(.186, .977), v(.418, .932), .097, .054, 9, FUR)
    for i in range(-4, 5):
        a = v(.239, 1.204, .027*i)
        m.vane(head, a, a+v(.072, -.108+.014*abs(i), .004*i), .032, X, rust, hair, FUR)
        m.vane(jaw, v(.272, .975, i*.02), v(.19, .729+abs(i)*.041, .031*i),
               .038, X, rust, hair, FUR)
    m.loft(0, VIOLET, [(v(-.034, .315), .199, .254), (v(-.038, .486), .166, .21, INK),
                       (v(-.034, .583), .158, .195)], 16, TEAM, folds=.15)
    m.tube(0, BELT, v(-.04, .518), v(-.04, .595), .19, .183, 12)
    m.tube(0, BRONZE, v(.129, .554), v(.179, .554), .066, .057, 6, METAL)
    if elite:
        m.loft(chest, BRONZE, [(v(-.022, .596), .145, .177, GOLD), (v(-.024, .67), .17, .208),
                              (v(-.023, .867), .218, .299), (v(-.059, .969), .204, .261, GOLD)], 12, METAL)
    pivot = v(.398, .663, .108)
    haft = m.bone('Polearm', chest, pivot)
    d = unit(v(.464, .871, .24))
    cross = unit(np.cross(Z, d))
    broad = np.cross(d, cross)
    top = pivot+.517*d
    m.tube(haft, WOOD, pivot-.37*d, top+.128*d, .036, .029, 9)
    m.tube(haft, SLATE, top-.143*d, top+.123*d, .056, .064, 9, METAL)
    for s in SIDES:
        side = s*Z
        scale = 1.22 if elite else .935
        a = v(.133, 1.163, s*.117)
        horn = [a, a+.117*side, a+v(.032, .044, s*.212)*scale, a+v(.071, .138, s*.285)*scale,
                a+v(.151, .228, s*.293)*scale]
        curve(m, head, BONE, horn, [.083, .076, .064, .036, .004], 9, end=IVORY)
        if elite:
            m.tube(head, GOLD, horn[2], horn[3], .07, .044, 9, METAL)
            m.spike(head, BRONZE, horn[3], horn[4]+.017*Y, .043)
        m.vane(head, v(.119, 1.106, .12*s), v(.049, 1.031, .346*s), .076, X, rust, hair, FUR)
        m.oval(head, MOUTH, v(.467, 1.011, s*.064), (.021, .021, .024), 6)
        pupil = v(.303, 1.145, .118*s)
        m.oval(head, INK, pupil, (.041, .042, .027), 7)
        m.oval(head, 'ffb55d', pupil+v(.016, 0, .017*s), (.023, .021, .013), 6, LIGHT)
        m.tube(head, hair, pupil+v(.03, .009, -.029*s), pupil+v(-.083, .057, .055*s), .027, .046, 7, FUR)
        root = v(-.031, .923, .267*s)
        elbow = v(.071, .661, .338*s)
        hand = pivot+.123*s*d
        arm = m.bone('Support', chest, root, s)
        fore = m.bone('Forearm', arm, elbow, s)
        grip = m.bone('Grip', haft, hand, s)
        m.oval(arm, hair, root, (.167, .184, .155), 10, FUR)
        m.tube(arm, rust, root, elbow, .13, .089, 9, FUR)
        m.tube(fore, hair, elbow, hand, .117, .067, 9, FUR, grip)
        m.tube(blend(fore, grip, .68), BELT, .51*hand+.49*elbow, .83*hand+.17*elbow,
               .103, .091, 8, tip=grip)
        m.oval(grip, rust, hand, (.099, .107, .094), 9)
        for i in range(-1, 2):
            a = hand+i*.04*d
            m.tube(grip, hair, a+.061*X, a+.091*X, .031, .023, 6, FUR)
        for i in range(5):
            a = root+v(.091-.051*i, .044, .111*s)
            m.vane(arm, a, a+v(-.081, -.16, .055*s), .046, side, rust, hair, FUR, .41)
        if elite:
            m.tube(chest, BOOT, v(.091, .637), v(.102, .98, s*.212), .043, .07, 7)
            for i in range(4):
                m.oval(chest, GOLD, v(.149, .707+.067*i, s*(.056+i*.041)), (.018, .021, .02), 6, METAL)
        hip = v(-.051, .443, s*.126)
        knee = v(.088+.093*s, .261, s*.187)
        ankle = v(-.044+.104*s, .09, .205*s)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        hoof = m.bone('Hoof', shin, ankle, s)
        m.tube(thigh, hair, hip, knee, .137, .085, 9, FUR)
        curve(m, shin, hair, [knee, ankle+v(-.056, .087), ankle], [.088, .078, .067], 8, FUR)
        m.tube(shin, BRONZE if elite else BELT, ankle+.028*Y, ankle+.083*Y, .084, .092, 9, METAL)
        for i in SIDES:
            toe = ankle+v(.048, -.089, i*.051)
            m.loft(hoof, INK, [(toe, .119, .048), (toe+.046*Y, .114, .044, SLATE),
                              (ankle+i*.028*Z, .064, .044)], 7)
        u = cross*s*scale
        m.loft(haft, INK, [(top, .072, .043), (top+.095*u, .093, .032),
                           (top+.194*u, .177, .031), (top+.232*u, .211, .015, STEEL),
                           (top+.26*u, .19, .003, PALE)], 6, METAL, u, d)
        m.vane(haft, top+.055*broad*s-.206*cross, top+.055*broad*s+.206*cross, .023, broad, STEEL, PALE, METAL)
        m.tube(haft, BRONZE if elite else STEEL, top, top+.061*s*broad, .074, .054, 8, METAL)


def bat_wings(m, elite):
    for s in SIDES:
        root = v(.107, .563, .13*s)
        elbow = v(-.064, .873, .267*s)
        tip = v(.034, 1.15, .494*s)
        wing = m.bone('Wing', 0, root, s)
        fore = m.bone('Forewing', wing, elbow, s)
        fan = m.bone('Fan', fore, tip, s)
        m.tube(wing, INK, root, elbow, .067, .055, 8, tip=fore)
        m.tube(fore, INK, elbow, tip, .056, .033, 8, tip=fan)
        m.spike(fan, BONE, tip, tip+v(.068, .092, .021*s), .033)
        fingers = [v(-.513, 1.051, .773*s), v(-.628, .826, .68*s),
                   v(-.594, .643, .523*s), v(-.405, .591, .329*s), root]
        web = '761933' if elite else '573342'
        for i, point in enumerate(fingers):
            end = wing if i == 4 else fan
            m.tube(fan, INK, tip, point, .021, .008, 6, tip=end)
            if i:
                a = fingers[i-1]
                middle = .413*a+.413*point+.174*tip
                # A shallow crease in each scallop catches light on both sides.
                for side in SIDES:
                    ridge = .5*(tip+middle)+v(.012, .012, .017*s*side)
                    start = m.point(fan, tip, INK, CLOTH)
                    m.point(fan, a, INK, CLOTH)
                    m.point(blend(fan, end, .45), middle, web, CLOTH)
                    m.point(end, point, INK, CLOTH)
                    m.point(blend(fan, end, .24), ridge, web, CLOTH)
                    for j in range(4):
                        k = (j+1) % 4
                        u, w = (j, k) if s*side > 0 else (k, j)
                        m.tris.append((start+u, start+w, start+4))


def scorpion(m, elite):
    root, arc = v(-.334, .503), v(-.62, .938)
    tail = m.bone('Tail', 0, root)
    sting = m.bone('Sting', tail, arc)
    points = [root, v(-.512, .571), v(-.647, .737), arc, v(-.558, 1.116),
              v(-.433, 1.272), v(-.261, 1.331), v(-.113, 1.291)]
    barb = m.bone('Barb', sting, points[-1])
    venom = '781831' if elite else '472033'
    for i, (a, b) in enumerate(zip(points, points[1:])):
        bone = tail if i < 3 else sting
        r = (.084 if elite else .066)-.003*i
        m.tube(bone, INK, a, b, r*.8, r*.72, 9)
        m.tube(bone, venom, a+.081*(b-a), b, r, r*1.11, 9, METAL)
        for s in SIDES:
            m.vane(bone, a+.56*r*s*Z, b+1.23*r*s*Z, r*.42, s*Z, INK, BLOOD, METAL, .34)
    tip = points[-1]
    scale = 1.37 if elite else 1
    m.oval(barb, venom, tip, (.116*scale, .107*scale, .084*scale), 9)
    curve(m, barb, INK, [tip, tip+v(.124, -.068)*scale, tip+v(.155, -.156)*scale,
                         tip+v(.121, -.222)*scale], [.076*scale, .054*scale, .029*scale, .002],
          8, METAL, STEEL)
    if elite:
        for s in SIDES:
            m.spike(barb, BLOOD, tip+v(.167, -.128), tip+v(.143, -.03, .09*s), .032)


def cat(m, elite):
    jungle = m.name.startswith('jungle')
    if jungle:
        fur, mane, bib = ('58824a', '102725', 'b2bc78') if elite else ('7f9947', '304d36', 'b7bf81')
    else:
        fur, mane, bib = ('81213c', '421830', 'bf6961') if elite else ('af5334', '642830', 'df9565')
    barrel(m, fur, [(-.432, .451, .093, .083), (-.324, .436, .182, .175), (-.154, .46, .141, .135),
                     (.036, .458, .195, .191), (.183, .491, .227, .204), (.315, .531, .159, .143)])
    neck = m.bone('Bite', 0, v(.164, .548))
    p = v(.438, .744 if jungle else .863)
    m.tube(neck, fur, v(.203, .509), p-.058*X, .192, .142, 10, FUR)
    head = m.bone('Skull', neck, p-.069*X)
    jaw = m.bone('Jaw', head, p+v(.058, -.077))
    m.loft(head, fur, [(p-.161*X, .121, .128), (p-.061*X, .171, .183),
                        (p+.064*X, .147, .162), (p+v(.143, -.014), .079, .099),
                        (p+v(.221, -.059), .058, .07, bib)], 11, FUR, X, Y)
    m.tube(jaw, MOUTH, p+v(.011, -.08), p+v(.194, -.149), .093, .046, 8)
    m.oval(jaw, bib, p+v(.137, -.164), (.098, .051, .093), 8, FUR)
    m.oval(head, INK, p+v(.221, -.029), (.047, .039, .069), 7)
    for s in SIDES:
        ear = p+v(-.063, .121, s*.116)
        m.oval(head, mane, ear, (.064, .097, .067), 8, FUR)
        m.oval(head, bib, ear+.038*X, (.025, .062, .038), 6, FUR)
        eye = p+v(.118, .032, s*.112)
        m.oval(head, INK, eye, (.046, .044, .033), 7)
        m.oval(head, 'ffcb47', eye+v(.021, .001, s*.017), (.025, .026, .019), 7,
               LIGHT if jungle and elite else CLOTH)
        m.oval(head, INK, eye+v(.036, .001, .026*s), (.007, .019, .008), 5)
        m.tube(head, mane, eye+v(.031, .012, -.047*s), eye+v(-.08, .069, .044*s), .023, .042, 7, FUR)
        m.oval(head, bib, p+v(.156, -.066, .067*s), (.089, .071, .067), 7, FUR)
        fang = p+v(.189, -.088, .093*s)
        curve(m, head, IVORY, [fang, fang+v(.016, -.087), fang+v(-.031, -.193 if jungle else -.135)],
              [.036, .025, .002])
        for i in range(3):
            tooth = p+v(.076+.029*i, -.088, .092*s)
            m.spike(head, IVORY, tooth, tooth-.051*Y, .018)
        for i in range(6):
            a = p+v(.011, .082-.046*i, .141*s)
            m.vane(head, a, a+v(-.154, .063-.027*i, .077*s), .047, s*Z, bib, mane, FUR, .32)
        lion_leg(m, s, fur)
        root = v(.177, .516, s*.149)
        elbow = v(.106+.051*s, .306, s*.175)
        ankle = v(.228+.104*s, .076, s*.163)
        arm = m.bone('Foreleg', 0, root, s)
        fore = m.bone('Hock', arm, elbow, s, 'front')
        paw = m.bone('Toe', fore, ankle, s)
        m.oval(arm, fur, root, (.122, .16, .104), 9, FUR)
        m.tube(arm, fur, root, elbow, .093, .068, 8, FUR)
        curve(m, fore, fur, [elbow, .5*(elbow+ankle)+.029*X, ankle], [.073, .058, .048], 8, FUR)
        m.oval(paw, bib, ankle+v(.035, -.021), (.086, .065, .064), 7, FUR)
        for i in range(-1, 2):
            toe = ankle+v(.103-.017*abs(i), -.038, .044*i)
            m.oval(paw, fur, toe, (.056, .046, .029), 6, FUR)
            m.spike(paw, BONE, toe+.019*X, toe+v(.079, -.026), .018)
        m.tube(arm, VIOLET, root-.113*Y, root-.076*Y, .102, .108, 8, TEAM)
    if jungle:
        tail = m.bone('Tail', 0, v(-.332, .481))
        curve(m, tail, fur, [v(-.327, .48), v(-.536, .533), v(-.686, .718),
                             v(-.759, .836), v(-.867, .798), v(-.878, .677)],
              [.061, .043, .031, .028, .035, .041], 8, FUR, mane)
        for i in range(8):
            x = -.337+.082*i
            y = .615+.084*(i/7)
            for s in SIDES:
                a = v(x, y, .031*s)
                b = v(x+.051, .486, s*(.188 if i > 3 else .15))
                curve(m, 0, mane, [a, .5*(a+b)+v(-.024, .051, .061*s), b, b+v(-.061, -.122)],
                      [.022, .032, .025, .002], 5, FUR)
                if i % 2:
                    m.vane(0, a-.054*Y, a+v(-.119, .119, .112*s), .023, s*Z, '607539', LINEN)
            if elite:
                m.spike(0, BONE, v(x, y-.055), v(x-.071, y+.091+.01*i), .053, CLOTH, 7)
        for i in range(-3, 4):
            a = p+v(-.023, .12, i*.039)
            m.vane(head, a, a+v(-.199, .14, i*.023), .028, Y, mane, 'e2cb79', FUR, .59)
    else:
        for i in range(22):
            d = v(0, cos(tau*i/22), sin(tau*i/22))
            a = p-.071*X
            m.vane(neck, a+.113*d, a-.143*X+(.269+.043*(i % 2))*d, .072, d, fur, mane, FUR, .62)
            m.vane(neck, a+.12*d, a+v(-.169, -.162)+.249*d, .086, d, mane, fur, FUR, .51)
        bat_wings(m, elite)
        scorpion(m, elite)


def eye(m, elite):
    # The crown, jaw and pupil track a common aiming pivot. Outer stalks fan
    # apart as the central eye fires and the hanging limbs carry the stride.
    p = v(0, .799)
    plate = INK if elite else SLATE
    neck = m.bone('Neck', 0, p-.168*Y)
    skull = m.bone('Skull', neck, p)
    head = m.bone('Gaze', skull, p)
    m.loft(head, PLATE, [(p-.321*Y, .149, .194), (p-.252*Y, .249, .273),
                         (p-.128*Y, .308, .324), (p+.036*Y, .338, .357),
                         (p+.194*Y, .278, .319), (p+.303*Y, .192, .222, plate),
                         (p+.341*Y, .11, .126, plate)], 14)
    for i in range(13):
        d = v(cos(tau*i/13), 0, sin(tau*i/13))
        a = p+.289*Y+.121*d
        b = p+.066*Y+.364*d
        m.vane(head, a, b, .114, d, plate, SLATE, METAL, .58)
        if elite:
            m.vane(head, a+.032*d, b+.025*d, .013, d, VIOLET, IRIS, LIGHT, .58)
    # The pupil is tall and vertical. Each exposed layer is sunk into its socket.
    for offset, colour, radii, finish in [(.287, INK, (.098, .213, .237), METAL),
                                         (.346, '75439b', (.069, .172, .193), CLOTH),
                                         (.381, IRIS, (.052, .155, .127), LIGHT),
                                         (.419, INK, (.019, .137, .034), CLOTH)]:
        m.oval(head, colour, p+v(offset, .045), radii, 12, finish)
    m.oval(head, PALE, p+v(.431, .097, .035), (.018, .029, .021), 6, LIGHT)
    muzzle(m, head, p+v(.444, .045))
    jaw = m.bone('Jaw', head, p+v(.1, -.188))
    m.oval(head, MOUTH, p+v(.233, -.19), (.1, .086, .249), 11)
    m.oval(jaw, plate, p+v(.176, -.261), (.162, .101, .241), 11)
    for s in SIDES:
        curve(m, head, plate, [p+v(.375, .137), p+v(.342, .216, .143*s),
                               p+v(.223, .199, .281*s), p+v(.106, .071, .334*s)],
              [.044, .073, .059, .027], 8, METAL, EDGE)
        for i in range(8):
            a = p+v(.337-.0012*i*i, -.125-.002*i, s*(.015+.028*i))
            m.spike(head, BONE, a, a+v(-.009, -.067-.031*(i % 3 == 0)-.027*elite), .015, CLOTH)
            m.spike(jaw, IVORY, a-.111*Y, a+v(.009, -.063, s*.008), .013, CLOTH)
        if elite:
            for i in range(3):
                a = p+v(.326-.027*i, .224, s*(.063+.081*i))
                m.spike(head, SLATE, a, a+v(-.029, .104+.044*i, .061*s), .039)
    count = 8 if elite else 5
    for i in range(count):
        theta = tau*i/count
        d = v(cos(theta), 0, sin(theta))
        a = p+.213*Y+.194*d
        b = a+d*(.281 if elite else .178)+Y*(.301+.119*sin(3*theta)+.047*elite)
        stalk = m.bone('Pulse', head, a, 1 if d[2] >= 0 else -1, str(i))
        curve(m, stalk, plate, [a, a+.181*Y+.051*d, b+v(-.062, -.055), b],
              [.051, .041, .023, .034], 6, end=VIOLET)
        m.oval(stalk, INK, b, (.069, .086, .074), 7)
        m.oval(stalk, IRIS, b+.048*X, (.034, .054, .047), 6, LIGHT)
        m.oval(stalk, INK, b+.078*X, (.009, .036, .01), 5)
    count = 16 if elite else 11
    for i in range(count):
        d = v(cos(tau*i/count), 0, sin(tau*i/count))
        a = p+.177*d-.241*Y
        b = a+v(-.112, -.239)+(.076+.046*sin(i))*d
        c = b+v(-.094+.152*sin(i), -.232+.07*cos(i), .082*cos(i))
        tendril = m.bone('Thigh', head, a, 1 if i % 2 else -1, str(i))
        curve(m, tendril, INK, [a, .5*(a+b)+.071*d, b, .5*(b+c)-.091*d, c],
              [.057, .044, .029, .017, .002], 6, TEAM if i % 5 == 0 else CLOTH, VIOLET)


def horror(m, elite):
    chest = m.bone('Spine', 0, v(-.033, .529))
    m.loft(chest, INK, [(v(-.038, .396), .105, .151, INK, 0), (v(-.021, .565), .093, .136, PLATE),
                        (v(-.062, .737), .093, .094), (v(-.077, .906), .127, .184, PLATE),
                        (v(-.061, 1.037), .173, .249, SLATE), (v(-.057, 1.111), .137, .159)], 12)
    m.tube(chest, SLATE, v(-.049, 1.032), v(.095, 1.187), .105, .081, 9)
    p = v(.129, 1.189)
    head = m.bone('Skull', chest, p-.086*X)
    m.loft(head, '697992', [(p+v(.064, -.136), .028, .041, SLATE),
                             (p+v(.034, -.083), .081, .087),
                             (p+.022*Y, .128, .119),
                             (p+v(-.031, .105), .099, .093, SLATE),
                             (p+v(-.044, .131), .038, .052, INK)], 12)
    count = 18 if elite else 11
    for i in range(count):
        d = v(0, cos(tau*i/count), sin(tau*i/count))
        a = p-.059*X+.083*d
        plume = m.bone('Plume', head, a, label=str(i))
        curve(m, plume, INK, [a, a+v(-.102, .058)+.056*d,
                              a+v(-.269, .026)+(.172 if elite else .078)*d,
                              a+v(-.391, -.048+.099*cos(i))+.091*d,
                              a+v(-.596 if elite else -.479, -.003+.103*sin(i))+.157*d],
              [.031, .033, .024, .015, .001], 5, end=VIOLET)
    m.oval(chest, VIOLET, v(.091, .964), (.059, .129, .064), 9, LIGHT)
    m.vane(chest, v(.155, .855), v(.148, 1.078), .056 if elite else .026, X, IRIS, PALE, LIGHT)
    for s in SIDES:
        side = s*Z
        for i in range(6):
            a = v(.037+.014*i, .686+.055*i)
            b = v(-.093, .762+.061*i, s*(.106+.022*i))
            curve(m, chest, SLATE, [a, .5*(a+b)+.043*X, b, b-.069*X],
                  [.014, .03, .019, .009], 7, METAL if elite else CLOTH)
            m.vane(chest, a+.022*Y, b+.022*Y, .012, X+s*Z, IRIS, VIOLET, LIGHT, .64)
            if elite:
                m.vane(chest, a, b+v(-.113, .106, .052*s), .059, X+side, INK, PLATE, METAL, .83)
        root = v(-.058, 1.008, s*.226)
        elbow = v(-.085, .722, s*.329)
        wrist = v(.207, .512, s*.381)
        arm = m.bone('UpperArm', chest, root, s)
        fore = m.bone('Elbow', arm, elbow, s)
        hand = m.bone('Sword', fore, wrist, s)
        m.oval(arm, SLATE, root, (.117, .109, .091), 9)
        m.tube(arm, PLATE, root, elbow, .089, .052, 8)
        m.tube(fore, INK, elbow, wrist, .084, .046, 8)
        m.tube(arm, VIOLET, root-.064*Y, root-.103*Y, .089, .081, 8, TEAM)
        for i in range(5):
            a = root+v(.05-.022*i, .051, .066*s)
            b = a+v(-.138-.049*i, .119-.046*i, .096*s)
            m.vane(arm, a, b, .071 if elite else .031, side, SLATE, INK, METAL, .76)
        if elite:
            d = direction(-.499)
            u = np.cross(Z, d)
            end = wrist+.468*d+.167*u
            m.loft(hand, INK, [(wrist-.101*d, .068, .044), (wrist+.091*d, .108, .051),
                               (wrist+.301*d+.052*u, .079, .023), (end, .003, .002, IRIS)], 6, METAL, d, u)
            curve(m, hand, VIOLET, [wrist-.07*u, wrist+.091*d-.106*u, wrist+.301*d-.027*u, end],
                  [.009, .017, .011, .001], 5, LIGHT, IRIS)
        else:
            m.oval(hand, INK, wrist, (.098, .119, .061), 8)
            for i in range(4):
                a = wrist+v(.061-.028*i, -.043, .031*(i-2))
                curve(m, hand, INK, [a, a+v(.114-.019*i, -.093), a+v(.127-.023*i, -.203),
                                     a+v(.073-.018*i, -.259)], [.029, .024, .017, .001], 6, end=SLATE)
        hip = v(-.041, .474, s*.099)
        knee = v(.071+.091*s, .307, .139*s)
        foot = v(-.074+.15*s, .061, .165*s)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        m.tube(thigh, INK, hip, knee, .091, .061, 8)
        m.tube(shin, INK, knee, foot, .072, .043, 8)
        m.oval(shin, INK, foot+.059*X, (.153, .076, .081), 8)
        for i in range(7):
            a = hip+v(.017*i-.084, -.036*i, s*.029)
            curve(m, thigh, PLATE, [a, a+v(-.112, -.083, s*.06), a+v(-.133-.026*i, -.164),
                                    a+v(-.308-.019*i, -.181+.058*cos(i), .113*sin(i))],
                  [.047, .035, .019, .001], 5, end=INK)
            m.vane(shin, foot+v(.066, .028*i), foot+v(-.176, .036*i, s*.105),
                   .034, side, INK, PLATE, bend=.71)


PAIRS = (
    (reptile, 1.23, 'troglodyte', 'deep-troglodyte'),
    (scout, 1.5, 'scout', 'stalker'),
    (medusa, 1.57, 'medusa', 'putrid-medusa'),
    (minotaur, 2.26, 'minotaur', 'minotaur-guard'),
    (raider, 2.14, 'dark-raider', 'grim-raider'),
    (witch, 1.54, 'shadow-mistress', 'shadow-matriarch'),
    (cat, 2.15, 'manticore', 'scorpicore'),
    (eye, 1.98, 'spectator', 'beholder'),
    (horror, 2.61, 'shadow-horror', 'shadow-reaper'),
    (cat, 1.68, 'jungle-horror', 'jungle-terror'),
)


def model(name):
    for build, metres, base, upgrade in PAIRS:
        if name in (base, upgrade):
            m = Skin(name, metres)
            build(m, name == upgrade)
            return m
    raise KeyError(name)
