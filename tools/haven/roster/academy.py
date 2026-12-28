"""Academy smiths, bound spirits and high mountain kin. Bind axes as in Haven."""
from math import cos, sin, tau

import numpy as np

from arms import direction, sword
from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY,
                  LIGHT, LINEN, MAIL, METAL, PALE, SHADOW, SIDES, SKIN, STEEL,
                  TEAM, WOOD, X, Y, Z, Skin, blend, unit, v)

ROYAL, INK, COBALT = '2847aa', '161526', '385dca'
ICE, FROST, SNOW = '6ec6ff', 'a4eaff', 'f4fcff'
IRON, SILVER, BONE = '586473', 'c5d2e0', 'eeeae1'


def model(name):
    family, metres = {
        'gremlin': (gremlin, .84), 'gremlin-master': (gremlin, .91),
        'dwarf': (dwarf, 1.17), 'dwarf-defender': (dwarf, 1.24),
        'gargoyle': (gargoyle, 1.24), 'obsidian-gargoyle': (gargoyle, 1.32),
        'iron-golem': (forged, 2.4), 'animated-armor': (forged, 2.55),
        'golden-golem': (forged, 2.7),
        'sorcerer': (caster, 1.52), 'mage': (caster, 1.57),
        'snow-maiden': (caster, 1.48), 'enchantress': (caster, 1.59),
        'djinn': (spirit, 2.2), 'djinn-sultan': (spirit, 2.36),
        'naga': (serpent, 2.16), 'naga-queen': (serpent, 2.28),
        'colossus': (giant, 4.7), 'titan': (giant, 5.2),
        'thane': (giant, 2.38), 'thunder-thane': (giant, 2.56),
    }[name]
    m = Skin(name, metres)
    family(m, m.bone('Spine', 0, v(0, .54)))
    return m


def breast(m, spine, colour, w, depth, finish=CLOTH, waist=.63):
    m.loft(spine, colour, [
        (v(0, .44), depth*.85, w*.79, colour, 0), (v(0, .55), depth*.74, w*waist),
        (v(0, .675), depth*.82, w*waist), (v(.013, .81), depth, w),
        (v(0, .87), depth*.93, w*1.05), (v(0, .942), depth*.65, w*.48)], 12, finish)
    # Keep a patch of team colour visible even from the far side of the formation.
    m.vane(spine, v(-depth*.57, .942), v(-depth*.78, .54), w*.5, -X,
           ROYAL, COBALT, TEAM, .72)


def legs(m, hip, width, radius, thigh_colour, ankle_colour, trim, plate=False, talons=False):
    for s in SIDES:
        a = v(0, hip, s*width)
        b = v((.17 if talons else .04)+s*.053, hip*.54, s*width*1.25)
        c = v(s*.089-.036, .081, s*width*1.35)
        upper = m.bone('Thigh', 0, a, s)
        lower = m.bone('Shin', upper, b, s)
        foot = m.bone('Hoof', lower, c, s)
        material = METAL if plate else CLOTH
        r = radius
        m.tube(upper, thigh_colour, a, b, r*1.12, r*.82, 8, material)
        m.oval(lower, ankle_colour, b+.02*X, (r, r*1.16, r), 7, material)
        m.loft(lower, ankle_colour, [(c-.029*Y, r*.76, r*.82), (c+.025*Y, r*.72, r*.72),
                                    (.7*b+.3*c, r, r), (b, r*.84, r*.85)], 8, material)
        m.tube(lower, trim, .53*b+.47*c, .71*b+.29*c, r, r*1.05, 8, material)
        m.loft(foot, ankle_colour, [(c+v(.048, -.081), r*1.57, r, trim),
                                   (c+v(.048, -.058), r*1.61, r*1.05),
                                   (c+v(.035, -.012), r*1.49, r), (c+.031*Y, r*.74, r*.8)], 8, material)
        if talons:
            for i in (-1, 0, 1):
                p = c+v(.104, -.041, i*.044)
                m.spike(foot, trim, p, p+v(.092-.02*abs(i), -.039, .026*i), .032)
        elif plate:
            m.vane(lower, b+r*1.32*X, c+r*.83*X, r*.42, X, trim, SILVER, METAL)
        if m.name == 'colossus':
            for i in range(3):
                start = c+v(.079+i*.016, .039*i, -.068)
                m.tube(lower, DARK, start, start+v(.022, .038, .132), .013, n=5)
                m.tube(lower, DARK, start+.132*Z, start+v(.022, .038), .013, n=5)


def arm(m, spine, s, shoulder, elbow, hand, r, skin, cuff, motion='UpperArm',
        finish=CLOTH, grip='Grip', weapon=None, label='', palm=False, glove=None):
    # A two-handed weapon owns both wrists. The sleeve follows the grip at its narrow end.
    upper = m.bone(motion, spine, shoulder, s, label)
    fore = m.bone('Elbow' if motion == 'UpperArm' else 'Forearm', upper, elbow, s, label)
    wrist = m.bone(grip, fore if weapon is None else weapon, hand, s, label)
    glove = glove or skin
    m.oval(upper, skin, shoulder, (r*1.22, r*1.41, r*1.18), 7, finish)
    m.tube(upper, skin, shoulder, elbow, r, .8*r, 7, finish)
    m.oval(fore, skin, elbow, (r*.89, r, r*.89), 6, finish)
    axis = unit(hand-elbow)
    link = blend(fore, wrist, .73)
    band = hand*.73+elbow*.27
    radius = r*1.37 if glove != skin and finish == CLOTH else .75*r
    m.loft(fore, skin, [(elbow, r*.8, r*.8), (elbow*.68+hand*.32, r, r),
                        (band, radius, radius, skin, link), (hand, .57*r, .57*r, glove, wrist)],
           7, finish, axis, Z if abs(axis[2]) < .9 else Y)
    m.tube(link, cuff, band-axis*.031, band+axis*.011, radius*1.21, radius*1.15, 8, METAL)
    if palm:
        m.oval(wrist, glove, hand, (.063, .035, .052), 6, finish)
        for i in (-1.5, -.5, .5, 1.5):
            p = hand+v(.036, 0, i*.021)
            m.tube(wrist, glove, p, p+v(.072-.011*abs(i), .028, .009*i), .012, .006, 4, finish)
        m.spike(wrist, glove, hand-.023*s*Z, hand+v(.041, .052, -.064*s), .021, finish)
    else:
        m.oval(wrist, glove, hand, (r*.93, r*1.16, r*.9), 7, finish)
        m.tube(wrist, glove, hand+r*v(-.3, .7, .45*s), hand+r*v(.59, .1, .77*s),
               r*.31, r*.24, 5, finish)
    return upper, wrist


