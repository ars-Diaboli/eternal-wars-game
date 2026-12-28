"""Ash-born combat skins and their wild wolf cousins, in Haven bind space."""
from math import cos, sin, tau

from beasts import barrel, horse_leg
from skin import (BLUE, BRONZE, CLOTH, DARK, FUR, GOLD, IVORY, LIGHT, LINEN,
                  METAL, SHADOW, SIDES, STEEL, TEAM, X, Y, Z, Skin, blend, v)

COAL, SLATE, COPPER = '241e2a', '463843', 'bd7544'
EMBER, FIRE, HOT = 'ff4218', 'ff9c23', 'ffdf69'
HORN, ASH, WINE = 'dbae77', '7e6970', '6e1827'


def hook(m, b, a, bend, tip, radius, paint=COAL, edge=SLATE, n=6):
    m.tube(b, paint, a, bend, radius, radius*.66, n, METAL)
    m.spike(b, edge, bend, tip, radius*.72, LIGHT if edge in (HOT, FIRE) else METAL, n)


def flame(m, b, a, height):
    for i in (-1, 0, 1):
        m.vane(b, a+v(i*.015, -.01, .01*i), a+height*v(-.33+i*.29, 1-.34*abs(i), .28*i),
               .25*height, Z, HOT if not i else EMBER, FIRE, LIGHT, .45)


def link(m, b, p, radius, colour=STEEL, sections=8):
    start = len(m.xyz)
    for i in range(sections):
        d = X*cos(tau*i/sections)+Y*sin(tau*i/sections)
        for side in (Z, -d, -Z, d):
            m.point(b, p+radius*(d+.31*side), colour, METAL)
    for k in range(sections):
        for j in range(4):
            a, c = start+k*4, start+(k+1)%sections*4
            n = (j+1)%4
            m.tris.extend([(a+j, a+n, c+j), (c+j, a+n, c+n)])


def cracks(m, b, anchor, scale, s):
    for i in range(3):
        a = anchor+scale*v(-.51*i, .14 if i%2 else -.17, .01*s)
        p = a+scale*v(-.64, -.41 if i%2 else .41, 0)
        m.vane(b, a, p, .09*scale, s*Z, EMBER, FIRE, LIGHT)


def horse(name):
    wild = name == 'nightmare'
    m = Skin(name, 2.15 if wild else 1.94)
    coat = '292431' if wild else '36313c'
    barrel(m, coat, [(-.45, .54, .073, .095), (-.36, .51, .195, .17),
                     (-.20, .49, .157, .163), (.02, .47, .187, .181),
                     (.20, .51, .19, .20), (.29, .51, .153, .15), (.35, .50, .116, .11)])
    neck = m.bone('Neck', 0, v(.23, .55))
    m.loft(neck, coat, [(v(.20, .47), .135, .125, coat, 0),
                        (v(.24, .65), .175, .152), (v(.28, .81), .16, .131),
                        (v(.35, .94), .13, .11), (v(.42, 1.01), .087, .09)], 12, FUR)
    skull = m.bone('Skull', neck, v(.407, .93))
    jaw = m.bone('Jaw', skull, v(.435, .872))
    m.loft(skull, coat, [(v(.345, .975), .08, .069), (v(.433, .945), .129, .114),
                         (v(.513, .934), .097, .092), (v(.573, .843), .067, .071),
                         (v(.637, .77), .077, .081, SLATE), (v(.657, .738), .052, .061)],
           10, FUR, X-Y, Z)
    m.loft(jaw, coat, [(v(.424, .882), .091, .09), (v(.509, .783), .063, .055),
                       (v(.589, .683), .043, .063, ASH)], 9, FUR, X-Y, Z)
    anchor = v(-.395, .632)
    tail = m.bone('Tail', 0, anchor)
    for i in range(-5, 6):
        mid = v(-.635-.011*i, .464+.022*i, .014*i)
        end = mid+v(-.211 if wild else -.097, -.186, -.007*i)
        m.vane(tail, anchor, mid-.09*Y, .08, Z, COAL, coat, FUR, .53)
        m.vane(tail, mid+.101*Y, end, .057, Z, coat, SLATE, FUR, .68)
        if i%3 == 0:
            m.vane(tail, end+.071*X+.059*Y, end-.049*X, .03, Z, EMBER,
                   FIRE if wild else WINE, LIGHT)
    for s in SIDES:
        for front in (False, True):
            horse_leg(m, coat, s, front, False)
            hoof = len(m.joints)-1
            base = m.joints[hoof][2]+v(.037-.018*s if front else .079+.028*s, -.252)
            m.tube(hoof, EMBER, base, base+.035*Y, .059, .053, 8, LIGHT)
            flame(m, hoof, base+v(-.04, .023, .025*s), .089 if wild else .042)
        ear = v(.38, 1.004, .056*s)
        m.spike(skull, coat, ear, ear+v(-.06, .128, .039*s), .045, FUR)
        hook(m, skull, v(.482, 1.006, .06*s), v(.47, 1.119, .101*s),
             v(.194 if wild else .386, 1.269 if wild else 1.16, .13*s), .051,
             COAL if wild else HORN, SLATE if wild else IVORY, 8)
        m.oval(skull, EMBER, v(.523, .947, .092*s), (.027, .027, .017), 8, LIGHT)
        m.oval(skull, SHADOW, v(.669, .788, .059*s), (.027, .025, .02))
        m.vane(skull, v(.449, 1.002, .092*s), v(.579, .946, .087*s), .029, Z*s,
               SLATE, COAL, METAL)
        if wild:
            m.spike(skull, IVORY, v(.593, .762, s*.052), v(.549, .66, s*.054), .021)
        for i in range(8):
            root = v(.327-.025*i, 1.017-.034*i, .037*s)
            m.vane(neck, root+.041*X, root+v(-.245 if wild else -.17, -.084, .067*s),
                   .062, Z*s, COAL, SLATE, FUR, .55)
            if wild or i%3 == 0:
                flame(m, neck, root-.035*X, .078 if wild else .033)
        for i in range(3):
            top = v(.286-.048*i, .642, (.149+.026*i)*s)
            m.vane(0, top, top+v(-.073, -.248, .043*s), .047, s*Z, BLUE, BLUE, TEAM, .51)
        if wild:
            for x in (-.31, .213):
                p = v(x, .59, .168*s)
                m.oval(0, BRONZE, p, (.196, .194, .098), 10, METAL)
                m.oval(0, COAL, p+.019*s*Z, (.184, .169, .103), 9, METAL)
                for i in range(-1, 2):
                    a = p+v(.086*i, .083, .055*s)
                    m.spike(0, COPPER, a, a+v(-.073, .128-.027*abs(i), .10*s), .043)
                cracks(m, 0, p+v(.062, 0, .121*s), .088, s)
    return m


