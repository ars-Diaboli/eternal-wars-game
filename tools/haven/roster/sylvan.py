"""Sylvan. The same leaf-shaped steel and pale wood run from dancers to sky riders."""
from math import cos, sin, tau

import numpy as np

from beasts import barrel, horse_leg
from people import boot
from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT,
                  LINEN, METAL, PALE, SHADOW, SIDES, SKIN, STEEL, TEAM, WOOD,
                  X, Y, Z, Skin, blend, unit, v)


PINE, FERN, JADE, MINT = '143d34', '42834b', '19966e', '9cffe2'
SILVER, ASH, HIDE, FAIR = 'badbe7', 'deb777', '60412d', 'eab490'


def model(name):
    if name in ('moon-doe', 'unicorn', 'pegasus', 'silver-pegasus'):
        return courser(name)
    if name in ('fire-bird', 'phoenix'):
        return phoenix(name)
    if name in ('treant', 'ancient-treant'):
        return treant(name)
    return woodland(name)


def woodland(name):
    fey = name in ('pixie', 'sprite')
    goat = name in ('satyr', 'satyr-warrior')
    dance = name in ('blade-dancer', 'war-dancer')
    archer = name in ('hunter', 'arcane-archer')
    druid = name in ('druid', 'druid-elder')
    high = name in ('sprite', 'satyr-warrior', 'war-dancer', 'arcane-archer', 'druid-elder')
    m = Skin(name, .55 if fey else 1.36 if goat else 1.55)
    chest = m.bone('Spine', 0, v(0, .55))
    head = m.bone('Skull', chest, v(.02, .954))
    skin = SKIN if goat else FAIR
    trim = SILVER if archer or fey else GOLD if high else ASH
    coat = {'pixie': PINE, 'sprite': '86bad7', 'satyr': skin, 'satyr-warrior': HIDE,
            'hunter': BELT, 'arcane-archer': PINE, 'blade-dancer': '445b51',
            'war-dancer': JADE, 'druid': '53603c', 'druid-elder': PINE}[name]
    breadth = .127 if fey else .19 if goat else .16
    m.loft(chest, coat, [(v(0, .47), .107, breadth*.89, coat, 0),
                         (v(0, .621), .084, breadth*.68),
                         (v(.011, .81), .119, breadth), (v(.002, .88), .111, breadth),
                         (v(0, .933), .069, .081)], 10)
    m.tube(chest, skin, v(.017, .902), v(.028, 1.01), .061, .055, 8)
    m.loft(0, '367680', [(v(0, .516), .115, breadth*.99), (v(0, .589), .108, breadth*.87)], 10, TEAM)
    m.tube(0, trim, v(.092, .555), v(.131, .555), .043, .032, 4, METAL)
    for s in SIDES:
        if goat or fey:
            hind(m, s, goat)
        else:
            boot(m, s, False, STEEL, trim, False, dance, druid)
        if not (goat and not high):
            m.vane(chest, v(.034, .911, s*breadth*.79), v(.122, .677), .036, X, trim, coat, METAL, .86)
    if fey:
        for i in range(10):
            d = v(cos(i*tau/10), 0, sin(i*tau/10))
            m.vane(0, v(0, .57)+.08*d, v(0, .314+.07*(i % 2))+.201*d,
                   .069, d, coat, PALE if high else 'c46377', bend=.76)
        gossamer(m, chest, high)
    elif druid:
        m.loft(0, coat, [(v(0, .072), .213, .239, trim), (v(0, .092), .214, .244),
                         (v(0, .34), .189, .208), (v(0, .557), .115, .151)], 16, folds=.15)
        for s in SIDES:
            m.vane(0, v(.114, .557, .051*s), v(.224, .064, .084*s), .046, X, trim, FERN, bend=.55)
        m.loft(chest, coat, [(v(0, .739), .173, .249, trim), (v(0, .779), .171, .246),
                             (v(0, .947), .111, .123)], 12, folds=.08)
        if high:
            for i in range(13):
                d = v(cos(i*tau/13), 0, sin(i*tau/13))
                m.vane(chest, v(0, .965)+.078*d, v(0, .747)+.242*d, .076, d, BOOT, HIDE, FUR, .76)
    elif dance or archer:
        for s in SIDES:
            m.vane(0, v(0, .57, .086*s), v(-.081, .298, .181*s), .128,
                   s*Z, coat, trim, bend=.51)
        if dance and high:
            scarf = m.bone('Pennon', 0, v(-.084, .55))
            for s in SIDES:
                m.vane(scarf, v(-.069, .55), v(-.613, .47+.12*s, .178*s), .056,
                       Z, PINE, JADE, bend=.82)
    if archer or (goat or druid) and high:
        cloak = m.bone('Mantle', chest, v(-.071, .911))
        m.loft(cloak, PINE, [(v(-.303, .161), .062, .233, trim),
                             (v(-.294, .188), .069, .239), (v(-.199, .55), .083, .212),
                             (v(-.07, .914), .061, .15, FERN)], 14, folds=.19)
    face(m, head, high, goat, fey, dance, druid)
    if archer:
        bow(m, chest, high)
    else:
        for s in SIDES:
            a = v(0, .862, breadth*s*.91)
            b = v(.015+.067*s, .672, .235*s)
            h = v(.22, .637+.066*s, .274*s)
            if fey:
                b, h = v(-.058, .704, .208*s), v(.064, .606+.081*s, .349*s)
            elif druid:
                b, h = v(.12, .68, .227*s), v(.328, .759+.059*s, .249*s)
            elif dance:
                b, h = v(-.104*s, .68, .24*s), v(.135-.092*s, .564+.071*s, .344*s)
            shield = goat and high and s == -1
            kind = ('Prayer' if s == -1 else 'Relic') if druid else 'Shield' if shield else 'UpperArm'
            arm = m.bone(kind, chest, a, s)
            fore = m.bone('Elbow' if kind == 'UpperArm' else 'Forearm', arm, b, s)
            grip = m.bone('Sword' if dance or goat and s == 1 else 'Grip', fore, h, s)
            sleeve(m, arm, fore, grip, a, b, h, coat if druid else skin, trim,
                   fey or druid and s == -1, dance, high)
            if druid and s == 1:
                staff(m, grip, h, high)
            if dance:
                direction = unit(v(1, .77 if high and s < 0 else -.28, .217*s))
                sabre(m, grip, h, direction, .595 if high else .49, trim)
            if goat:
                satyr_gear(m, grip, h, s, high)
    return m


