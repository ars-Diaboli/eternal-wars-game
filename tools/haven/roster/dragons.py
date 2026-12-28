"""Four-footed drakes, great dragons, butterfly wings and articulated dead wyverns."""
from math import sin, cos, pi

import numpy as np

from skin import (CLOTH, LIGHT, METAL, TEAM, SIDES, X, Y, Z, Skin, blend, unit, v)

# Dorsal scales, belly, horn and claw, wing membrane, eye.
PAINT = {
    'red':    ('aa3024', 'e3843b', '35232a', '772331', 'ff9e23'),
    'green':  ('38794e', 'b2bc64', 'e4d7a1', '285043', 'e2fc3a'),
    'azure':  ('2463af', '8fc6ed', 'dcf8ff', '325198', '6ce6fa'),
    'gold':   ('cf8a21', 'ffe394', 'fff1ad', 'b45e20', 'ffdd58'),
    'black':  ('282635', '534c66', 'a4adca', '171828', 'b152f2'),
    'dragonyte': ('555b60', 'b9a784', 'aba9a4', '363539', 'ffad38'),
    'faerie': ('563082', 'c071c1', 'bc85e3', '341653', 'eeadff'),
    'bone':   ('d1b993', '81725e', 'f1e4cd', '564747', '25eadf'),
    'ghost':  ('92cecc', '52818e', 'dcfbf7', '367479', '52ffff'),
    'lich':   ('716872', '39303f', 'bbb39a', '312438', '21fced'),
}
DEAD = ('bone', 'ghost', 'lich')


def model(name):
    kind = name.split('-')[0]
    m = Skin(name, 2.15 if kind == 'dragonyte' else 1.55 if kind == 'faerie' else 3.2)
    hide, belly, horn, web, eye = PAINT[kind]
    dead = kind in DEAD
    # Back, shoulder girdle, hip and tail form a continuous descending arc.
    if dead:
        m.tube(0, hide, v(-.40, .524), v(.24, .67), .064, .071, 8)
        m.tube(0, belly, v(-.24, .39), v(.239, .473), .041, .05)
        for i in range(8):
            x = -.245+i*.062
            spine = v(x, .598+.195*x)
            m.oval(0, horn, spine, (.041, .077, .081))
            for s in SIDES:
                width = .20-.059*cos(pi*i/7)
                side = v(x-.046, .486+.14*x, s*width)
                m.tube(0, hide, spine, side, .032, .022, 5)
                m.tube(0, hide, side, v(x, .416+.18*x), .022, .016, 5)
        m.oval(0, eye, v(.055, .51), (.115, .142, .14), 8, LIGHT)
        if kind == 'lich':
            for s in SIDES:
                for i in range(6):
                    a = v(.17-.08*i, .66-.015*i, .085*s)
                    m.vane(0, a, a+v(-.22, -.39+.054*(i%3), s*.215), .105, Z*s, web, belly, bend=.6)
                m.sun(0, v(.107, .542, s*.246), Z*s, .079)
    else:
        start = len(m.xyz)
        m.loft(0, hide, [(v(-.474, .482), .125, .129), (v(-.33, .473), .206, .224),
                         (v(-.155, .475), .175, .194), (v(.044, .504), .233, .236),
                         (v(.187, .536), .237, .263), (v(.31, .586), .143, .166)],
               14, axis=X, across=Y)
        for i in range(start, len(m.xyz)):
            m.finish[i] = (CLOTH, 1)
        for i in range(7):
            x = -.23 + .08*i
            m.oval(0, belly, v(x, .324+.018*i, 0), (.093, .074, .146+i*.005), 8)
        for s in SIDES:
            for j in range(2):
                for i in range(6):
                    a = v(.225-.079*i, .593+j*.056-.02*i, (.248-.031*j-.011*i)*s)
                    m.vane(0, a, a+v(-.133, -.027, .004*s), .056, s*Z, hide, belly, bend=.4)
    for i in range(8):
        x = -.42+i*.08
        a = v(x, .69+x*.31 - (.05 if dead else .01))
        m.vane(0, a-.042*X, a+v(-.091, (.178 if kind == 'dragonyte' else .102)+i*.005),
               .066 if kind == 'dragonyte' else .043, Z, hide, horn, METAL)
    tail(m, kind)
    for s in SIDES:
        legs(m, kind, s)
        if kind == 'faerie':
            butterfly(m, s)
        elif kind != 'dragonyte':
            wing(m, kind, s)
    for s in SIDES if kind == 'lich' else (0,):
        head(m, kind, s)
    return m