def portrait(m, spine, c, skin, brow, eye, size=1, shine=False, finish=CLOTH):
    neck = v(c[0]*.37, c[1]-.103)
    head = m.bone('Skull', spine, neck)
    m.tube(spine, skin, v(0, .88), c-.048*Y, .084*size, .067*size, 8, finish, head)
    m.loft(head, skin, [(c+size*v(x, y), size*d, size*w)
                        for x, y, d, w in [(.038, -.108, .056, .052), (.02, -.062, .083, .08),
                                          (0, .018, .106, .092), (-.014, .08, .086, .08),
                                          (-.019, .108, .043, .048)]], 10, finish)
    m.spike(head, skin, c+.1*size*X, c+size*v(.137, -.036), .024*size, finish)
    m.tube(head, SHADOW, c+size*v(.103, -.058, -.031), c+size*v(.103, -.058, .031), .005*size, n=4)
    for s in SIDES:
        p = c+size*v(.097, .004, .036*s)
        m.oval(head, INK, p, size*v(.014, .018, .028), 5)
        m.oval(head, eye, p+.008*size*X, size*v(.011, .012, .022), 5, LIGHT if shine else CLOTH)
        if not shine:
            m.oval(head, INK, p+.018*size*X, size*v(.004, .011, .005), 4)
        m.tube(head, brow, c+size*v(.107, .014, .011*s), c+size*v(.076, .033, .069*s),
               .013*size, .008*size, 5)
        m.oval(head, skin, c+size*v(-.019, -.011, s*.088), size*v(.022, .037, .017), 5, finish)
    return head


def braid(m, head, c, colour, trim, end):
    root = c+v(.09, -.074)
    bone = m.bone('Plume', head, root, label='braid')
    for s in SIDES:
        m.vane(bone, c+v(.127, -.044), root+v(.02, -.06, .105*s), .04, X, colour, colour, FUR, .36)
    m.loft(bone, colour, [(end, .013, .009, trim), (end+.078*Y, .038, .046),
                          (root+v(.019, -.073), .069, .101), (root, .046, .105)], 12, FUR, folds=.15)
    for i in range(5):
        p = root*(1-i*.17)+end*i*.17
        r = .053-i*.006
        m.oval(bone, colour, p+v(.049, -.018, (-1)**i*.016), (r, .06, r), 6, FUR)
    m.tube(bone, trim, end+v(.028, .043), end+v(.026, .067), .049, .053, 7, METAL)


def arc(m, bone, a, b, offset, r=.012):
    start = a
    for t, d in ((.33, .85), (.53, -.68), (.82, .64), (1, 0)):
        p = a+(b-a)*t+offset*d
        m.tube(bone, FROST, start, p, r, r*.73, 4, LIGHT)
        start = p


def ring(m, bone, p, u, w, radius, thickness, colour=GOLD, n=10):
    for i in range(n):
        def at(j):
            return p+radius*(u*cos(tau*j/n)+w*sin(tau*j/n))
        m.tube(bone, colour, at(i), at(i+1), thickness, n=4, finish=METAL)


def chain(m, wrist, start, end, links):
    axis = unit(end-start)
    radial = unit(np.cross(axis, Z))
    for i in range(links):
        p = start+(end-start)*(i+.5)/links
        u = Z if i % 2 else radial
        ring(m, wrist, p, 1.37*axis, u, .029, .011, STEEL, 6)