def canine(name):
    wolf = name in ('wolf', 'dire-wolf')
    dire, triple = name == 'dire-wolf', name == 'cerberus'
    heavy = dire or triple
    coat = {'wolf': '847f7e', 'dire-wolf': '302f3c', 'cerberus': 'df3f1b',
            'hell-hound': '814730'}[name]
    ruff = (DARK if dire else 'bcb4a7') if wolf else COAL
    m = Skin(name, 1.55 if wolf else 2.25)
    lift = .055 if heavy else 0
    barrel(m, coat, [(-.454, .456, .071, .078), (-.364, .45, .151, .146),
                     (-.231, .47, .132, .13), (-.087, .473, .137, .134),
                     (.098, .47+lift, .207+lift, .192+lift), (.246, .478+lift, .208+lift, .184+lift),
                     (.36, .506, .11, .13)])
    tail = m.bone('Tail', 0, v(-.397, .508))
    tip = v(-.964 if triple else -.808, .448 if not wolf else .238)
    m.loft(tail, coat, [(v(-.389, .525), .059, .05), (v(-.56, .421), .074, .059),
                        (v(-.69, .313), .077 if wolf else .046, .044),
                        (tip, .024, .023, FIRE if triple else ruff)], 7, FUR, -X, Z)
    for i in range(6):
        if wolf:
            m.vane(tail, v(-.454, .498), tip+v(-.014*i, .041*i-.131, .043*sin(i)),
                   .078, Z, coat, ruff, FUR, .58)
        else:
            m.spike(tail, COAL, v(-.465-.052*i, .475-.027*i),
                    v(-.584-.055*i, .556-.028*i), .042)
    if triple:
        flame(m, tail, tip, .165)
    for s in SIDES:
        for front in (False, True):
            hip = v(.225 if front else -.33, .495 if front else .441, s*(.166+lift if front else .113))
            knee = v(.237-.071*s if front else -.451+.067*s, .201, hip[2]+s*.04)
            ankle = knee+v(.095 if front else .041, -.146, s*.017)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
            shank = m.bone('Hoof' if front else 'Hock', leg, knee, s)
            m.loft(leg, coat, [(knee, .052, .048), ((hip+knee)/2+X*(-.038 if front else .077), .092, .081),
                               (hip, .128, .097), (hip+.103*Y, .084, .068)], 8, FUR)
            paw = coat if wolf or triple else COAL
            m.tube(shank, paw, knee+.024*Y, ankle, .056, .038, 7, FUR)
            m.oval(shank, paw, ankle+.029*X, (.086, .066, .068), 7, FUR)
            for i in range(-1, 2):
                toe = ankle+v(.081-.018*abs(i), -.021, .04*i)
                m.oval(shank, paw, toe, (.046, .041, .032), 5, FUR)
                m.spike(shank, SHADOW, toe+.015*X, toe+v(.061, -.029), .019)
            if not wolf:
                m.oval(leg, COAL, hip+.048*s*Z, (.146, .18, .082), 8, METAL)
                cracks(m, leg, hip+v(.073, .013, .133*s), .11, s)
                if front:
                    m.tube(shank, BLUE, knee, knee+.34*(ankle-knee), .062, .056, 8, TEAM)
                for i in range(3):
                    a = hip+v(-.057*i, .083-.042*i, .086*s)
                    hook(m, leg, a, a+v(-.048, .057, .044*s), a+v(-.163, .109, .058*s), .049)
        m.vane(0, v(.146, .633, s*(.14+lift)), v(-.043, .404, s*(.217+lift)), .062,
               s*Z, BLUE, BLUE, TEAM, .8)
    for i in range(8):
        p = v(.31-.089*i, .622-.014*i+lift)
        h = (.209 if heavy else .155)-i*.012
        if wolf:
            for s in SIDES:
                m.vane(0, p+.049*s*Z, p+v(-.19, h, .083*s), .074, s*Z, coat, ruff, FUR, .37)
        else:
            hook(m, 0, p, p+v(-.05, .079), p+v(-.143, h), .069)
    for side in ((-1, 0, 1) if triple else (0,)):
        dog_head(m, side, coat, ruff, wolf, dire, triple)
    return m