def hind(m, s, goat):
    hip = v(0, .486, .065*s)
    knee = v(.075+.064*s, .306, .081*s)
    ankle = v(.105*s-.018, .079, .102*s)
    if not goat:
        ankle += v(-.066, .118 if s == -1 else .018)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    paint = HIDE if goat else FAIR
    heel = .57*knee+.43*ankle-(.121 if goat else .019)*X
    m.tube(thigh, paint, hip+.032*Y, knee, .094 if goat else .063, .056 if goat else .038, 7)
    m.loft(shin, paint, [(ankle, .034, .03), (heel, .054, .049),
                         (knee+.025*Y, .061 if goat else .04, .044)], 7, FUR if goat else CLOTH)
    if goat:
        for i in SIDES:
            m.loft(foot, BOOT, [(ankle+v(.034, -.078, .029*i), .079, .027, SHADOW),
                                (ankle+v(.032, -.055, .029*i), .075, .029),
                                (ankle+.017*i*Z, .04, .024)], 6)
            m.vane(thigh, hip+.03*s*Z, knee+v(.022*i, -.075, .06*s), .061, s*Z, BOOT, HIDE, FUR)
    else:
        m.tube(foot, GOLD, ankle, ankle+.029*Y, .037, finish=METAL)
        m.tube(foot, FAIR, ankle, ankle+v(.071, -.077), .036, .024)


def face(m, head, high, goat, fey, dance, druid):
    centre = v(.034, 1.059)
    hair = ('8d351f' if m.name == 'hunter' else EDGE if fey else PALE if dance or druid and high
            else HIDE if goat or druid else 'ce913a')
    hide = (IVORY if high else '344443') if dance else SKIN if goat else FAIR
    m.loft(head, hide, [(centre+v(.037, -.103), .046, .044),
                        (centre+v(.017, -.058), .079, .077),
                        (centre+.025*Y, .102, .093), (centre+.087*Y, .081, .071)], 10)
    m.spike(head, hide, centre+.092*X, centre+v(.131, -.026), .023, CLOTH, 4)
    m.oval(head, hair, centre+v(-.026, .067), (.126, .078, .099), 9, FUR)
    if not dance:
        m.tube(head, '823e33', centre+v(.098, -.056, -.02), centre+v(.098, -.056, .02), .005, n=4)
    for s in SIDES:
        m.vane(head, centre+v(.02, -.034, .073*s), centre+v(-.058, .061, .193*s),
               .03, X, hide, FAIR)
        eye = centre+v(.096, .001, .039*s)
        m.oval(head, SHADOW, eye, (.011, .017, .029), 6)
        m.oval(head, MINT if dance else JADE, eye+.008*X, (.007, .01, .012), 5, LIGHT)
        m.tube(head, GOLD if dance and high else SHADOW, eye+v(.007, .009, -.026*s),
               eye+v(-.022, .026, .036*s), .009, n=4)
        m.vane(head, centre+v(.046, .095, .041*s), centre+v(-.093, -.121, .084*s),
               .057, Z*s, hair, hair, FUR, .47)
        if dance and high:
            m.vane(head, eye+v(.009, -.014), centre+v(.087, -.091), .014, X, GOLD, GOLD, METAL)
        if goat:
            horn = centre+v(.039, .074, .063*s)
            for i in range(6 if high else 4):
                a = .89*(i+1)
                end = centre+v(-.039+.101*cos(a), .056+.097*sin(a), (.088+.018*i)*s)
                m.tube(head, GOLD if high and i >= 4 else LINEN, horn, end,
                       .054-.007*i, .049-.007*i, 6, METAL)
                horn = end
        if druid and high:
            antler(m, head, centre+v(0, .086, .071*s), s, ASH, False)
    if m.name in ('hunter', 'druid'):
        m.loft(head, PINE, [(v(-.211, 1.008), .037, .042), (v(-.045, 1.047), .153, .136),
                            (v(.079, 1.091), .137, .122, FERN)], 10, axis=X, across=Y)
        if not druid:
            for i in range(8):
                m.oval(head, hair, v(.064+.014*(-1)**i, 1.047-i*.042, .118+.009*i),
                       (.038, .049, .029), 5, FUR)
    if goat or druid:
        beard = centre+v(.069, -.056)
        for i in range(-2, 3):
            end = beard+v(.07, -.144-.089*high+.036*abs(i), .024*i)
            m.vane(head, beard+.033*i*Z+.024*Y, end, .049, X, hair, hair, FUR, .64)
        if high:
            m.tube(head, GOLD, beard+v(.061, -.135), beard+v(.066, -.158), .049, .042, 7, METAL)
    else:
        root = centre+v(-.087, .069)
        lock = m.bone('Plume', head, root)
        if m.name != 'hunter':
            for i in range(-3, 4):
                m.vane(lock, root+.019*i*Z+.028*X, root+v(-.351 if dance else -.186,
                       -.294+.012*i, .047*i), .061, Z, hair, IVORY, FUR, .56)
        if fey and high:
            for i in range(-3, 4):
                p = centre+v(.099*cos(.43*i), .093, .099*sin(.43*i))
                m.oval(head, PALE, p, (.026, .033, .031), 5)
                m.spike(head, GOLD, p, p+.034*X, .014)