def gremlin(m, spine):
    master = m.name == 'gremlin-master'
    skin = '919779'
    coat = ROYAL if master else 'aa8559'
    legs(m, .395, .084, .073, skin, BOOT if master else skin, BELT)
    breast(m, spine, coat, .168, .154, waist=.87)
    hem = m.bone('Mantle', 0, v(0, .53))
    m.loft(hem, coat, [(v(0, .29), .199, .22, BELT), (v(0, .35), .198, .218),
                       (v(0, .56), .151, .174, coat, 0)], 14, folds=.11)
    m.tube(0, BELT, .475*Y, .53*Y, .179, .169, 10)
    if not master:
        for i in range(9):
            d = direction(i*tau/9)
            normal = v(d[0], 0, d[1])
            m.vane(hem, .415*Y+.179*normal, (.216+.043*(i % 3))*Y+.21*normal, .069,
                   normal, coat, LINEN, bend=.21)
    c = v(.107, .969)
    head = m.bone('Skull', spine, v(.038, .86))
    m.oval(head, skin, c, (.181, .245, .196), 11)
    m.spike(head, skin, c+v(.148, .013), c+v(.307, -.08), .066, CLOTH)
    jaw = m.bone('Jaw', head, c+v(.084, -.085))
    m.oval(jaw, skin, c+v(.115, -.134), (.12, .077, .128))
    m.oval(jaw, SHADOW, c+v(.158, -.099), (.084, .045, .121))
    for i in range(-3, 4):
        p = c+v(.238-.004*i*i, -.112, i*.026)
        m.spike(jaw, IVORY, p, p+v(.005, .029+.009*(i % 2)), .015, CLOTH)
    for s in SIDES:
        ear = c+v(-.12, .16, s*.44)
        base = c+v(-.013, -.041, .119*s)
        m.vane(head, base, ear, .112, X, skin, 'bbc197', bend=.13)
        m.vane(head, base+.035*X, ear+v(.042, -.034, -.083*s), .068, X, '805137', LINEN, bend=.12)
        p = c+v(.155, .023, .082*s)
        m.oval(head, EDGE, p, (.044, .049, .047), 6)
        m.oval(head, INK, p+.037*X, (.013, .028, .018), 5)
        m.tube(head, '505338', p+v(.043, .025, -.043*s), p+v(-.04, .068, .081*s), .023, .017)
    if master:
        m.loft(head, BELT, [(c+.078*Y, .204, .206, BOOT), (c+.107*Y, .201, .211),
                            (c+v(-.044, .199), .147, .172), (c+v(-.052, .238), .062, .085)], 10)
        m.sun(head, c+v(.194, .132), X, .068)
        for i in range(6):
            p = v(.114+.051*sin(i*.61), .82-.047*i, -.12+.049*i)
            m.tube(spine, IVORY, p, p+v(-.014, .056, .056), .021, n=5)
        m.spike(0, LINEN, v(-.079, .509, .181), v(-.191, .271, .211), .063, CLOTH)
        axis = direction(-.32)
        up = np.cross(Z, axis)
        stock = m.bone('Stock', spine, v(0, .791))
        chamber = v(.264, .617)
        for s in SIDES:
            hand = chamber+(.17 if s < 0 else -.066)*axis-.077*up+.047*s*Z
            arm(m, stock, s, v(0, .791, s*.164), v(.103, .543, .253*s), hand,
                .067, skin, BELT, 'Support')
        m.tube(stock, WOOD, chamber-.37*axis-.078*up, chamber, .091, .065, 7)
        m.oval(stock, BRONZE, chamber, (.154, .183, .133), 8, METAL)
        m.loft(stock, GOLD, [(chamber+axis*d, r, r, col) for d, r, col in
                              [(.07, .117, BRONZE), (.159, .105, GOLD), (.24, .093, BRONZE),
                               (.361, .148, GOLD), (.402, .158, EDGE)]], 10, METAL, axis, up)
        m.tube(stock, INK, chamber+.4*axis, chamber+.405*axis, .134, n=10)
        for d in (.131, .226):
            p = chamber+d*axis
            m.tube(stock, 'c36f40', p, p+.035*axis, .126, .122, 8, METAL)
        m.bone('Grip', stock, chamber+.405*axis, label='muzzle')
    else:
        for s in SIDES:
            hand = v(-.052 if s > 0 else .299, .434 if s > 0 else .549, s*.24)
            _, grip = arm(m, spine, s, v(0, .798, .15*s), v(-.07, .581, .228*s),
                          hand, .068, skin, BELT, 'Fist')
            if s > 0:
                ball = v(-.413, .144, .27)
                chain(m, grip, hand, ball, 7)
                m.oval(grip, DARK, ball, (.16, .179, .16), 10, METAL)
                m.tube(grip, IRON, ball-.018*Y, ball+.018*Y, .163, n=10, finish=METAL)


def haft(m, grip, p, axis, reach, hammer, heavy):
    head = p+axis*reach
    normal = np.cross(axis, Z)
    m.tube(grip, WOOD, p-axis*(.345 if heavy else .147), head, .026, .035, 8)
    m.tube(grip, DARK, head-axis*.119, head+axis*.078, .041, .049, 7, METAL)
    if hammer:
        width = .188 if heavy else .131
        across = unit(axis+Z)
        m.tube(grip, IRON, head-width*normal, head+width*normal, width*.686, n=6, finish=METAL)
        for s in SIDES:
            tip = head+width*s*normal
            m.loft(grip, STEEL, [(tip+s*normal*d, width*r, width*r, col)
                                 for d, r, col in [(-.041, .82, GOLD if heavy else DARK),
                                                   (.009, .92, STEEL), (.037, .88, PALE)]],
                   4, METAL, s*normal, across)
            if heavy:
                m.sun(grip, head+.108*s*Z, Z*s, .107, True)
                arc(m, grip, tip+.112*axis, head-axis*.181+s*.055*Z, normal*.063)
    else:
        for s in (SIDES if heavy else (1,)):
            edge = s*normal
            m.loft(grip, STEEL, [(head, .073, .045), (head+.103*edge, .103, .037),
                                 (head+.176*edge-.051*axis, .187, .024, SILVER),
                                 (head+.21*edge-.046*axis, .199, .005, SNOW)], 6, METAL, edge, axis)
        if not heavy:
            m.spike(grip, STEEL, head, head-normal*.122, .06)
    m.tube(grip, GOLD if heavy else BRONZE, head-.137*axis, head-.102*axis, .052, n=7, finish=METAL)


def helm(m, head, c, metal, trim, tall=False):
    m.loft(head, metal, [(c+.037*Y, .149, .14, trim), (c+.066*Y, .145, .137),
                         (c+.138*Y, .098, .103), (c+.169*Y, .049, .046)], 12, METAL)
    m.vane(head, c+.109*Y+.124*X, c+v(.173, -.036), .024, X, trim, metal, METAL)
    if tall:
        for s in SIDES:
            m.vane(head, c+v(.027, .076, s*.124), c+v(.084, -.134, s*.088),
                   .066, s*Z, trim, metal, METAL, .21)