def dog_head(m, s, coat, ruff, wolf, dire, triple):
    base = v(.204, .535, .131*s)
    p = v(.475-.088*abs(s), (.779 if dire else .698) if wolf else .598-.083*abs(s), .32*s)
    neck = m.bone('Bite', 0, base, s)
    m.tube(neck, coat, base-.065*X, p, .193 if dire else .157, .123, 10, FUR)
    if dire:
        m.tube(neck, HORN, p-v(.14, .125), p-v(.094, .073), .182, .161, 11, METAL)
    skull = m.bone('Skull', neck, p-.044*X, s)
    jaw = m.bone('Jaw', skull, p-.052*Y, s)
    def at(x, y, z=0):
        return p+v(x-.37*z*s, y, z+.37*x*s)
    m.loft(skull, coat, [(at(-.119, .018), .111, .123), (at(0, .016), .144, .146),
                         (at(.095, .023), .097, .118), (at(.169, -.01), .054, .081),
                         (at(.273, -.033), .041, .067, ruff)], 9, FUR, X+.37*s*Z, Y)
    m.oval(skull, SHADOW, at(.268, -.001), (.044, .034, .065))
    m.tube(jaw, ruff if wolf else coat, at(.012, -.086), at(.242, -.148), .069, .046)
    m.tube(jaw, WINE if wolf else EMBER, at(.073, -.076), at(.247, -.121), .053, .031,
           6, CLOTH if wolf else LIGHT)
    for t in SIDES:
        m.oval(skull, 'b1f789' if wolf else FIRE, at(.096, .044, .108*t), (.026, .024, .019), 6, LIGHT)
        m.tube(skull, ruff, at(.126, .056, .084*t), at(.031, .108, .117*t), .023, .039)
        for i in range(4):
            a = at(.217-.038*i, -.062, (.051+i*.009)*t)
            m.spike(skull, IVORY, a, a-v(.014, .102 if not i else .053), .019, METAL, 4)
        if wolf:
            m.spike(skull, coat, at(-.041, .095, .078*t), at(-.108, .252, .126*t), .071, FUR)
            for i in range(4 if dire else 3):
                m.vane(skull, at(.029, .081-i*.034, .089*t),
                       at(-.186, .061-.072*i, .191*t), .063, Z*t, coat, ruff, FUR, .67)
            if dire:
                m.vane(skull, at(.134, .048, .088*t), at(.191, -.052, .085*t),
                       .009, Z*t, ASH, '9f6051')
        else:
            if t > 0:
                m.oval(skull, COAL, at(-.032, .086), (.147, .099, .134), 7, METAL)
            for i in range(3):
                a = at(.036-.075*i, .117-.021*i, .077*t)
                hook(m, skull, a, a+v(-.041, .065, .033*t),
                     a+v(-.16, .16 if triple else .104, .076*t), .044)
            if triple:
                for i in range(3):
                    link(m, jaw, at(.009-.019*i, -.114-.058*i, .094*t), .038, DARK, 6)


def bat(m, spine, root, s, span, burning, skeletal=False):
    """Five phalanges with separate arched webs, or a thorned bare skeleton."""
    wrist = root+span*v(-.135, .45, .32*s)
    elbow = root+span*v(-.231, .158, .147*s)
    arm = m.bone('Wing', spine, root, s)
    hand = m.bone('Forewing', arm, wrist, s)
    scale = 1.4 if skeletal else 1
    m.tube(arm, COAL, root+.03*X, elbow, .047*scale, .037*scale)
    m.tube(arm, SLATE, elbow, wrist, .038*scale, .026*scale)
    m.spike(hand, COAL, wrist-.026*Y, wrist+v(.025, .134, .071*s), .036)
    m.spike(arm, COAL, elbow+.03*X, elbow+v(-.12, .04, .035*s), .039)
    tips = [(-.26, .56, .64), (-.47, .283, .763), (-.536, .036, .661),
            (-.485, -.129, .429), (-.343, -.211, .234)]
    previous = None
    for i, coords in enumerate(tips):
        x, y, z = coords
        tip = root+span*v(x, y, s*z)
        joint = wrist+.57*(tip-wrist)+span*v(.022, .078, .049*s)
        hook(m, hand, wrist, joint, tip, (.033-.002*i)*scale, COAL,
             EMBER if burning and not skeletal else SLATE, 5)
        if skeletal:
            m.spike(hand, SLATE, joint, joint+v(-.066, .124, .071*s), .027)
            if burning:
                flame(m, hand, joint, .133)
            continue
        if previous is not None:
            old, end = previous
            # A web with a hollow trailing edge and a raised central fold.
            centre = (old+joint+wrist)/3+v(-.047, .019, -.027*s)
            hollow = .33*end+.33*tip+.34*centre
            edge = (wrist, old, end, hollow, tip, joint)
            first = m.point(hand, centre, WINE if burning else 'a43939', CLOTH)
            for j, p in enumerate(edge):
                colour = EMBER if burning and j in (2, 3, 4) else '50182a'
                m.point(hand, p, colour, CLOTH)
                m.tris.append((first, first+1+j, first+1+(j+1)%6))
        previous = joint, tip
    if not skeletal:
        # Skin the inner web to all three bones to keep it taut on the downstroke.
        fold = m.point(blend(arm, hand, .41), (joint+root+elbow)/3, WINE, CLOTH)
        edge = ((spine, root), (arm, elbow), (hand, wrist), (hand, joint), (hand, tip),
                (blend(hand, spine, .54), root+v(-.18, -.104, .11*s)),
                (spine, root+v(-.047, -.169)))
        for i, (bone, p) in enumerate(edge):
            m.point(bone, p, '59192b' if i != 5 or not burning else EMBER, CLOTH)
            m.tris.append((fold, fold+1+i, fold+1+(i+1)%len(edge)))