def sleeve(m, arm, fore, grip, a, b, hand, cloth, trim, open_palm, dance, high):
    s = 1 if a[2] > 0 else -1
    gossamer = m.name in ('pixie', 'sprite')
    width = .036 if gossamer else .061
    m.oval(arm, cloth, a, (width, width*1.25, width), 6)
    m.tube(arm, cloth, a, b, width, width*.76, 7, tip=blend(arm, fore, .55))
    m.oval(fore, cloth, b, (width*.74, width, width*.78), 6)
    if dance:
        for i in range(3):
            root = a+(.12+i*.21)*(b-a)+s*Z*.051
            m.vane(arm, root-.035*Y, root+v(.054, .05), .022, Z*s,
                   PINE, MINT if high else JADE, LIGHT if high else CLOTH)
    if m.name in ('arcane-archer', 'satyr-warrior'):
        mat = SILVER if m.name == 'arcane-archer' else BRONZE
        for i in range(-1, 2):
            m.vane(arm, a+v(.043*i, .066, -.043*s), a+v(.127*i-.069, -.065, .134*s),
                   .069, Y+Z*s, mat, trim, METAL, .77)
    wrist = b+(hand-b)*.8
    m.tube(fore, cloth if gossamer else HIDE, b, hand, width*.86, width*.52, 7, tip=grip)
    m.tube(fore, trim, wrist, wrist+.074*(hand-b), width*.73, width*.74, 6, METAL, tip=grip)
    paint = FAIR if open_palm else BOOT if cloth not in (SKIN, FAIR) else cloth
    m.oval(grip, paint, hand, (.041, .047 if gossamer else .066, .038), 6)
    if open_palm:
        for i in range(-1, 3):
            m.tube(grip, paint, hand+v(.019, .008*i), hand+v(.092-.007*abs(i), .024*i),
                   .012, .008, 4)
        m.tube(grip, paint, hand, hand+v(.022, .069, -.03*s), .016, .009, 4)
    else:
        m.tube(grip, paint, hand+v(.029, 0), hand+v(.033, .045, -.017*s), .019, n=5)


def sabre(m, grip, hand, axis, length, trim):
    # Tapered cross-section. The inlaid spine follows the blade's recurved cutting edge.
    up = unit(np.cross(Z, axis))
    hilt = hand+.099*axis
    m.tube(grip, BOOT, hand-.105*axis, hilt, .022, n=6)
    m.tube(grip, trim, hand-.121*axis, hand-.086*axis, .027, .031, 6, METAL)
    m.tube(grip, trim, hilt-.089*up, hilt+.089*up, .013, .018, 6, METAL)
    m.oval(grip, JADE, hilt, (.041, .041, .039), 6, METAL)
    m.loft(grip, SILVER, [(hilt, .033, .012), (hilt+axis*length*.44, .03, .014),
                          (hilt+axis*length*.79+up*.039, .035, .012, PALE),
                          (hilt+axis*length*.935+up*.092, .021, .009, PALE),
                          (hilt+axis*length+up*.156, .002, .003, IVORY)],
           4, METAL, axis, up)
    if trim == GOLD:
        for s in SIDES:
            m.vane(grip, hilt+.013*s*Z, hilt+axis*length*.81+up*.03+s*.015*Z, .011,
                   Z*s, GOLD, EDGE, METAL)


def satyr_gear(m, grip, h, s, high):
    if s == -1:
        if high:
            normal = unit(X-.41*Z)
            mid = h+.088*normal
            m.tube(grip, BRONZE, h+.048*normal, mid, .19, .201, 12, METAL)
            m.tube(grip, WOOD, mid, mid+.024*normal, .18, .169, 12)
            m.tube(grip, GOLD, mid, mid+.062*normal, .081, .046, 8, METAL)
            for i in range(8):
                d = Y*cos(tau*i/8)+np.cross(normal, Y)*sin(tau*i/8)
                m.spike(grip, BRONZE, mid+.025*normal+.13*d, mid+.039*normal+.13*d, .018)
        return
    axis = unit(.47*X+Y)
    end = h+axis*(.32 if high else .233)
    m.tube(grip, HIDE, h-.137*axis, end, .026, .036)
    if high:
        m.tube(grip, GOLD, end-.072*axis, end+.038*axis, .043, .048, 7, METAL)
        bend = end+v(.157, .179)
        m.loft(grip, BRONZE, [(end, .046, .022), (end+v(.051, .133), .078, .019),
                              (bend, .071, .018, GOLD), (bend+v(.111, -.031), .043, .015, GOLD),
                              (bend+v(.19, -.166), .002, .003, EDGE)], 6, METAL, X, Y)
        m.tube(grip, GOLD, h-.144*axis, h-.118*axis, .031, finish=METAL)
    else:
        m.loft(grip, WOOD, [(end-.109*axis, .043, .041), (end, .069, .067),
                            (end+.132*axis, .092, .098), (end+.189*axis, .067, .069, LINEN)],
               8, CLOTH, axis, Z, .119)
        for i in range(6):
            d = Z*cos(i*tau/6)+np.cross(axis, Z)*sin(i*tau/6)
            knot = end+axis*(.031+.087*(i % 2))
            m.tube(grip, HIDE, knot+.043*d, knot+.118*d, .044, .017, 5)