def dwarf(m, spine):
    guard = m.name == 'dwarf-defender'
    coat, metal, trim = (STEEL, SILVER, GOLD) if guard else (BELT, IRON, DARK)
    legs(m, .392, .115, .101, DARK, STEEL if guard else BOOT, trim, guard)
    breast(m, spine, coat, .235, .191, METAL if guard else CLOTH, .86)
    m.loft(0, ROYAL if guard else BELT, [(.261*Y, .226, .269, trim), (.302*Y, .231, .269),
                                       (.56*Y, .177, .215)], 14, folds=.07)
    m.loft(0, BOOT, [(.446*Y, .221, .24), (.526*Y, .207, .231)], 10)
    m.sun(0, v(.212, .484), X, .071)
    if not guard:
        cloak = m.bone('Mantle', spine, v(-.081, .86))
        m.loft(cloak, '797376', [(v(-.282, .174), .082, .32), (v(-.21, .614), .08, .242),
                                 (v(-.132, .871), .109, .24), (v(-.079, .937), .08, .129)], 14, FUR, folds=.14)
    c = v(.075, .969)
    head = portrait(m, spine, c, SKIN, BELT, IVORY, 1.24)
    braid(m, head, c, 'b74b21', trim, v(.256, .583))
    helm(m, head, c, metal, trim)
    for s in SIDES:
        hand = v(.336, .629, -.214) if s < 0 else v(.196, .615, .303)
        upper, grip = arm(m, spine, s, v(0, .801, s*.226), v(.044, .568, s*.304),
                          hand, .094, coat, trim, 'Shield' if s < 0 else 'UpperArm',
                          METAL if guard else CLOTH, 'Grip' if s < 0 else 'Sword')
        if guard:
            m.tube(upper, GOLD, v(0, .732, s*.241), v(0, .765, s*.241), .133, n=7, finish=METAL)
        if s > 0:
            haft(m, grip, hand, direction(1.05), .342, not guard, False)
        elif guard:
            normal = unit(X-.41*Z)
            p = hand+.073*normal
            for i, colour in enumerate((GOLD, STEEL, ROYAL)):
                a = p+normal*i*.025
                r = .388-i*.038
                m.loft(grip, colour, [(a, r, r), (a+normal*.033, r, r)], 4,
                       METAL, normal, Y+np.cross(normal, Y))
            m.sun(grip, p+.085*normal, normal, .213)


def gargoyle(m, spine):
    black = m.name.startswith('obsidian')
    rock, edge, eye = ('22253c', '555a85', ICE) if black else ('757987', 'a4acb5', EDGE)
    material = METAL if black else CLOTH
    legs(m, .489, .115, .097, rock, rock, edge, talons=True)
    breast(m, spine, rock, .214, .169, material)
    c = v(.169, .977)
    head = portrait(m, spine, c, rock, edge, eye, 1.21, True, material)
    jaw = m.bone('Jaw', head, c-.068*Y)
    m.oval(head, rock, c+v(.128, -.041), (.131, .068, .111), 7, material)
    m.oval(jaw, rock, c+v(.135, -.131), (.111, .049, .098), 7, material)
    for s in SIDES:
        for i in range(3):
            p = c+v(.231-.021*i, -.075, s*(.026+i*.03))
            m.spike(head, PALE, p, p-.056*Y, .016)
        horn = c+v(-.033, .063, s*.076)
        bend = horn+v(-.107, .135, s*.07)
        m.tube(head, rock, horn, bend, .066, .044, 6, material)
        m.spike(head, edge, bend, bend+(v(.072, .186, -.058*s) if black else v(-.063, .061)), .044)
        hand = v(.284, .397, s*.316)
        _, claw = arm(m, spine, s, v(.033, .811, s*.203), v(.026, .51, .312*s), hand,
                      .085, rock, edge, 'Fist', material)
        for i in (-1, 0, 1):
            p = hand+v(.043, -.02, .045*i)
            m.spike(claw, edge, p, p+v(.071, -.112, .029*i), .028)
        if black:
            arc(m, spine, v(.156, .862, s*.106), v(.121, .572, .016*s), Z*.053)
            arc(m, claw, hand-.059*X+.061*Y, hand+.076*X, .041*s*Z)
        root = v(-.098, .822, .113*s)
        hub = v(-.243, 1.124, s*(.548 if black else .31))
        wing = m.bone('Wing', spine, root, s)
        fan = m.bone('Forewing', wing, hub, s)
        m.tube(wing, rock, root, hub, .081, .049, 7, material)
        m.spike(fan, edge, hub, hub+v(.054, .121, .045*s), .049)
        # Ribs and folded membrane share the wrist. The inner corner stays on the back.
        prev = v(-.143, .596, s*.12)
        for i in range(5):
            tip = v(-.62-.144*sin(i*.74)+.087*i, .287+.181*i, s*(.197+i*.175)) if black else (
                v(-.479-.072*sin(i), .183+.18*i, s*(.154+i*.091)))
            m.tube(fan, rock, hub, tip, .037, .011, 5, material)
            valley = (prev+tip)*.39+hub*.22
            for a, b in ((prev, valley), (valley, tip)):
                # Each stone web has two broad facets meeting at a swept trailing edge.
                normal = unit(np.cross(b-a, hub-a))
                first = len(m.xyz)
                for off in (-.012, .012):
                    for p in (a, b, hub):
                        bone = wing if p is prev and i == 0 else fan
                        m.point(bone, p+off*normal, edge if p is valley else rock, material)
                m.join(first, 3)
                m.tris.extend([(first, first+2, first+1), (first+3, first+4, first+5)])
            prev = tip
    tail = m.bone('Tail', 0, v(-.071, .47))
    m.tube(tail, rock, v(-.071, .47), v(-.39, .186), .081, .043)
    m.spike(tail, rock, v(-.39, .186), v(-.792, .279), .049)