def horns(m, skull, face, s, size, paint, tip, crowned=False):
    a = face+v(.028, .066, s*.053)
    bend = a+size*v(-.068, .121, .069*s)
    peak = bend+size*v(-.111, .071, .018*s)
    m.loft(skull, paint, [(a, .047, .041), ((a+bend)/2, .042, .036),
                           (bend, .031, .03), (peak, .015, .015, tip)],
           7, METAL, peak-a, Z)
    m.spike(skull, tip, peak, peak+size*v(.024, .077), .017)
    if crowned:
        for i in (.32, .62, .92):
            p = a+i*(bend-a)
            r = .052-i*.016
            m.tube(skull, GOLD, p, p+.12*(bend-a), r, r, 7, METAL)


def goat_legs(m, s, coat, spread, knee_y, bulky=False, rocky=False, boots=False):
    hip = v(-.021, .524, s*spread*.72)
    knee = v(.12-.071*s, knee_y, s*spread*1.14)
    hock = v(-.114-.102*s, .145, s*spread*1.21)
    foot = hock+v(.091, -.083)
    thigh = m.bone('Thigh', 0, hip, s)
    leg = m.bone('Shin', thigh, knee, s)
    ankle = m.bone('Hoof', leg, hock, s)
    size = 1.55 if bulky else 1
    shin = COAL if rocky or boots else coat
    m.loft(thigh, coat, [(knee-.013*Y, .062*size, .058*size),
                          ((knee+hip)*.5, .091*size, .078*size),
                          (hip, .082*size, .081*size), (hip+.058*Y, .072*size, .047*size)],
           7, CLOTH, hip-knee, Z)
    m.loft(leg, shin, [(hock, .046*size, .04*size),
                       (.69*knee+.31*hock, .085*size, .06*size),
                       (knee, .063*size, .063*size)], 7, METAL if boots or rocky else CLOTH,
           knee-hock, Z)
    m.oval(leg, shin, knee, (.077*size, .076*size, .067*size), 6)
    m.tube(ankle, shin, hock+.016*Y, foot, .052*size, .04*size)
    if bulky:
        for i in SIDES:
            p = foot+v(.032, -.062, .046*i)
            m.loft(ankle, COAL, [(p, .097, .046), (p+.029*Y, .099, .045, SLATE),
                                 (foot+.019*Y+.021*i*Z, .064, .043)], 6, METAL)
    else:
        m.oval(ankle, shin, foot+v(.031, -.019), (.084, .054, .061), 6)
        for i in (-1, 0, 1):
            toe = foot+v(.074-.012*abs(i), -.021, .035*i)
            m.spike(ankle, SLATE if boots else SHADOW, toe, toe+v(.086, -.037, .014*i), .025)
    if rocky:
        for i in range(3):
            p = knee+v(-.076*i, -.052*i, s*.066)
            m.spike(leg, SLATE, p, p+v(-.11, .129, .057*s), .056)
        cracks(m, leg, knee+v(.018, -.035, .102*s), .095, s)
    if boots:
        m.tube(thigh, SLATE, knee, .62*hip+.38*knee, .066, .089, 7, METAL)
        m.spike(leg, COAL, knee, knee+v(.073, .099, .046*s), .044)
    return thigh, leg, knee


def maw(m, head, p, s, wide, length, skin, tusks=False, glow=False, eyes=True):
    """Wedge-shaped upper muzzle, separate hinged lower jaw and interleaving teeth."""
    if s == -1:
        jaw = m.bone('Jaw', head, p+v(.012, -.034))
        m.loft(head, skin, [(p-.105*X, .108, wide*.68), (p, .137, wide),
                            (p+v(.097, .012), .1, wide*.92),
                            (p+v(length, -.009), .061, wide*.72)], 9, CLOTH, X, Y)
        m.loft(jaw, skin, [(p+v(-.025, -.071), .061, wide*.63),
                           (p+v(length*.62, -.113), .047, wide*.9),
                           (p+v(length-.008, -.133), .028, wide*.61)],
               7, CLOTH, X, Y)
        m.tube(jaw, EMBER if glow else SHADOW, p+v(.049, -.063), p+v(length-.021, -.093),
               wide*.61, wide*.43, 7, LIGHT if glow else CLOTH)
    if eyes:
        eye = p+v(.102, .042, s*wide*.86)
        m.oval(head, HOT, eye, (.032, .024, .019), 6, LIGHT)
        m.tube(head, skin, eye+v(.03, .005, -.014*s), eye+v(-.072, .052, -.003*s), .021, .044)
        m.oval(head, SHADOW, p+v(length, .006, s*wide*.36), (.011, .021, .016), 5)
    for i in range(5):
        a = p+v(length-.017-i*length*.166, -.056, s*wide*(.62+.059*i))
        m.spike(head, IVORY, a, a+v(-.006, -.08 if i%2 else -.057, s*.009), .018, METAL, 4)
    for i in range(2):
        a = p+v(length, -.042, s*wide*(.11+.264*i))
        m.spike(head, IVORY, a, a+v(.008, -.056), .017, METAL, 4)
    if tusks:
        a = p+v(length-.022, -.037, s*wide*.66)
        hook(m, head, a, a+v(.019, -.111, .03*s),
             a+v(-.044, -.208 if glow else -.17, .032*s), .034,
             HORN, HOT if glow else IVORY)