def bow(m, chest, high):
    origin = v(0, .875)
    axis = v(cos(.48), -sin(.48))
    up = np.cross(Z, axis)
    centre = origin+.529*axis
    string = centre-.208*axis
    bow = m.bone('Bow', chest, origin)
    nock = m.bone('Nock', bow, string)
    for s in SIDES:
        a = origin+.158*s*Z
        b = a+v(.047, -.209, .072) if s == 1 else (a+centre)*.5+v(0, -.048, -.041)
        hand = string+.028*Z if s == 1 else centre-.045*up
        arm = m.bone('DrawArm' if s == 1 else 'Support', chest if s == 1 else bow, a, s)
        fore = m.bone('Forearm', arm, b, s)
        wrist = m.bone('Grip', nock if s == 1 else fore, hand, s)
        sleeve(m, arm, fore, wrist, a, b, hand, PINE, SILVER if high else ASH, False, False, high)
        curve = centre+up*s*(.302 if high else .234)
        bend = curve+.225*s*up-.146*axis
        tip = bend+.082*s*up+.019*axis
        trim = SILVER if high else IVORY
        m.loft(bow, BOOT, [(centre, .023, .017), (curve+.021*axis, .029, .023),
                           (bend, .017, .014, trim), (tip, .011, .011, trim)], 6,
               METAL if high else CLOTH, up*s, axis)
        m.tube(bow, trim, curve+.021*axis, curve+.021*axis+.026*s*up, .029, .028, 6, METAL)
        m.tube(bow, LINEN, tip, string, .005, n=4, tip=nock)
    m.tube(bow, HIDE, centre-.102*up, centre+.044*up, .028, n=7)
    muzzle = centre+.037*axis+.03*up
    m.bone('Grip', bow, muzzle, label='muzzle')
    if high:
        m.vane(bow, muzzle-.059*axis, muzzle+.046*axis, .031, Z, JADE, MINT, LIGHT)
    base, lip = v(-.079, .385, .181), v(-.274, .712, .193)
    m.tube(0, HIDE, base, lip, .052, .063, 8)
    m.tube(0, trim, lip-.017*Y, lip+.011*Y, .076, .075, 7, METAL)
    for i in range(-2, 3):
        d = unit(v(-.66+i*.172, 1, (i % 2)*.24))
        root = lip+v(i*.019, -.027, .012*(-1)**i)
        tail = root+d*(.237-.016*i)
        m.tube(0, WOOD, root, tail, .008, n=4)
        m.vane(0, tail-.119*d, tail+.019*d, .021, Z, JADE, PALE if high else ASH)


def staff(m, grip, hand, high):
    axis = unit(v(.127, 1))
    crown = hand+(.558 if high else .424)*axis
    tip = crown+(.103 if high else .08)*axis
    m.tube(grip, IVORY if high else WOOD, hand-.784*axis, crown, .024, .031, 8)
    m.tube(grip, GOLD if high else HIDE, crown-.083*axis, crown, .039, .05, 7, METAL)
    width = .081 if high else .052
    m.loft(grip, 'e2ffff' if high else MINT, [(crown, .017, .018, JADE),
                                            (tip, width, width), (tip+1.6*width*axis, .005, .006)],
           6, LIGHT, axis, Z)
    m.bone('Grip', grip, tip, label='muzzle')
    if high:
        for i in range(5):
            d = X*cos(tau*i/5)+Z*sin(tau*i/5)
            corner = tip+.131*d
            m.vane(grip, crown-.046*Y, corner+.041*Y, .036, d, GOLD, IVORY, METAL, .62)
            m.spike(grip, PALE, corner, tip+.151*Y+.086*d, .014, LIGHT)


def gossamer(m, chest, high):
    # Two ridged, closed membranes per side. Raised in bind pose leaving the hands clear.
    for s in SIDES:
        root = v(-.078, .838, .066*s)
        wing = m.bone('HaloWing', chest, root, s)
        lower = m.bone('Forewing', wing, root, s)
        for upper in (True, False):
            joint = wing if upper else lower
            axis = v(-.54, .747, .445*s) if upper else v(-.583, -.493, .313*s)
            axis *= 1.13 if high else 1
            width = .246 if high else .117
            normal = unit(np.cross(axis, v(.7, 0, -.35*s)))
            across = unit(np.cross(normal, axis))
            panel = '7673c4' if high else JADE
            edge = '2a315d' if high else GOLD
            m.loft(joint, panel, [(root, .026, .022, edge),
                                  (root+.423*axis, width*.84, .038, '4c4e92' if high else PINE),
                                  (root+.753*axis, width, .027),
                                  (root+.942*axis, width*.51, .013, SILVER if high else MINT),
                                  (root+axis, .016, .006, edge)], 6, METAL, axis, across)
            for i in range(-2, 3):
                turn = root+.747*axis+i*.494*width*across
                end = root+.98*axis+i*.066*width*across
                m.tube(joint, edge, root, turn, .012, .008, 4, METAL)
                m.tube(joint, edge, turn, end, .009, .005, 4, METAL)
                if high and i % 2:
                    p = turn+.027*axis
                    m.tube(joint, GOLD, p-.032*normal, p+.032*normal, .037, n=6, finish=METAL)
                    m.tube(joint, '403c77', p-.038*normal, p+.038*normal, .023, n=5)


def antler(m, head, base, s, colour, moon):
    p = base
    for i, (x, y, z) in enumerate(((.009, .088, .078), (-.036, .168, .151),
                                    (-.057, .249, .161), (-.016, .326, .113), (.024, .376, .045))):
        scale = 1 if moon else .698
        q = base+scale*v(x, y, z*s)
        m.tube(head, colour, p, q, .026-.004*i, .022-.004*i, 6, LIGHT if moon else CLOTH)
        if i in (1, 2, 3):
            m.spike(head, PALE if moon else IVORY, p, p+scale*v(.128-.024*i, .128, -.012*i*s),
                    .016, LIGHT if moon else CLOTH)
        p = q