def forged(m, spine):
    hollow = m.name == 'animated-armor'
    gold = m.name == 'golden-golem'
    plate, trim = (SILVER, GOLD) if hollow else (GOLD, EDGE) if gold else (IRON, DARK)
    width = .225 if hollow else .305
    depth = .179 if hollow else .232
    legs(m, .512, width*.55, width*.465, plate, plate, trim, True)
    breast(m, spine, plate, width, depth, METAL)
    for i in range(3):
        p = (.399+.081*i)*Y
        m.loft(0, plate, [(p, depth, width*.84, trim), (p+.029*Y, depth, width*.85),
                          (p+.076*Y, depth*.86, width*.73)], 12, METAL)
    m.loft(spine, INK, [(.89*Y, depth*.75, width*.6), (.967*Y, .085, .098)], 10)
    head = m.bone('Skull', spine, v(.023, .944))
    c = v(.05, 1.076)
    m.loft(head, plate, [(c-.121*Y, .108, .118), (c-.047*Y, .143, .136),
                         (c+.079*Y, .144, .133), (c+.134*Y, .111, .099),
                         (c+.153*Y, .069, .057)], 10, METAL)
    m.loft(head, ICE if gold else INK, [(c-.012*Y, .153, .135), (c+.016*Y, .154, .136)],
           12, LIGHT if gold else CLOTH)
    if hollow:
        m.loft(head, plate, [(c-.104*Y, .119, .108), (c-.013*Y, .176, .138, trim)], 10, METAL)
        m.tube(head, GOLD, c+.02*Y, c+.052*Y, .155, .147, 10, METAL)
        m.vane(head, c+v(.141, .047), c+v(-.172, .142), .05, Z, GOLD, EDGE, METAL)
        m.sun(spine, v(.196, .784), X, .104)
    elif gold:
        m.tube(spine, ROYAL, v(.222, .793), v(.259, .793), .131, .122, 8, METAL)
        m.sun(spine, v(.261, .793), X, .114)
    for s in SIDES:
        if gold:
            arc(m, spine, v(.215, .853, s*.141), v(.167, .651, s*.098), Z*.049)
        for i in range(3):
            m.oval(head, trim, c+v(.131-.018*i, .067, s*(.041+i*.031)), (.016, .02, .017), 6, METAL)
            p = v(.106+.029*i, .701+i*.054, s*width*.73)
            m.oval(spine, trim, p, (.026, .027, .025), 6, METAL)
        sword_arm = hollow and s > 0
        shoulder = v(0, .85, s*width)
        hand = v(.284, .698 if sword_arm else .413, s*(width+.096))
        elbow = v(.008, .574, s*(width+.093))
        upper, wrist = arm(m, spine, s, shoulder, elbow, hand, .106 if hollow else .148,
                           INK if hollow else plate, trim, 'UpperArm' if sword_arm else 'Fist',
                           METAL, 'Sword' if sword_arm else 'Grip', glove=plate)
        r = width*.684
        m.loft(upper, plate, [(shoulder-.119*Y, r, r*.85, trim), (shoulder-.084*Y, r*1.04, r*.9),
                              (shoulder+.062*Y, r*.99, r*.89),
                              (shoulder+.144*Y, r*.61, r*.55)], 10, METAL)
        for i in range(4):
            p = hand+v(.076 if hollow else .114, (i-1.5)*.047)
            m.oval(wrist, plate, p, (.047, .041, .081), 6, METAL)
            q = shoulder+v((i-1.5)*r*.41, -.062, s*r*(.91-.081*abs(1.5-i)))
            m.oval(upper, trim, q, (.022, .027, .024), 6, METAL)
        if hollow:
            m.tube(upper, plate, shoulder+.052*Y, elbow+.042*Y, .116, .083, 8, METAL)
            m.tube(wrist, plate, elbow+.026*unit(hand-elbow), hand, .116, .071, 8, METAL)
        if sword_arm:
            sword(m, wrist, hand, direction(.97), .453, GOLD, great=True)



def crown(m, head, c, colour=GOLD, ice=False):
    m.loft(head, colour, [(c+.037*Y, .131, .131), (c+.079*Y, .134, .134)], 12, METAL)
    for i in range(10):
        normal = v(cos(i*tau/10), 0, sin(i*tau/10))
        base = c+.054*Y+.116*normal
        tip = base+(.222 if i == 0 else .109 if i % 2 else .163)*Y+.049*normal
        m.spike(head, FROST if ice and i % 2 else colour, base, tip, .043)
    m.oval(head, ICE, c+v(.144, .089), (.03, .057, .033), 7, LIGHT)