def brute(name):
    rock = name in ('juggernaut', 'ravager')
    big = name in ('horned-overseer', 'ravager')
    molten = name == 'ravager'
    skin = {'juggernaut': 'ab6844', 'ravager': 'eb441d', 'horned-overseer': '92212a',
            'horned-demon': 'cb4827'}[name]
    m = Skin(name, 2.92 if rock else 1.63)
    spine = m.bone('Spine', 0, v(-.04, .46))
    shoulder = v(.057, .866 if rock else .807)
    head = shoulder+v(.291, -.037)
    skull = m.bone('Skull', spine, head-.137*X)
    width = .351 if rock else .296
    m.loft(spine, skin, [(v(-.062, .368), .128, .15, skin, 0),
                         (v(-.088, .539), .18, .236, skin, blend(0, spine, .55)),
                         (shoulder-.182*Y, .246, width*.86),
                         (shoulder-.054*Y, .271, width), (shoulder+.085*Y, .222, width*.81),
                         (shoulder+.155*Y, .141, width*.46)], 12)
    m.tube(spine, skin, shoulder, head, .179, .121, 9)
    for s in SIDES:
        thigh, leg, knee = goat_legs(m, s, skin, .174, .312, True, rock)
        maw(m, skull, head, s, .162 if rock else .151, .211 if rock else .171, skin, rock, molten)
        pivot = head+v(-.043, .075, s*.105)
        radius = .155 if big else .129
        last = pivot
        for i in range(11):
            a = 1.24-i*.52
            p = pivot+radius*v(.073-cos(a), -.48+sin(a), s*(.33+.053*i))
            r = .068-.004*i
            m.tube(skull, HORN if i%2 == 0 else LINEN, last, p, r, .84*r, 7, METAL)
            last = p
        m.spike(skull, HOT if molten else IVORY, last, last+v(-.089, .038, -.061*s), .031)
        if big:
            a = head+v(.032, -.042, .116*s)
            hook(m, skull, a, a+v(.035, -.112, .076*s), a+v(.142, -.164, .071*s),
                 .047, HORN, HOT if molten else IVORY)
            for i in range(3):
                a = head+v(.045-.047*i, .077, s*(.038+i*.026))
                m.spike(skull, FIRE if molten else HORN, a, a+v(-.047, .135, .014*s), .037)
                if not rock:
                    m.vane(leg, knee+v(-.048*i, -.02, .083*s), knee+v(-.082*i, -.178, .10*s),
                           .058, Z*s, ASH, SLATE, FUR)
        m.oval(spine, skin, shoulder+v(.147, -.104, .159*s), (.164, .16, .183), 9)
        root = shoulder+width*.93*s*Z
        elbow = root+v(.014, -.34, .163*s)
        palm = v(.413-.051*s, .184 if rock else .115, elbow[2]-.03*s)
        arm = m.bone('Fist', spine, root, s)
        m.oval(arm, skin, root, (.221, .237, .202), 9)
        m.loft(arm, skin, [(elbow, .117, .147), ((elbow+root)/2, .173, .157),
                           (root, .142, .14)], 9, CLOTH, root-elbow, X)
        m.loft(arm, COAL if rock else skin, [(elbow+.059*Y, .109, .113),
               (elbow, .154, .161), (elbow*.55+palm*.45, .178, .152),
               (palm, .138, .126)], 9, METAL if rock else CLOTH, palm-elbow, Z)
        cuff = .35*elbow+.65*palm
        m.tube(arm, BLUE, cuff, cuff+.16*(palm-elbow), .171, .161, 8, TEAM)
        if not rock:
            m.tube(arm, DARK, cuff-.127*(palm-elbow), cuff, .192, .173, 9, METAL)
            if big:
                link(m, arm, cuff+.178*s*Z, .063)
        else:
            for i in range(5):
                a = elbow+v(.087*i, -.054*i, s*.105)
                hook(m, arm, a, a+v(-.063, .085, .093*s),
                     a+v(-.153, .196, .151*s), .085)
            cracks(m, arm, cuff+.158*s*Z, .149, s)
            cracks(m, spine, shoulder+v(.097, .081, width*.792*s), .127, s)
        for i in range(4):
            finger = palm+v(.076-.022*abs(i-1), 0, (i-1.5)*.069)
            m.oval(arm, SLATE if rock else skin, finger, (.099, .144, .057), 6)
            if rock:
                m.spike(arm, COAL, finger+.05*X, finger+v(.144, .075), .045)
        for i in range(4 if molten else 3):
            p = root+v(.072-.086*i, .103, s*(.132-.05*i))
            m.spike(arm, SLATE if rock else HORN, p, p+v(-.089, .275 if molten else .132, .109*s), .073)
    for i in range(5):
        root = shoulder+v(-.072*i, .093-.014*i*i)
        m.spike(spine, COAL if rock else HORN, root, root+v(-.193, .179), .083)
    if big:
        flame(m, skull, head+.102*Y, .108)
        if not rock:
            for i in range(-2, 3):
                m.vane(skull, head+v(.11, -.118, .018*i), head+v(.057, -.263, .028*i),
                       .032, Z, ASH, SLATE, FUR)
    return m