def tail(m, kind):
    hide, belly, horn, web, eye = PAINT[kind]
    parent = 0
    base = v(-.32, .5)
    points = [v(-.57, .41, -.053), v(-.785, .268, -.115),
              v(-.964, .218, -.072), v(-1.095, .256, .044), v(-1.154, .378, .156)]
    wide = .081 if kind in DEAD else .175
    for i, end in enumerate(points):
        b = m.bone('Tail', parent, base, 0, 'base') if i == 0 else parent
        if i == 2:
            b = m.bone('Train', b, base, 1, 'tip')
        r, u = wide*(1-i*.17), wide*(.83-i*.17)
        m.tube(b, hide, base, end, r, u, 9)
        m.oval(b, belly if kind in DEAD else hide, end, (u*1.12, u*1.14, u*1.12), 7)
        for t in (.15, .55):
            p = (1-t)*base+t*end + Y*r*.84
            m.vane(b, p, p+v(-.088, .081+.35*r), .051-i*.005, Z, hide, horn, METAL)
        base, parent = end, b
    m.vane(parent, base+v(.029, -.066, -.052), base+v(-.083, .219, .055),
           .084, Z, hide, horn if kind != 'ghost' else eye, METAL)


def legs(m, kind, s):
    hide, belly, horn, web, eye = PAINT[kind]
    dead = kind in DEAD
    for front in (False, True):
        # The leading claw and trailing hock begin on opposite diagonals.
        x = .18 if front else -.31
        z = s*(.164 if dead else .185)
        hip = v(x, .564 if front else .47, z*.81)
        knee = v(x+(-.084 if front else .114), .29, z*1.25)
        ankle = v(x+(.06 if front else -.091)+.061*s, .084, z*1.32)
        leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
        shin = m.bone('Toe' if front else 'Hock', leg, knee, s)
        paw = m.bone('Hoof', shin, ankle, s, 'fore' if front else 'rear')
        if not dead:
            m.oval(leg, hide, hip, (.149, .204, .142), 10)
        m.tube(leg, hide, hip, knee, .057 if dead else .133, .055 if dead else .098, 8)
        m.oval(shin, hide, knee, (.082, .114, .087), 7)
        m.spike(shin, horn, knee-.048*X, knee+v(-.146, .071), .049)
        m.tube(shin, hide, knee, ankle, .04 if dead else .10, .032 if dead else .061, 8)
        if dead:
            m.tube(shin, belly, knee+.054*s*Z, ankle+.047*s*Z, .017, .024)
        m.oval(paw, hide, ankle+v(.026, -.021), (.108, .077, .096), 9)
        for i in (-1, 0, 1):
            toe = ankle+v(.101, -.035, .066*i)
            m.tube(paw, hide, ankle+.035*i*Z, toe, .041, .033, 6)
            m.spike(paw, horn, toe, toe+v(.096-abs(i)*.02, -.041, .034*i), .032, METAL, 6)
        if front:
            m.tube(shin, '4789a6', .32*knee+.68*ankle, .21*knee+.79*ankle, .067 if dead else .082,
                   n=8, finish=TEAM)