def caster(m, spine):
    mage = m.name == 'mage'
    snow = m.name in ('snow-maiden', 'enchantress')
    queen = m.name == 'enchantress'
    coat = SNOW if snow else ROYAL if mage else '273462'
    skin = 'dcf5ff' if snow else SKIN
    trim = ICE if snow else GOLD if mage else STEEL
    # Covered thighs and knees drive the garment itself. Only the boots need
    # separate geometry under the skirt, including during the longest stride.
    steps = {}
    for s in SIDES:
        ankle = v(.052*s-.036, .081, s*.076)
        thigh = m.bone('Thigh', 0, v(0, .476, s*.062), s)
        shin = m.bone('Shin', thigh, v(.038+s*.027, .257, s*.068), s)
        foot = m.bone('Hoof', shin, ankle, s)
        steps[s] = thigh, shin
        m.loft(foot, PALE if snow else BOOT, [
            (ankle+v(.038, -.081), .091, .049, trim),
            (ankle+v(.038, -.058), .094, .053),
            (ankle+v(.032, -.023), .084, .051),
            (ankle+v(.004, .017), .041, .043),
            (ankle+v(.005, .064), .044, .044, coat, shin)], 8)
    breast(m, spine, coat, .147 if snow else .181, .12)
    hem = m.bone('Mantle', 0, .529*Y)
    skirt = len(m.xyz)
    m.loft(hem, coat, [(v(-.018, .056), .236, .259, trim), (v(-.017, .094), .239, .258),
                       (v(-.027, .246), .191, .201), (v(0, .436), .133, .157, coat, 0),
                       (.571*Y, .098, .129, coat, 0)], 18, folds=.108)
    m.loft(0, trim, [(.517*Y, .142, .168), (.574*Y, .131, .154)], 12, METAL)
    c = v(.029, 1.055)
    head = portrait(m, spine, c, skin, trim if snow else DARK, ICE if snow else IVORY, shine=snow)
    hair = m.bone('Plume', head, c+v(-.052, .06))
    if snow:
        for i in range(-4, 5):
            p = c+v(-.05, .081, i*.02)
            tip = p+v(-.262+.007*i*i, -.329+.011*i*i if queen else .219-.009*i*i, .023*i)
            m.vane(hair, p, tip, .073, Z, PALE, FROST if queen else SNOW, METAL, .34)
            m.spike(hem, FROST, v(.087-.015*abs(i), .389, .033*i),
                    v(.197-.012*abs(i), .021+.02*(i % 3), .043*i), .042, CLOTH)
        if queen:
            crown(m, head, c, ICE, True)
            for s in SIDES:
                for i in range(4):
                    p = v(.083-i*.057, .861, .14*s)
                    m.spike(spine, FROST if i % 2 else ICE, p, p+v(-.126, .177-i*.018, .129*s), .064)
    else:
        m.oval(hair, STEEL if mage else BOOT, c+v(-.052, .064), (.115, .085, .108), 8, FUR)
        m.loft(spine, SILVER if mage else '78717b', [(.814*Y, .161, .227),
                                                  (.897*Y, .153, .234), (.948*Y, .107, .128)], 14, FUR, folds=.14)
        if mage:
            braid(m, head, c, SILVER, GOLD, v(.168, .701))
            m.tube(head, GOLD, c+.041*Y, c+.076*Y, .126, n=10, finish=METAL)
            for s in SIDES:
                m.vane(hem, v(.102, .529, s*.047), v(.217, .067, s*.103), .042, X, GOLD, EDGE, METAL)
                m.sun(hem, v(.158, .224, s*.105), X, .054)
        else:
            m.sun(spine, v(.16, .835), X, .069)
    # Carry the embroidery and the icicles on the same weights as their folds.
    for i in range(skirt, len(m.xyz)):
        if m.bones[i][0] != hem:
            continue
        _, y, z = m.xyz[i]
        thigh, shin = steps[1 if z > 0 else -1]
        follow = min(.8, 8*abs(z))*max(0., min(1., (.48-y)*4))
        calf = min(.55, max(0., (.28-y)*3))
        m.bones[i] = (hem, thigh, shin, 0)
        m.weights[i] = (1-follow, follow*(1-calf), follow*calf, 0)
    for s in SIDES:
        cast = s > 0
        hand = v(.411, .675, .182) if cast else v(.263, .781, -.226)
        _, wrist = arm(m, spine, s, v(0, .858, .156*s), v(.146 if cast else .048, .637, .208*s),
                       hand, .061 if snow else .081, ICE if queen else skin if snow else coat, trim,
                       'Cast' if cast else 'Relic', palm=cast or not (mage or queen), glove=skin)
        if cast:
            orb = hand+v(.061, .128)
            m.bone('Grip', wrist, orb, label='muzzle')
            if mage:
                m.oval(wrist, 'ff681c', orb, (.081, .101, .081), 7, LIGHT)
                for i in range(-2, 3):
                    m.vane(wrist, orb+v(-.019, -.057, .026*i), orb+v(.039, .193-.034*abs(i), .034*i),
                           .042, Z, 'ff5421', EDGE, LIGHT, .33)
            elif snow:
                m.oval(wrist, ICE, orb, (.094, .113, .094), 7, LIGHT)
                for i in range(8):
                    d = v(cos(i*tau/8), .29*sin(i*tau/4), sin(i*tau/8))
                    p = orb+.124*d
                    m.vane(wrist, p, p+.127*np.cross(Y, d)+.073*Y, .027, d, ICE, SNOW, LIGHT)
            else:
                m.sun(wrist, orb, unit(X+Z), .094, True, 6)
                m.tube(wrist, ICE, orb-.063*Y, orb+.06*Y, .016, n=6, finish=LIGHT)
        elif queen or mage:
            p = hand+.41*Y
            m.tube(wrist, FROST if queen else WOOD, hand-.705*Y, p, .026, .019, 7, METAL)
            m.tube(wrist, trim, p-.092*Y, p+.038*Y, .031, .044, 7, METAL)
            if queen:
                m.loft(wrist, ICE, [(p, .023, .017), (p+v(.041, .11), .081, .027),
                                    (p+v(.03, .241), .061, .02), (p+v(-.077, .427), .005, .006, SNOW)],
                       5, METAL)
            else:
                centre = p+.111*Y
                ring(m, wrist, centre, Y, unit(X-Z), .123, .014)
                ring(m, wrist, centre, unit(Y+.6*Z), X, .091, .009, BRONZE, 8)
                m.oval(wrist, EDGE, centre, (.051, .067, .051), 6, LIGHT)