def tail(m, s, colour, thick=False, burning=False):
    root = v(-.079, .544, .048*s)
    bone = m.bone('Tail', 0, root, s)
    path = [root, v(-.247, .45, .083*s), v(-.421, .217, .13*s),
            v(-.602, .158, .239*s), v(-.716, .231, .383*s), v(-.69, .357, .424*s)]
    if not thick:
        path[-2:] = [v(-.544, .241, .451*s), v(-.409, .341, .534*s)]
    radius = .122 if thick else .032
    for i, (a, end) in enumerate(zip(path, path[1:])):
        m.tube(bone, colour, a, end, radius, .78*radius, 6, LIGHT if burning else CLOTH)
        if thick:
            m.spike(bone, COAL, a, a+v(-.121, .108, .018*s), radius*.71)
        radius *= .78
    m.spike(bone, EMBER if burning else COAL, path[-1]-.024*Y, path[-1]+v(.086, .124, .041*s),
            .058, LIGHT if burning else METAL, 4)


def pole(m, hand, palm, scythe=False, little=False):
    haft = m.bone('Pike', hand, palm)
    axis = Y+.237*X
    butt, crown = palm-.691*axis, palm+(.586 if little else .682)*axis
    metal = COPPER if little else COAL
    m.tube(haft, metal, butt, crown, .024, .022, 8, METAL)
    m.tube(haft, GOLD, crown-.111*axis, crown, .029, .042, 7, METAL)
    m.spike(haft, metal, butt+.024*Y, butt-.072*Y, .036)
    if scythe:
        blade = [(crown-.142*X, .041, .023), (crown, .121, .036),
                 (crown+v(.159, .046), .117, .026),
                 (crown+v(.32, .024), .085, .021),
                 (crown+v(.505, -.056), .058, .014),
                 (crown+v(.668, -.23), .006, .004, FIRE)]
        m.loft(haft, SLATE, blade, 6, METAL, X-.24*Y, Y)
        for i in range(len(blade)-1):
            a, b = blade[i:i+2]
            m.tube(haft, FIRE, a[0]-a[1]*Y, b[0]-b[1]*Y, .018, .013, 5, LIGHT)
        for i in range(3):
            a = crown+v(.026*i, .066-.11*i)
            m.spike(haft, GOLD, a, a+v(-.182, -.036), .044)
        m.oval(haft, EMBER, crown, (.071, .072, .057), 9, LIGHT)
    else:
        for i in (-1, 0, 1):
            x = i*(.093 if little else .142)
            bend = crown+v(x, .068)
            m.tube(haft, metal, crown-.041*Y, bend, .029, .023, 6, METAL)
            m.spike(haft, metal, bend-.019*Y, bend+v(-.019*i, .177 if i else .251), .04)
            if not little:
                m.tube(haft, GOLD, bend-.013*Y, bend+.018*Y, .036, .031, 7, METAL)
                m.spike(haft, GOLD, bend+.052*Y, bend+v(.052, -.033), .018)


def cleaver(m, hand, palm, burning):
    blade = m.bone('Cleaver', hand, palm)
    d = v(.38, -.93)
    guard = palm+.177*d
    m.tube(blade, COPPER, palm-.16*d, guard, .032, .034, 8, METAL)
    m.spike(blade, COAL, palm-.115*d, palm-.254*d, .056)
    edge = v(.93, .38)
    link(m, blade, guard, .097, COPPER, 12)
    m.tube(blade, SLATE, guard-.198*edge, guard+.203*edge, .038, .046, 7, METAL)
    m.loft(blade, COAL, [(guard+.057*d, .072, .028), (guard+.142*d, .133, .049),
                         (guard+.174*d, .103, .049), (guard+.348*d, .102, .042),
                         (guard+.445*d+.029*edge, .136, .043, SLATE),
                         (guard+.546*d+.103*edge, .006, .005)], 6, METAL, d, edge)
    for i in range(3):
        a = guard+(.171+.062*i)*d
        m.tube(blade, DARK if not burning else EMBER, a-.122*edge, a+.106*edge+.059*d,
               .019, .019, 6, LIGHT if burning else METAL)
        link(m, blade, a-.117*edge, .046, STEEL, 6)
    for s in SIDES:
        hook(m, blade, guard+.173*s*edge, guard+.237*s*edge, guard+.248*s*edge+.103*d, .045)
    if burning:
        flame(m, blade, palm+.032*Z, .184)


def talons(m, b, hand, s, length, colour, bright=False):
    for i in range(-1, 2):
        root = hand+v(.015, -.01, .036*i)
        end = root+v(.093-.017*abs(i), -.031, .047*i)
        m.tube(b, colour, root, end, .023, .017, 5)
        hook(m, b, end, end+length*v(.376, -.45, i*.12),
             end+length*v(-.112, -.91, i*.21), .025,
             HORN if length > .18 else COAL, HOT if bright else SLATE, 5)
    m.spike(b, colour, hand, hand+v(.072, .046, -.054*s), .021)