def head(m, kind, side):
    hide, belly, horn, web, eye = PAINT[kind]
    low = kind == 'dragonyte'
    dead = kind in DEAD
    shoulder = v(.146, .591, .09*side)
    n = m.bone('Neck', 0, shoulder, side)
    p = v(.448, .798 if low else 1.018+.082*side, .259*side)
    skull = m.bone('Skull', n, p, side)
    jaw = m.bone('Jaw', skull, p+v(.029, -.061), side)
    mid = (shoulder+p)*.5+v(.105, -.045, .072*side)
    if dead:
        for i in range(7):
            t = i/6
            a = (1-t)**2*shoulder+2*t*(1-t)*mid+t*t*p
            m.oval(n, hide, a, (.071, .078, .067), 7)
            m.spike(n, horn, a, a+v(-.127, .10), .047)
            m.tube(n, eye, a, a+v(.062, .08), .02, .014, 5, LIGHT)
    else:
        m.loft(n, hide, [(shoulder, .219, .184), (mid, .176, .158),
                         (.37*mid+.63*p, .14, .124), (p, .127, .121, hide, blend(n, skull, .4))], 12)
        for i in range(5):
            t = i/5
            a = mid*(1-t)+p*t
            m.oval(n, belly, a+(.119-.033*t)*X, (.06, .048, .112), 8)
            m.vane(n, a-.115*X, a+v(-.278, .131), .048, Z, hide, horn)
    m.loft(skull, hide, [(p-.132*X, .096, .105), (p-.028*X, .148, .155),
                          (p+.105*X, .113, .132), (p+v(.189, -.013), .07, .097),
                          (p+v(.282, -.027), .077, .105), (p+v(.346, -.044), .044, .076)],
           11, axis=X, across=Y)
    m.loft(jaw, belly, [(p+v(.006, -.096), .081, .11), (p+v(.165, -.15), .049, .095),
                         (p+v(.316, -.164), .034, .062)], 8, axis=X, across=Y)
    m.vane(jaw, p+v(.027, -.04), p+v(.302, -.132), .081, Y, web, eye, LIGHT)
    for s in SIDES:
        pupil = p+v(.101, .028, s*.124)
        m.oval(skull, '191423', pupil, (.065, .064, .025), 9)
        m.oval(skull, eye, pupil+.019*Z*s, (.044, .028, .016), 8, LIGHT)
        m.tube(skull, hide, pupil+v(.068, .02), pupil+v(-.098, .075, .011*s), .018, .051, 7)
        m.oval(skull, '241e2a', p+v(.286, .006, s*.091), (.024, .023, .017), 6)
        for i in range(5):
            fang = p+v(.123+.043*i, -.073, (.099-.005*i)*s)
            m.spike(skull, 'f2dfb6', fang, fang+v(-.012, -.063-.021*(i%2)), .017)
        for i in range(3):
            root = p+v(.131+.071*i, -.14, s*.077)
            m.spike(jaw, horn, root, root+v(.012, .055), .016)
        # Horns sweep backwards. Frost splinters and pronged crowns rise above the brow.
        horn_root = p+v(-.044, .083, .092*s)
        high = kind in ('lich', 'azure', 'black')
        bend = horn_root+v(-.121, .141 if high else .064, s*.053)
        m.tube(skull, horn, horn_root, bend, .062, .038, 8, METAL)
        m.spike(skull, horn, bend, bend+v(-.149, .182 if high else .074, s*.032), .041, METAL, 8)
        if high:
            for i in range(3):
                a = p+v(-.09+.069*i, .108, .048*s)
                m.spike(skull, horn if i else hide, a, a+v(-.057, .21-.039*i, .037*s), .048, METAL, 5)
        count = 8 if kind in ('green', 'gold') else 4
        for i in range(count):
            start = p+v(-.039, .074-.021*i, s*.108)
            d = v(-.18, .093-.036*i, s*(.092+.021*i))
            if kind in ('gold', 'faerie'):
                half = start+d*.78
                m.tube(skull, horn, start, half, .021, .011, 5, METAL)
                m.tube(skull, horn, half, half+d*.43-.083*Y, .011, .004, 5, LIGHT)
            else:
                m.vane(skull, start, start+d, .053 if kind == 'green' else .033,
                       Z*s, hide, horn, METAL)