def spirit(m, spine):
    royal = m.name == 'djinn-sultan'
    skin, cloud, trim = ('4267d8', '22348b', GOLD) if royal else ('8094ab', '454f6b', STEEL)
    breast(m, spine, skin, .176 if royal else .249, .137 if royal else .183)
    tail = m.bone('Train', 0, v(0, .505))
    tip = m.bone('Tail', tail, v(-.156, .26))
    m.loft(tail, cloud, [(v(.11, .016), .036, .056, ICE, tip), (v(.013, .106), .112, .121, cloud, tip),
                         (v(-.167, .255), .118, .146), (.413*Y, .172, .202), (.529*Y, .142, .154, skin, 0)], 14)
    # Banked, overlapping wisps travel with the two bends of the vortex.
    for i in range(19):
        u = i/18
        a = i*1.72
        r = .051+.068*u
        p = v(.091-.22*sin(u*3.77)+r*cos(a), .062+.412*u, 1.2*r*sin(a))
        bone = blend(tip, tail, min(1., 2*u))
        m.oval(bone, cloud if i % 3 else skin, p, (r, .96*r, 1.2*r), 8)
        m.vane(bone, p, p+v(-.233, .068, .09*cos(a)), .056, Z, cloud, skin, bend=.4)
    m.tube(0, trim, .491*Y, .539*Y, .179, .168, 12, METAL)
    c = v(.035, 1.055)
    head = portrait(m, spine, c, skin, INK, FROST, 1 if royal else 1.16, True)
    if royal:
        hair = m.bone('Plume', head, c-.08*X)
        m.oval(hair, INK, c+v(-.037, .067), (.119, .11, .114), 9, FUR)
        for i in range(-4, 5):
            p = c+v(-.063, .076, i*.022)
            m.vane(hair, p, p+v(-.399+.013*i*i, -.321+.054*i, .018*i), .081, Z, INK, '36324b', FUR, .28)
        for i in range(3):
            ring(m, head, c+(.174+i*.052)*Y, X, Z, .112+i*.022, .012)
        for s in SIDES:
            ring(m, head, c+v(-.011, -.073, s*.116), X, Y, .044, .009, n=7)
            m.tube(spine, GOLD, v(.014, .938, s*.133), v(.159, .765), .017, n=6, finish=METAL)
        m.oval(spine, GOLD, v(.161, .764), (.037, .067, .04), 8, METAL)
    else:
        for s in SIDES:
            m.oval(spine, skin, v(.133, .806, s*.099), (.098, .121, .119), 9)
    for s in SIDES:
        hand = v(.308, .724+.102*s if royal else .54+.095*s, .302*s)
        elbow = v(.033, .594, .317*s)
        _, wrist = arm(m, spine, s, v(0, .842, (.179 if royal else .231)*s), elbow,
                       hand, .078 if royal else .111, skin, trim, 'UpperArm', palm=royal)
        axis = unit(hand-elbow)
        band = hand*.73+elbow*.27
        if royal:
            m.tube(wrist, GOLD, band-axis*.083, band-axis*.056, .089, n=9, finish=METAL)
            for i in SIDES:
                arc(m, wrist, hand+.035*X, hand+v(.182, .158*i, .031*s), .047*Z)
        else:
            chain(m, wrist, band-.079*Y, band+v(-.091, -.328), 4)


def serpent(m, spine):
    queen = m.name == 'naga-queen'
    scales = '3b567e'
    breast(m, spine, STEEL, .163, .139, MAIL)
    m.loft(spine, GOLD, [(.479*Y, .157, .184), (.553*Y, .116, .144)], 12, METAL)
    m.sun(spine, v(.162, .804), X, .095)
    c = v(.038, 1.052)
    head = portrait(m, spine, c, BONE, INK, EDGE)
    hair = m.bone('Plume', head, c+v(-.068, .067))
    m.oval(hair, INK, c+v(-.054, .069), (.119, .098, .113), 10, FUR)
    for i in range(-4, 5):
        p = c+v(-.109, .093, .015*i)
        m.vane(hair, p, p+v(-.272, -.524+.028*abs(i), .013*i), .054, Z, INK, DARK, FUR, .31)
    m.tube(hair, GOLD, c+v(-.108, .088), c+v(-.146, .033), .086, .071, 8, METAL)
    if queen:
        crown(m, head, c)
    # One low, continuous coil. Offset the terminal sweep behind the near flank.
    tail = m.bone('Tail', 0, v(-.073, .246))
    points = [v(0, .493), v(.153, .266)]
    for i in range(19):
        a = i*.38
        points.append(v(.392*cos(a), .165-.0025*i, -.359*sin(a)))
    points.extend([v(.021, .101, -.492), v(-.292, .142, -.481), v(-.605, .294, -.372)])
    sweep = m.bone('Train', tail, points[13])
    for i, (a, b) in enumerate(zip(points, points[1:])):
        bone = 0 if i < 2 else tail if i < 13 else sweep
        r = .151-.0027*i if i < 18 else .102-.017*(i-18)
        axis = unit(b-a)
        m.tube(bone, scales, a, b, r, r*.98, 9, MAIL)
        m.oval(bone, scales, a, (r*1.06, r*1.25, r*1.06), 8, MAIL)
        if queen and i % 3 == 2:
            p = .5*(a+b)
            m.tube(bone, GOLD, p-.029*axis, p+.029*axis, r*1.09, n=9, finish=METAL)
        if i >= 2:
            m.vane(bone, a+r*Y, b+r*1.46*Y, .053, unit(np.cross(axis, Y)), scales, SILVER, METAL)
    m.spike(sweep, GOLD if queen else scales, points[-1], points[-1]+v(-.136, .17), .048)
    for s in SIDES:
        for i in range(2 if queen else 1):
            hand = v(.196+.078*i, .827-.374*i+.067*s, s*(.33+.077*i))
            upper, wrist = arm(m, spine, s, v(0, .853-.177*i, s*.159), v(-.046, .657-.207*i, s*.293),
                               hand, .065, BONE, GOLD, grip='Sword', label='low' if i else 'high')
            axis = direction((.74+.133*s) if not i else (.251+.106*s))
            edge = np.cross(axis, Z)
            guard = hand+axis*.111
            m.tube(wrist, DARK, hand-axis*.106, guard, .021, n=7)
            m.tube(wrist, GOLD, guard-.096*edge, guard+.096*edge, .019, n=7, finish=METAL)
            m.loft(wrist, SILVER, [(guard, .031, .012), (guard+axis*.38, .031, .014),
                                   (guard+axis*.619+edge*.036, .024, .012, PALE),
                                   (guard+axis*.744+edge*.113, .003, .002, SNOW)], 4, METAL, axis, edge)
            m.sun(upper, v(0, .853-.177*i, s*.227), s*Z, .064)