def courser(name):
    deer = name == 'moon-doe'
    mounted = name in ('pegasus', 'silver-pegasus')
    silver = name == 'silver-pegasus'
    coat = '8fc3eb' if deer else 'eff5ff' if silver else 'f7f0dc'
    m = Skin(name, 1.63 if deer else 1.94)
    if deer:
        barrel(m, coat, [(-.434, .567, .061, .082), (-.344, .55, .141, .132),
                         (-.178, .549, .111, .123), (.108, .513, .157, .141),
                         (.222, .516, .162, .149), (.323, .533, .087, .09)])
    else:
        barrel(m, coat, [(-.457, .53, .082, .098), (-.357, .52, .181, .16),
                         (-.22, .506, .159, .143), (.039, .489, .19, .179),
                         (.217, .51, .191, .188), (.326, .513, .12, .108)])
    for s in SIDES:
        for front in (False, True):
            if deer:
                doe_leg(m, coat, front, s)
            else:
                horse_leg(m, coat, s, front, silver)
    tail = m.bone('Tail', 0, v(-.403, .623))
    for i in range(-4, 5):
        root = v(-.396, .631, .012*i)
        end = root+v(-.197, .112, .013*i) if deer else root+v(-.15-.018*cos(i), -.397+.009*i, .019*i)
        m.vane(tail, root, end, .057, Z, STEEL if mounted else SILVER, PALE, FUR, .46)
    neck = m.bone('Neck' if mounted else 'Ram', 0, v(.226, .534))
    width = .77 if deer else 1
    m.loft(neck, coat, [(v(.202, .423), .101, .097, coat, 0), (v(.228, .569), .173, .156),
                        (v(.264, .722), .164*width, .132*width),
                        (v(.324, .868), .141*width, .116*width),
                        (v(.404, .957), .092*width, .085*width, SILVER if deer else coat)],
           12, FUR)
    if not deer:
        for i in range(12):
            start = v(.41-.027*i, .988-.029*i, .011*cos(i))
            m.vane(neck, start, start+v(-.199, -.064, .034*sin(i)),
                   .05, Z, IVORY if mounted else PALE, STEEL if silver else SILVER, FUR, .42)
    head = m.bone('Rein', neck, v(.399, .931))
    nose = v(.621, .819) if deer else v(.622, .741)
    eye = v(.492, .925)
    m.loft(head, coat, [(v(.351, .947), .077, .081), (v(.422, .935), .118*width, .114*width),
                        (eye, .102*width, .093*width), ((eye+nose)/2, .068*width, .069*width),
                        (nose, .071*width, .073*width, '668399' if deer else 'a19092'),
                        (nose+v(.029, -.033), .047*width, .052*width, DARK)],
           10, FUR, X-Y, Z)
    jaw = m.bone('Jaw', head, v(.434, .862))
    m.tube(jaw, coat, v(.411, .87), nose+v(-.023, -.055), .071*width, .046*width, 8, FUR)
    for s in SIDES:
        ear = v(.397, .976, .057*s)
        apex = ear+v(-.063, .105, .173*s) if deer else ear+v(.024, .128, .039*s)
        m.vane(head, ear, apex, .056 if deer else .036, X, coat, PALE, FUR, .38)
        m.vane(head, ear+.022*X, apex+.057*(ear-apex), .03 if deer else .018,
               X, STEEL if deer else 'be9390', IVORY, FUR, .34)
        p = eye+v(.006, 0, s*.098*width)
        m.oval(head, SHADOW, p, (.029, .034 if deer else .027, .015), 7)
        m.oval(head, PALE, p+v(.009, .008, .013*s), (.009, .009, .005), 5, LIGHT)
        m.oval(head, SHADOW, nose+v(.04, .011, .046*s*width), (.017, .024, .016), 6)
        if mounted:
            m.tube(head, HIDE, ear, nose+.071*s*Z, .013)
            m.tube(head, SILVER if silver else ASH, nose+s*.059*Z, nose+s*.09*Z, .022, n=6, finish=METAL)
        elif deer:
            antler(m, head, ear+.047*X, s, SILVER, True)
            m.vane(head, v(.55, .956), v(.522, 1.036, .064*s), .021, X, PALE, PALE, LIGHT, .33)
            for i in range(7):
                p = v(.166-i*.068, .56+.07*cos(i), s*(.138+.026*cos(i)))
                m.vane(0, p, p+v(-.476+.021*i, .111*sin(i), .085*s),
                       .022, s*Z, SILVER, PALE, TEAM if i == 3 else LIGHT, .6)
        else:
            m.vane(neck, v(.373, .954, .055*s), v(.062, .709, .104*s), .039, Z*s, SILVER, PALE, TEAM)
        if not silver:
            for i in range(3 if deer else 5):
                p = v(-.25-.031*i, .535+.058*sin(i*2), (.122 if deer else .152)*s)
                m.oval(0, PALE if deer else 'cdd0cf', p, (.027, .028, .016), 6, LIGHT if deer else FUR)
    if name == 'unicorn':
        base = v(.507, .989)
        axis = unit(v(.672, 1))
        m.spike(head, EDGE, base, base+.436*axis, .042, METAL, 9)
        point = base+Z*.038
        for i in range(1, 28):
            q = base+i*.015*axis+(.038-.0013*i)*(Z*cos(i)+np.cross(axis, Z)*sin(i))
            m.tube(head, GOLD, point, q, .009-i*.0002, .008-i*.0002, 4, METAL)
            point = q
    if mounted:
        m.tube(head, HIDE, nose, nose+v(-.024, .032), .079, .079, 9)
        rider(m, head, nose, silver)
        plumage(m, True, silver)
    return m


def doe_leg(m, coat, front, s):
    hip = v(.228 if front else -.31, .534, s*.087)
    knee = v(.229-.062*s if front else -.388+.032*s, .264, .109*s)
    ankle = knee+v(-.017*s if front else .044+.041*s, -.203)
    leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
    hock = m.bone('Hoof' if front else 'Hock', leg, knee, s)
    m.loft(leg, coat, [(knee, .029, .034), ((hip+knee)/2+(-.042 if front else .078)*X, .056, .054),
                       (hip, .11, .069), (hip+.091*Y, .056, .047)], 8, FUR)
    m.oval(hock, SILVER, knee, (.038, .046, .036), 7)
    m.tube(hock, coat, knee, ankle, .027, .019, 7)
    m.oval(hock, PALE, ankle, (.028, .038, .026), 7)
    for i in SIDES:
        base = ankle+v(.029, -.059, .019*i)
        m.loft(hock, SILVER, [(base, .048, .017), (base+.017*Y, .05, .016),
                              (ankle+.009*i*Z, .024, .012, PALE)], 6, LIGHT)