def humanoid_head(m, spine, face, skin, style, elite):
    devil, witch = style == 'devil', style == 'witch'
    head = m.bone('Skull', spine, face-.071*Y)
    m.loft(head, skin, [(face+v(.033, -.108), .044, .044), (face+v(.024, -.052), .069, .067),
                        (face, .091, .084), (face+.067*Y, .087, .077),
                        (face+.102*Y, .046, .044)], 9)
    m.spike(head, skin, face+.082*X, face+v(.117, -.041), .023)
    m.vane(head, face+v(.087, -.058, -.039), face+v(.087, -.057, .039),
           .012, X, WINE, SHADOW)
    for s in SIDES:
        eye = face+v(.079, .007, .041*s)
        m.oval(head, HOT, eye, (.011, .012, .021), 5, LIGHT)
        m.vane(head, eye+v(.012, .011, -.029*s), eye+v(-.027, .031, .035*s),
               .016, X, COAL, WINE)
        m.spike(head, skin, face+v(-.005, -.014, .062*s), face+v(-.078, .058, .166*s), .037)
        scale = (1.22 if elite else .91) if devil else (.76 if elite else .52)
        horns(m, head, face, s, scale, HORN if witch and not elite else COAL,
              GOLD if witch or devil and elite else SLATE, devil and elite)
        if witch:
            for i in range(5):
                p = face+v(-.024+.013*i, .092-.013*i, .027*s)
                tip = p+v(-.298+.054*i, -.268-.028*i, (.071+.016*i)*s)
                m.vane(head, p, tip, .079, s*Z, 'ae2921', FIRE if elite else 'e8451f',
                       LIGHT if elite and i%2 else FUR, .64)
        elif devil:
            for i in range(3):
                p = face+v(.079, -.068, .014*i*s)
                m.vane(head, p, p+v(-.015, -.149+.024*i, .014*s), .028, Z*s, COAL, SLATE, FUR)
                if elite:
                    a = face+v(.067-.026*i, .061, .031*i*s)
                    m.spike(head, COAL, a, a+v(-.021, .162-.024*i, .016*i*s), .031)
    if devil and elite:
        m.tube(head, GOLD, face+.047*Y, face+.073*Y, .093, .089, 10, METAL)
    if witch:
        m.oval(head, 'b82c14', face+v(-.017, .077), (.101, .064, .093), 7, FUR)
    return head