def butterfly(m, s):
    root = v(.08, .641, s*.134)
    a = m.bone('Wing', 0, root, s)
    # Two rounded lobes with a purple rim, embedded veins and eye spots.
    for i, d in enumerate((v(-.173, .827, s*.995), v(-.975, .151, s*.59))):
        b = m.bone('Forewing', a, root, s, 'upper' if not i else 'lower')
        edge = unit(v(-.904, .397, 0) if not i else v(.14, .99, 0))
        edge = unit(edge-unit(d)*edge.dot(unit(d)))
        face = unit(np.cross(d, edge))
        width = .319 if not i else .275
        spans = [(0, .033), (.28, .53), (.6, .99), (.78, 1), (.925, .736), (1, .27)]
        m.loft(b, '612f90', [(root+t*d, w*width, w*.036, '33154c' if t > .9 else '693296')
                            for t, w in spans], 9, axis=d, across=edge)
        for f in (face, -face):
            for j in (-2, 0, 2):
                tip = root + d*.753 + edge*(width*.38*j) + f*(.036-.003*j*j)
                mid = root + d*.316 + edge*(width*.133*j) + f*.022
                m.tube(b, '31114a', root, mid, .01, .012, 4)
                m.tube(b, '31114a', mid, tip, .012, .007, 4)
                m.tube(b, '391448', tip-f*.012, tip+f*.01, .077, .062, 6)
                m.tube(b, 'd899ef', tip+f*.01, tip+f*.016, .043, .033, 5, LIGHT)


def wing(m, kind, s):
    hide, belly, horn, web, eye = PAINT[kind]
    root = v(.125, .578, s*.171)
    elbow, wrist = v(-.18, .829, s*.47), v(.005, 1.11, s*.813)
    a = m.bone('Shoulder', 0, root, s)
    b = m.bone('Wrist', a, elbow, s)
    fan = m.bone('Fan', b, wrist, s)
    m.tube(a, hide, root, elbow, .089, .061, 9)
    m.oval(b, hide, elbow, (.063, .083, .071))
    m.tube(b, hide, elbow, wrist, .061, .043, 9)
    m.spike(b, horn, wrist-.016*Y, wrist+v(.105, .144, s*.078), .05)
    # The outer fingers and the cloth between them share their exact edge weights.
    ribs = [v(-.414, 1.227, s*1.355), v(-.829, .885, s*1.205), v(-.993, .618, s*.907),
            v(-.863, .438, s*.644), v(-.51, .432, s*.32)]
    joints = [m.bone('Primary', fan, wrist, k, 'right' if s > 0 else 'left') for k in (-1, 0, 1)]
    fingers = [joints[2], joints[2], joints[1], joints[0], joints[0]]
    for i, (end, joint) in enumerate(zip(ribs, fingers)):
        mid = (end+wrist)*.5+v(-.033, .115, s*.064)
        m.tube(joint, hide, wrist, mid, .042, .028, 7)
        m.tube(joint, hide, mid, end, .028, .012, 7)
        m.spike(joint, horn, end, end+unit(end-mid)*.131, .023)
        if i == 0 or kind == 'bone':
            continue
        torn = kind in ('ghost', 'lich')
        apex = m.point(fan, wrist, hide, CLOTH)
        for k in range(6):
            t = k/5
            p = ribs[i-1]*(1-t)+end*t
            j = blend(fingers[i-1], joint, t) if fingers[i-1] != joint else joint
            arc = sin(t*pi)
            tip = p+(wrist-p)*arc*(.43 if torn and k % 2 else .16)
            centre = (p+wrist)*.5+v(-.033, .115-.08*arc, s*.064)
            u = m.point(j, centre, web, CLOTH)
            m.point(j, tip, eye if kind == 'ghost' else hide, LIGHT if kind == 'ghost' else CLOTH)
            if k:
                for tri in [(apex, u-2, u), (u-2, u-1, u), (u-1, u+1, u)]:
                    m.tris.append(tri if s > 0 else tri[::-1])