def rider(m, bridle, nose, silver):
    seat = v(-.095, .71)
    plate = SILVER if silver else ASH
    trim = PALE if silver else GOLD
    m.loft(0, HIDE, [(seat-.092*Y, .197, .186), (seat, .185, .149, BELT)], 10)
    knight = m.bone('Rider', 0, seat)
    hinge = seat+v(.036, .298)
    m.loft(knight, PINE, [(seat-.034*Y, .099, .121), (seat+.068*Y, .108, .123),
                          (seat+.09*Y, .087, .098, trim), (hinge-.224*Y, .081, .089, plate),
                          (hinge-.077*Y, .115, .142, plate), (hinge, .078, .094, plate)],
           10, METAL)
    head = m.bone('Skull', knight, hinge)
    m.loft(head, FAIR, [(hinge+v(.038, -.008), .043, .048), (hinge+v(.026, .057), .082, .076),
                        (hinge+v(.021, .132), .074, .063)], 8)
    m.spike(head, FAIR, hinge+v(.097, .058), hinge+v(.131, .036), .019, CLOTH)
    m.oval(head, plate if silver else '9f6938', hinge+v(-.009, .114), (.113, .081, .101),
           9, METAL if silver else FUR)
    for s in SIDES:
        m.vane(head, hinge+v(.014, .029, .058*s), hinge+v(-.04, .092, .15*s), .023, X, FAIR, SKIN)
        m.oval(head, SHADOW, hinge+v(.096, .066, .033*s), (.013, .013, .019), 5)
        m.vane(head, hinge+v(.017, .132, .069*s), hinge+v(-.161, -.034, .078*s),
               .048, Z*s, plate, trim, METAL if silver else FUR)
        if silver:
            for i in range(3):
                m.vane(head, hinge+v(.044, .093, .081*s), hinge+v(-.093-.038*i, .257-.055*i, .13*s),
                       .035, Z*s, STEEL, PALE, METAL)
            m.vane(0, v(-.251, .67, .071*s), v(-.306, .361, .157*s), .164, Z*s, STEEL, PALE, METAL, .62)
        knee, foot = seat+v(.118, -.116, .211*s), seat+v(.033, -.296, .239*s)
        m.tube(0, PINE, seat+.097*s*Z, knee, .068, .054)
        m.tube(0, HIDE, knee, foot, .051, .031)
        m.oval(0, BOOT, foot+.042*X, (.08, .045, .046), 6)
        m.vane(0, knee+.053*Y, foot+.048*Y, .07, Z*s, plate, trim, METAL, .81)
        a = hinge+v(0, -.048, .126*s)
        b = a+v(-.021 if s == 1 else .043, -.138, .038*s)
        hand = b+v(.137, .086 if s == 1 else -.006, .139 if s == 1 else .021)
        arm = m.bone('Arm', knight, a, s)
        m.tube(arm, PINE, a, b, .053, .041)
        m.tube(arm, HIDE, b, hand, .042, .036)
        m.oval(arm, plate, a, (.083, .072, .077), 7, METAL)
        m.oval(arm, BOOT, hand, (.042, .054, .038), 6)
        m.vane(knight, hinge+.054*s*Z, seat+v(-.455, .114, .142*s), .104, s*Z, PINE, JADE, TEAM, .57)
        if s == -1:
            for z in SIDES:
                m.tube(arm, BOOT, hand, nose+.084*z*Z, .008, n=4, tip=bridle)
        else:
            grip = m.bone('Joust', arm, hand)
            axis = unit(v(.502, 1))
            top = hand+axis*(.572 if silver else .496)
            m.tube(grip, ASH, hand-.621*axis, top, .021, .016, 7)
            sabre(m, grip, top, axis, .35 if silver else .277, trim)
    if silver:
        m.loft(0, STEEL, [(v(.265, .332), .089, .113), (v(.24, .501), .161, .209, SILVER),
                          (v(.24, .609), .141, .195, PALE)], 10, METAL)
        m.loft(bridle, STEEL, [(v(.418, 1.009), .091, .061), (v(.522, .964), .085, .047, SILVER),
                               (nose+v(.029, .055), .042, .027, PALE)], 7, METAL, X-Y, Z)