def humanoid(name):
    style = {'imp': 'imp', 'familiar': 'imp', 'devil': 'devil', 'arch-devil': 'devil',
             'succubus': 'witch', 'succubus-mistress': 'witch', 'tormentor': 'rake',
             'lacerator': 'rake', 'pit-lord': 'pit', 'pit-fiend': 'pit'}[name]
    elite = name in ('familiar', 'arch-devil', 'succubus-mistress', 'lacerator', 'pit-lord')
    witch, devil, imp = style == 'witch', style == 'devil', style == 'imp'
    rake, pit = style == 'rake', style == 'pit'
    base, upgrade, metres, height, lean, width = {
        'imp': ('c93c2b', '943339', 1.01, .847, .106, .14),
        'devil': ('ab2927', '721329', 2.45, 1.032, .028, .209),
        'witch': ('df9c71', 'd67e57', 1.57, .981, .012, .128),
        'rake': ('be332b', '761d2a', 1.85, .943, .123, .17),
        'pit': ('ab4e2c', 'e14720', 2.83, .924, .139, .273),
    }[style]
    skin = upgrade if elite else base
    m = Skin(name, metres)
    spine = m.bone('Spine', 0, v(-.018, .568))
    shoulder = v(lean, height)
    belly = v(-.021, .645)
    chest = COAL if witch or devil and elite else skin
    radius = width*.77
    m.loft(spine, skin, [(v(-.041, .462), radius*.76, width*.49, skin, 0),
                         (v(-.033, .544), radius*.96, .14 if witch else width*.84, chest, 0),
                         (belly, radius*.77, width*.61, skin, blend(0, spine, .55)),
                         (shoulder-.172*Y, radius*.96, width*.82, chest),
                         (shoulder-.065*Y, radius*1.14, width*1.12, chest),
                         (shoulder, radius, width, chest),
                         (shoulder+.052*Y, radius*.74, width*.62, chest)], 10)
    face = shoulder+(v(.251, .028) if pit else v(.18, .076) if rake else v(.044, .151))
    m.tube(spine, skin, shoulder, face, radius*.84, radius*.56, 8)
    if witch or devil:
        m.tube(0, COAL, v(-.032, .543), v(-.022, .62), .154, .133, 10, METAL)
        m.tube(0, GOLD if devil else COPPER, v(-.027, .592), v(-.023, .608), .147, .144, 9, METAL)
        m.oval(0, FIRE if elite else GOLD, v(.124, .584), (.014, .05, .044), 6, METAL)
    if pit or rake:
        head = m.bone('Skull', spine, face-.087*X)
    else:
        head = humanoid_head(m, spine, face, skin, style, elite)
    if not rake:
        if witch and elite:
            tail(m, -1, EMBER, burning=True)
        tail(m, 1, EMBER if witch else skin, pit, witch and elite)
    if imp and elite:
        m.tube(spine, COPPER, shoulder+.038*Y, shoulder+.076*Y, .105, .096, 9, METAL)
    for s in SIDES:
        if not rake:
            bat(m, spine, shoulder+v(-.07, -.043, .088*s), s,
                1.19 if devil else .87 if witch else 1.05, elite, pit)
        thigh, leg, knee = goat_legs(m, s, skin, width*.79 if pit else .126,
                                     .323 if witch or rake else .287, pit, False, witch)
        if pit or rake:
            maw(m, head, face, s, .135, .245 if pit else .15, skin, False, elite, pit)
            for i in range(4 if elite else 3):
                a = face+v(.094-i*.047, .074, s*(.034+.029*i))
                hook(m, head, a, a+v(-.053, .087, s*.035),
                     a+v(-.21 if pit else -.11, .219 if elite else .137, s*.057),
                     .047 if pit else .032, COAL if pit else HORN, HOT if elite else SLATE if pit else IVORY, 5)
            if pit and elite:
                flame(m, head, face+v(-.062, .159, .064*s), .146)
            if rake:
                hook(m, leg, knee, knee+v(.064, .065, .018*s),
                     knee+v(.098, .17 if elite else .116, .041*s), .03, HORN, HOT if elite else IVORY)
        if pit or devil or rake:
            m.oval(spine, chest, shoulder+v(radius*.62, -.083, width*.47*s),
                   (radius*.61, .095, width*.58), 8)
            for i in range(3):
                p = shoulder+v(radius*.75-.029*i, -.181-.05*i, .042*s)
                m.oval(spine, skin, p, (.047, .044, .059), 6)
            if devil and elite:
                # Articulated skirt lames over the hips, with a matching gold gorget.
                for i in range(3):
                    root = v(.003, .616-.07*i, s*(.137+.019*i))
                    m.vane(0, root+.036*Y, root+v(-.047, -.169, .046*s),
                           .119, Z*s, COAL, GOLD, METAL, .21)
                m.tube(spine, GOLD, shoulder+v(.127, -.044, .179*s),
                       shoulder+v(.181, -.146, .012*s), .017, .024, 7, METAL)
            if pit:
                cracks(m, spine, shoulder+v(.08, -.058, .287*s), .097, s)
        elif imp:
            for i in range(3):
                p = shoulder+v(.078-.029*i, -.088-.038*i, .048*s)
                m.vane(spine, p, p+v(-.089, -.048, .093*s), .024, Z*s, skin,
                       EMBER if elite else WINE, LIGHT if elite else CLOTH, .38)
        root = shoulder+v(0, 0, width*s)
        polearm = (devil or name == 'familiar') and s == 1
        blade = pit and s == 1
        cast = witch and s < 0 or name == 'pit-lord' and s < 0
        elbow = root+v(-.018, -.217, .178*s if rake else .057*s)
        palm = elbow+v(.219, -.124, .14*s if rake else .042*s)
        if polearm:
            elbow += v(.121, .045, 0)
            palm = v(.473 if imp else .421, .809, .241 if imp else .28)
        if blade:
            elbow += v(-.044, .015, .048*s)
            palm = v(.449, .769, .412)
        if cast:
            elbow = root+v(.167, -.163, .057*s)
            palm = elbow+v(.223, -.021, .042*s)
        if rake:
            palm += v(.034, -.083)
        arm = m.bone('Cast' if cast else 'UpperArm', spine, root, s)
        hand = m.bone('Grip' if cast else 'Elbow', arm, elbow, s)
        r = .098 if pit else .076 if devil else .05
        m.loft(arm, skin, [(elbow, r*.79, r*.78), (.59*elbow+.41*root, r*1.13, r),
                           (root, r*1.19, r*1.17), (root+.057*Y, r*.91, r*.89)], 7,
               CLOTH, root-elbow, X)
        gauntlet = COAL if witch and s > 0 or devil and elite else skin
        m.loft(hand, gauntlet, [(elbow-.02*X, r*.85, r*.84),
                                (elbow*.67+palm*.33, r*1.13, r*1.13),
                                (palm, r*.62, r*.61)], 7, CLOTH, palm-elbow, Z)
        m.oval(hand, gauntlet, palm, (r*.97, r*1.16, r*1.02), 6)
        m.tube(hand, BLUE, elbow*.46+palm*.54, elbow*.26+palm*.74, r*1.11, r*.923, 7, TEAM)
        if rake or witch or devil:
            armour = devil or witch
            if armour:
                m.oval(arm, COPPER if devil else COAL, root, (r*1.77, r*1.92, r*1.67), 8, METAL)
                if devil:
                    m.oval(arm, COAL, root+.022*Y, (r*1.74, r*1.9, r*1.58), 8, METAL)
            for i in range(3 if elite else 2):
                a = root+v(.049-.043*i, r if armour else .036, .024*s*i)
                hook(m, arm, a, a+v(-.033, .067, .055*s),
                     a+v(-.099, .201 if elite else .121, .143*s), r*.51, COAL if armour else HORN,
                     GOLD if devil else HOT if elite else SLATE if armour else IVORY, 5)
                if rake:
                    a = elbow+.169*i*(palm-elbow)
                    m.spike(hand, HOT if elite else HORN, a, a+v(-.117, .089, .155*s), .033)
        if polearm:
            pole(m, hand, palm, elite and devil, imp)
        elif blade:
            cleaver(m, hand, palm, elite)
        elif witch and s == 1:
            dagger = m.bone('Sword', hand, palm)
            hook(m, dagger, palm, palm+v(.166, -.182), palm+v(.317, -.148), .052,
                 COAL, FIRE if elite else SLATE)
        else:
            talons(m, hand, palm, s, (.354 if elite else .257) if rake else .117,
                   gauntlet, elite and (rake or pit))
        if cast:
            origin = palm+v(.109, .063)
            muzzle = m.bone('Grip', hand, origin, label='muzzle')
            m.oval(muzzle, HOT, origin, (.058, .067, .059), 7, LIGHT)
            flame(m, muzzle, origin, .146 if elite else .092)
    if pit:
        jaw = next(i for i, (tag, *_) in enumerate(m.joints) if tag == 'Jaw_C')
        for i in range(4):
            link(m, jaw, face+v(.176-.013*i, -.17-.058*i), .036, DARK)
    if pit or rake:
        for i in range(5):
            p = shoulder+v(-radius*.74-.027*i, .035-.067*i)
            m.spike(spine, COAL if pit else HORN, p, p+v(-.196, .151 if elite else .083), .051)
            if pit and elite:
                flame(m, spine, p-.092*X, .173)
    return m


def model(name):
    if name in ('hell-charger', 'nightmare'):
        return horse(name)
    if name in ('hell-hound', 'cerberus', 'wolf', 'dire-wolf'):
        return canine(name)
    if name in ('horned-demon', 'horned-overseer', 'juggernaut', 'ravager'):
        return brute(name)
    return humanoid(name)