def giant(m, spine):
    thane = 'thane' in m.name
    storm = m.name == 'thunder-thane'
    titan = m.name == 'titan'
    skin = '98bedc' if thane else 'a7b3c4'
    trim = GOLD if titan or storm else IRON
    chest = SILVER if titan else skin
    material = CLOTH if thane else METAL
    legs(m, .542, .109, .102, skin, STEEL if titan else BOOT if thane else skin, trim, not thane)
    breast(m, spine, chest, .257, .181, material)
    for s in SIDES:
        m.oval(spine, chest, v(.125, .821, s*.104), (.096, .128, .126), 10, material)
        for i in range(3):
            m.oval(spine, chest, v(.132, .605+.057*i, .044*s), (.05, .051, .059), 7, material)
    m.loft(0, ROYAL if thane else IRON, [(.315*Y, .195, .248, trim), (.378*Y, .184, .241),
                                         (.527*Y, .153, .181)], 16, folds=.1)
    m.loft(0, ROYAL if thane else DARK, [(.493*Y, .166, .204, trim), (.518*Y, .171, .207),
                                         (.587*Y, .153, .192)], 12)
    m.tube(0, trim, v(.157, .536), v(.188, .536), .049, .053, 6, METAL)
    c = v(.046, 1.058)
    head = portrait(m, spine, c, skin, PALE if thane else IRON, FROST if thane else EDGE,
                    1.12, thane, material)
    if thane:
        braid(m, head, c, SNOW, trim, v(.247, .649))
        if storm:
            crown(m, head, c)
            arc(m, head, c+v(.159, -.067), v(.265, .667), .07*Z)
        else:
            for s in SIDES:
                arc(m, head, c+v(.108, .047, .035*s), c+v(-.072, .064, .084*s), .021*Y)
        sash = m.bone('Pennon', 0, v(-.08, .525, .15))
        for s in SIDES:
            m.vane(sash, v(-.08, .541, .15), v(-.39+.07*s, .224+s*.088, .251),
                   .072, Z, COBALT, ROYAL, bend=.3)
        pivot, axis = v(.343, .739), direction(1.16)
        weapon = m.bone('Polearm', spine, pivot)
        haft(m, weapon, pivot, axis, .554, storm, True)
    else:
        helm(m, head, c, SILVER if titan else IRON, trim, True)
        if titan:
            m.sun(spine, v(.212, .822), X, .106)
            plume = m.bone('Plume', head, c+.137*Y)
            for i in range(11):
                d = direction(1.07+i*.184)
                p = c+v(-.033, .035)
                m.vane(plume, p+.085*d, p+.312*d, .057, Z, DARK, PALE, FUR, .138)
            for i in range(15):
                a = i*tau/15
                normal = v(cos(a), 0, sin(a))
                p = .549*Y+normal*.174
                m.vane(0, p, p-.271*Y+normal*.107, .075, normal, GOLD, STEEL, METAL, .34)
    for s in SIDES:
        shoulder = v(0, .856, .248*s)
        if thane:
            hand = pivot+.111*s*axis
            elbow = v(.12, .635+.067*s, s*.257)
            upper, wrist = arm(m, spine, s, shoulder, elbow, hand, .104, skin, STEEL, 'Support',
                               weapon=weapon)
            for i in range(2):
                start = shoulder+v(.043, -.059*i, s*.113)
                arc(m, upper, start, start+v(.049, -.113, -.013*s), .045*X)
            band = .35*elbow+.65*hand
            m.tube(wrist, STEEL, band-.037*unit(hand-elbow), band+.041*unit(hand-elbow),
                   .104, .094, 9, METAL)
        else:
            throw = titan and s > 0
            hand = v(.39, .659, .327) if throw else v(.203, .496+.047*s, s*.336)
            elbow = v(.184, .646, .312) if throw else v(-.044, .614, s*.358)
            upper, wrist = arm(m, spine, s, shoulder, elbow, hand, .112, skin, trim,
                               'Throw' if throw else 'Fist', METAL, palm=throw)
            if not throw:
                for i in range(4):
                    m.oval(wrist, skin, hand+v(.079, .044*(i-1.5), .014*s), (.041, .041, .067), 6, METAL)
            if titan:
                for i in range(3):
                    p = shoulder-.043*i*Y
                    r = .161+i*.015
                    m.loft(upper, SILVER, [(p, r, r*.86, GOLD), (p+.029*Y, r, r*.86),
                                           (p+.113*Y, r*.68, r*.58)], 10, METAL)
                m.sun(upper, shoulder+v(0, -.021, .162*s), s*Z, .091)
            if throw:
                origin = hand+v(.079, .067)
                m.oval(wrist, SNOW, origin, (.065, .077, .061), 8, LIGHT)
                # With the shoulder raised by Throw the bolt projects toward +X.
                end = origin+v(.111, -.357)
                arc(m, wrist, origin, end, .074*X, .031)
                for i in SIDES:
                    arc(m, wrist, origin, origin+v(.121, -.201, .102*i), .043*X)
                m.bone('Grip', wrist, end, label='muzzle')