def plumage(m, mount, high):
    # Leave elbow room for the mounted elf. The firebirds extend the primaries out laterally.
    if mount:
        profile = [( .092, .578, .131), (-.247, .816, .251), (-.342, 1.163, .443),
                   (-.785, 1.591, .914), (-.982, .838, .761), (-.455, .49, .212)]
        root, middle, pale, edge = ('7e9cbd', 'bfd4e4', PALE, SILVER) if high else (STEEL, PALE, IVORY, ASH)
    elif high:
        profile = [( .093, .543, .133), (-.008, .863, .398), (.144, 1.056, .78),
                   (-.254, 1.326, 1.426), (-.588, .666, 1.018), (-.408, .398, .265)]
        root, middle, pale, edge = 'ca4215', 'ff9d24', 'fff9dc', EDGE
    else:
        profile = [( .093, .543, .133), (-.083, .864, .332), (-.132, 1.043, .573),
                   (-.656, 1.329, 1.069), (-.832, .693, .782), (-.397, .419, .226)]
        root, middle, pale, edge = '831c16', 'cf391a', 'ff9322', GOLD
    for s in SIDES:
        a, b, c, tip, tail, flank = (v(x, y, z*s) for x, y, z in profile)
        normal = unit(v(.72, .192, s))
        arm = m.bone('Wing', 0, a, s)
        elbow = m.bone('Forewing', arm, b, s)
        wrist = m.bone('Fan', elbow, c, s)
        m.tube(arm, root, a, b, .077, .061, 7, FUR, blend(arm, elbow, .5))
        m.tube(elbow, middle, b, c, .066, .053, 7, FUR, blend(elbow, wrist, .5))
        m.loft(arm, root, [(a, .056, .053), ((b+flank)/2, .158, .058, middle, elbow),
                          ((c+tail)/2, .116, .03, edge, wrist)], 7, FUR, axis=c-a, across=Y)
        label = 'left' if s < 0 else 'right'
        fan = [m.bone('Primary', wrist, c, i, label) for i in (-1, 0, 1)]
        for i in range(12):
            part = fan[i//4]
            t = i/11
            start = b+(c-b)*(.56+.37*t)-.026*normal
            end = tail+(tip-tail)*t+v(-.103, .066, s*.104)*(4*t*(1-t))
            if not mount:
                end += v(-.082*(i % 2), .046*sin(i*3), .043*s*cos(i*4))
            m.vane(part, start, end, .105, normal, root if i % 2 else middle,
                   pale if i % 3 else edge, FUR if mount else LIGHT, .33-t*.62)
            if not mount:
                m.vane(part, start+.021*normal, end+v(-.058, .092, .018*s), .021, normal,
                       pale, edge, LIGHT, .43)
        for i in range(10):
            t = i/9
            pos = a+(b-a)*t+(c-b)*t*t*.87
            end = flank+(tail-flank)*t-Y*(.109*4*t*(1-t))
            skin = blend(arm, elbow, t)
            m.vane(skin, pos, end, .098, normal, root, edge if i % 3 == 0 else middle, FUR, .53)
            for f in (normal, -normal):
                below = .48*pos+.52*end+(tip-tail)*.37*t**3
                m.vane(skin, pos+.055*Y+.047*f, below+.039*f, .084, f, middle if i % 2 else root,
                       pale if i > 2 else middle, FUR, .45)
                if not mount:
                    m.vane(skin, pos+.089*Y+.071*f, .55*pos+.45*below+.068*f, .073, f,
                           edge if high else root, pale, LIGHT, .38)


def phoenix(name):
    high = name == 'phoenix'
    m = Skin(name, 2.12 if high else 1.92)
    core, down, quill = ('d24e0b', 'ffb725', 'fff5d4') if high else ('871719', 'd9410d', 'ff9522')
    barrel(m, core, [(-.392, .491, .047, .064), (-.269, .486, .096, .112),
                     (-.114, .463, .173, .157), (.103, .479, .215, .202),
                     (.207, .535, .131, .146), (.257, .581, .087, .069)])
    neck = m.bone('Neck', 0, v(.107, .526))
    m.loft(neck, down, [(v(.112, .343), .068, .102, core, 0),
                        (v(.147, .511), .186, .172, core, 0),
                        (v(.106, .709), .119, .108, down, blend(0, neck, .71)),
                        (v(.139, .83), .089, .079), (v(.234, .948), .096, .097, quill)], 12, FUR)
    for i in range(17):
        d = v(cos(i*tau/17), 0, sin(i*tau/17))
        m.vane(neck, v(.15, .831)+d*.069, v(.114, .534)+.191*d,
               .057, d, quill, down, FUR, .55)
        m.vane(0, v(.116, .66)+.111*d, v(.039, .315)+d*.161,
               .074, d, down, quill if i % 2 else core, FUR, .84)
    head = m.bone('Skull', neck, v(.21, .911))
    m.loft(head, down, [(v(.107, .928), .066, .059), (v(.217, .962), .123, .107),
                        (v(.309, .967), .092, .099, quill), (v(.357, .944), .062, .068, quill)],
           10, FUR, X, Y)
    m.loft(head, GOLD, [(v(.326, .944), .047, .052), (v(.402, .951), .041, .044),
                        (v(.463, .925), .029, .027, BRONZE), (v(.478, .882), .005, .006, DARK)],
           8, METAL, X-.36*Y, Z)
    jaw = m.bone('Jaw', head, v(.324, .909))
    m.tube(jaw, BRONZE, v(.312, .893), v(.451, .891), .036, .009, 7)
    plume = m.bone('Plume', head, v(.164, 1.032))
    for i in range(-4, 5):
        root = v(.24, 1.008, i*.02)
        end = v(-.179-.043*cos(i), (1.312 if high else 1.136)-.033*abs(i), i*.039)
        m.vane(plume, root, end, .049, Z, core, EDGE if i % 2 else quill, LIGHT, .46)
    for s in SIDES:
        eye = v(.319, .978, s*.089)
        m.oval(head, SHADOW, eye, (.031, .031, .019), 7)
        m.oval(head, PALE if high else EDGE, eye+.013*s*Z, (.016, .017, .013), 6, LIGHT)
        m.tube(head, core, eye+v(.038, .015, -.013*s), eye+v(-.062, .041, .008*s), .014, .029, 6, FUR)
        for i in range(4):
            root = eye+v(-.041, .009-.026*i)
            m.vane(head, root, root+v(-.202, .073-.043*i, .093*s),
                   .038, Z*s, core, quill, LIGHT, .49)
        root = v(-.289, .5, .033*s)
        train = m.bone('Train', 0, root, s)
        for i in range(7):
            bend = root+v(-.352, -.146+.024*i, s*.049*i)
            end = bend+v(-.524+.036*i, .083+.119*sin(i), .02*s*i)
            m.vane(train, root+.118*X, bend-.156*X, .084, Y, core, down, FUR, .65)
            m.vane(train, bend+.154*X, end, .085, Y+.3*s*Z, down, quill, LIGHT, -.95)
            m.vane(train, bend+.113*X, end+.051*Y, .032, Z, core, EDGE, LIGHT, .39)
        hip = v(.009, .414, s*.091)
        knee = hip+v(-.073+.064*s, -.212, .044*s)
        foot = knee+v(.098, -.146)
        leg = m.bone('Talon', 0, hip, s)
        toe = m.bone('Toe', leg, knee, s)
        m.tube(leg, core, hip, knee, .084, .043, 8, FUR)
        for i in range(6):
            d = v(cos(tau*i/6), 0, sin(tau*i/6))
            m.vane(leg, hip+.067*d, knee+.038*d-.035*Y, .049, d, down, quill, FUR, .41)
        m.tube(toe, BRONZE, knee, foot, .033, .029, 7)
        m.tube(toe, '618589', knee+.012*Y, knee-.042*Y, .043, .041, 8, TEAM)
        for i in (-1, 0, 1):
            joint = foot+v(.092-.024*abs(i), -.009, .052*i)
            m.tube(toe, GOLD, foot, joint, .029, .021)
            m.spike(toe, DARK, joint, joint+v(.046, -.044, .017*i), .022)
        m.spike(toe, DARK, foot, foot+v(-.074, -.052), .024)
    plumage(m, False, high)
    return m


def treant(name):
    ancient = name == 'ancient-treant'
    m = Skin(name, 3.64 if ancient else 3.12)
    bark, outer, root = ('52331f', 'aa7041', '796039') if ancient else ('544438', '94775a', '817b72')
    trunk = m.bone('Spine', 0, v(0, .446))
    crown = m.bone('Skull', trunk, v(.032, .804))
    m.loft(trunk, bark, [(v(0, .257), .242, .266, root, 0), (v(-.046, .397), .249, .252, root, 0),
                         (v(-.058, .571), .181, .208), (v(.011, .772), .227, .243),
                         (v(.052, .938), .203, .219, bark, crown),
                         (v(-.014, 1.095), .154, .221, outer, crown)], 18, folds=.136)
    for i in range(16):
        a = i*tau/16
        d = v(cos(a), 0, sin(a))
        p = v(-.049, .541+.05*cos(i))+.189*d
        m.vane(trunk, v(0, .281)+.254*d, p+.089*Y, .076, d, root, bark, FUR, .46)
        m.vane(trunk, p-.024*Y, v(.009, .854+.08*sin(i))+.258*d,
               .062, d, bark, outer if i % 3 else root, FUR, .68)
        if i not in (0, 1, 15):
            m.vane(crown, v(.04, .814)+.217*d, v(0, 1.142+.049*cos(i))+.196*d,
                   .069, d, outer, bark, FUR, .47)
    if ancient:
        # Two living braces plait round the split trunk.
        for s in SIDES:
            p = v(-.04, .367, .242*s)
            for j in range(1, 15):
                a = s*(tau*.25-.317*j)
                q = v(-.043+j*.005, .367+.033*j)+v(.232*cos(a), 0, .238*sin(a))
                m.tube(trunk, outer if j % 3 else root, p, q, .033, .027, 5)
                p = q
    for s in SIDES:
        knot = v(.218, .947+.018*s, .089*s)
        n = unit(X+.46*s*Z)
        m.tube(crown, outer, knot-.018*n, knot+.042*n, .054, .047, 8)
        m.tube(crown, '241e19', knot+.041*n, knot+.046*n, .031, .025, 7)
        m.vane(crown, knot-.024*Y+.036*n, knot-.097*Y+.04*n+.017*s*Z, .012, n, SHADOW, bark)
        hip = v(-.043, .377, .123*s)
        knee = v(.091*s, .216, .176*s)
        ankle = v(.106*s-.041, .082, .214*s)
        leg = m.bone('Thigh', 0, hip, s)
        lower = m.bone('Shin', leg, knee, s)
        foot = m.bone('Hoof', lower, ankle, s)
        m.tube(leg, bark, hip, knee, .159, .109, 9)
        m.loft(lower, root, [(ankle-.074*Y, .157, .139), (ankle, .153, .119),
                             (knee, .11, .112), (knee+.052*Y, .079, .09)], 10, folds=.19)
        for i in range(6):
            d = v(cos(tau*i/6), 0, sin(tau*i/6))
            tip = ankle+.195*d+v(.054, -.072)
            m.vane(lower, knee+.063*Y+.092*d, ankle+.168*d-.027*Y, .061, d, bark, outer, bend=.66)
            m.tube(foot, root, ankle+.073*d, tip+.016*Y, .061, .021, 5)
            m.spike(foot, root, tip+.016*Y, tip+.089*d, .021, CLOTH)
        a = v(0, .771, .169*s)
        b = v(-.053+.088*s, .551, .364*s)
        hand = v(.23, .435+.081*s, .423*s)
        arm = m.bone('UpperArm', trunk, a, s)
        elbow = m.bone('Elbow', arm, b, s)
        fist = m.bone('Grip', elbow, hand, s)
        m.tube(arm, bark, a, b, .142, .091, 8)
        m.oval(elbow, outer, b, (.099, .126, .105), 7)
        m.tube(elbow, bark, b, hand, .116, .092, 9)
        m.oval(fist, root, hand, (.098, .117, .101), 7)
        m.tube(elbow, '41896c', hand+.23*(b-hand), hand+.45*(b-hand), .111, .117, 8, TEAM)
        for i in range(4):
            t = (i-1.5)
            start = hand+v(.039, -.009*t, .044*t)
            mid = start+v(.14-.032*abs(t), -.073, .026*t)
            m.tube(fist, bark, start, mid, .033, .023, 5)
            m.spike(fist, outer, mid, mid+v(-.013, -.106, .016*t), .024, CLOTH)
            limb = a+v(-.052*i, .093+.043*i, s*(.127+.031*i))
            m.tube(arm, bark, a+.33*(b-a), limb, .062, .027, 5)
            m.spike(arm, outer, limb, limb+v(.023, .054, .093*s), .029, CLOTH)
        m.spike(fist, bark, hand+.05*Y, hand+v(.141, .074, -.084*s), .049, CLOTH)
    canopy = m.bone('Plume', crown, v(0, 1.032))
    for i in range(9):
        d = v(cos(i*tau/9), 0, sin(i*tau/9))
        cross = np.cross(Y, d)
        start = v(-.016, 1.009)+.061*d
        bend = start+v(-.036, .107+.039*sin(i))+.146*d
        tip = bend+v(-.072, .107+.065*cos(i*4))+(.224 if ancient else .144)*d
        m.tube(canopy, bark, start, bend, .083, .064, 7)
        m.tube(canopy, outer, bend, tip, .063, .021, 6)
        m.spike(canopy, outer, tip, tip+.084*Y+.072*d, .023, CLOTH)
        m.spike(canopy, bark, bend, bend+.187*Y+.103*cross, .052, CLOTH)
        if not ancient and i % 2:
            continue
        m.oval(canopy, PINE if ancient else '555033', tip, (.169, .139, .154), 7, FUR)
        for j in range(10 if ancient else 6):
            axis = v(cos(tau*j/10), .64*cos(j*3), sin(tau*j/10))
            p = tip+axis*.047
            m.vane(canopy, p, p+axis*(.207 if ancient else .142), .085, Y+.21*cross,
                   PINE if ancient else '584b2d', ('88ad46' if j % 2 else FERN) if ancient else '999046',
                   FUR, .84)
    return m
