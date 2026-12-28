"""Ash-born combat skins and their wild wolf cousins, in Haven bind space."""
from math import cos, sin, tau

import numpy as np

from beasts import barrel, horse_leg
from skin import (BLUE, BRONZE, CLOTH, DARK, FUR, GOLD, IVORY, LIGHT, LINEN,
                  METAL, SHADOW, SIDES, STEEL, TEAM, X, Y, Z, Skin, blend, unit, v)

COAL, SLATE, COPPER = '241e2a', '463843', 'bd7544'
EMBER, FIRE, HOT = 'ff4218', 'ff9c23', 'ffdf69'
HORN, ASH, WINE = 'dbae77', '7e6970', '6e1827'


HIDE, WEB, FLESH, INLAY, BASALT = 7, 9, 10, 13, 14


def sweep(m, bone, path, radii, tones, finish, n=5, depth=1, across=Z):
    """Continuous ridged horn, lock or talon with a moving cross-section."""
    start = len(m.xyz)
    for k, (p, r) in enumerate(zip(path, radii)):
        tangent = unit(path[min(k+1, len(path)-1)] - path[max(0, k-1)])
        across = unit(across - tangent*np.dot(tangent, across))
        up = np.cross(tangent, across)
        for i in range(n):
            angle = tau*i/n
            offset = r*(depth*cos(angle)*across + sin(angle)*up)
            m.point(bone, p+offset, tones[k], finish)
        if k:
            m.join(start+n*(k-1), n)
    end = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (end, end+i, end+i+1)])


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
    for i in range(-6, 7):
        a = i*.016
        strand = (anchor+.32*a*Z, v(-.535, .571+.37*a, a),
                  v(-.627-.52*a, .432+.4*a, a), v(-.658-.76*a, .289+.43*a, a*.88),
                  v(-.723-.74*a, .173+.72*a, .62*a),
                  v(-.803-.6*a, .106+abs(a)+.045*sin(i), .39*a))
        spark = i%4 == 0
        sweep(m, tail, strand, [.036, .064, .052, .044, .025, .003],
              [COAL, SLATE, COAL, coat, WINE if spark else COAL,
               EMBER if spark else SLATE], FUR, 5, .48)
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
        if not wild:
            for i in range(7):
                a = v(.313-.026*i, .987-.034*i, .059*s)
                q = sin(i*1.8)
                sweep(m, neck, [a, a+v(-.119, .053, .074*s), a+v(-.224, -.032, .094*s),
                              a+v(-.253, -.156, .098*s), a+v(-.297, -.149+.036*q, .105*s)],
                      [.021, .031, .029, .017, .002], [COAL, SLATE, COAL, SLATE, COAL], FUR, 6, .71)
        m.oval(skull, EMBER, v(.523, .947, .092*s), (.018, .013, .012), 8, LIGHT)
        m.oval(skull, SHADOW, v(.669, .788, .059*s), (.027, .025, .02))
        m.vane(skull, v(.449, 1.002, .092*s), v(.579, .946, .087*s), .029, Z*s,
               SLATE, COAL, METAL)
        if wild:
            m.spike(skull, IVORY, v(.593, .762, s*.052), v(.549, .66, s*.054), .021)
        m.vane(skull, v(.505, .969, .084*s), v(.665, .795, .068*s), .021, Z*s,
               '68555a', SLATE, HIDE, .5)
        m.oval(skull, coat, v(.437, .91, .073*s), (.081, .101, .049), 9, FUR)
        for i in range(9):
            root = v(.363-.026*i, .996-.031*i, (.038+.013*sin(i*1.39))*s)
            q = .039*sin(i*1.6)
            sweep(m, neck, [root, root+v(-.103, .066, s*.039),
                            root+v(-.211, .031+q, .083*s), root+v(-.272, -.044+q, .119*s),
                            root+v((-.343 if wild else -.313)+.04*sin(i*1.6), -.087+2*q, (.129-.024*cos(i))*s)],
                  [.034, .057, .044, .027, .002], [coat, SLATE, COAL, coat, SLATE], FUR, 5, .68)
            if wild and i%3 == 0:
                m.vane(neck, root+v(-.078, .116, s*.056), root+v(-.28, .057+q, .11*s),
                       .013, s*Z, EMBER, FIRE, LIGHT, .45)
        for i in range(3):
            offset = v(-.031*i, -.029*i, s*.019*i)
            m.vane(neck, v(.412, .827, .083*s)+offset, v(.227, .552, .143*s)+offset,
                   .043, s*Z, coat, SLATE, FUR, .53)
        m.vane(0, v(.119, .642, .151*s), v(.084, .388, .202*s), .037,
               s*Z, BLUE, BLUE, TEAM, .72)
        if wild:
            # Segmented bronze ridges and dark fluting wrap both shoulders and hips.
            for x in (-.31, .213):
                p = v(x, .523, .152*s)
                for j in range(3):
                    a = p+v(.008*j, .087*j-.058, .009*j*s)
                    w = .186-.014*j
                    m.loft(0, COAL, [(a-.104*Y, w*.34, .042, GOLD),
                           (a-.051*Y, w*.94, .109, COPPER), (a-.043*Y, w, .112, DARK),
                           (a+.051*Y, w*.89, .091, COAL), (a+.111*Y, w*.39, .041, SLATE)],
                           10, INLAY, folds=.07)
                for i in range(-1, 2):
                    a = p+v(.091*i, .149, .055*s)
                    hook(m, 0, a, a+v(-.029, .069, .037*s), a+v(-.087, .162-.033*abs(i), .08*s),
                         .038, COPPER, GOLD)
                m.vane(0, p+v(.092, .162, .11*s), p+v(-.031, -.155, .083*s),
                       .013, s*Z, GOLD, COPPER, METAL, .34)
            for i in range(3):
                p = v(.203+.047*i, .612-.043*i, .15*s)
                m.vane(0, p, p+v(.158, -.17, -.152*s), .052, X, COAL, GOLD, INLAY, .75)
    if wild:
        m.loft(0, COAL, [(v(-.33, .576), .159, .206), (v(-.084, .51), .174, .194),
                          (v(.189, .532), .175, .204)], 14, INLAY, X, Y, .026)
    else:
        for s in SIDES:
            for i in range(7):
                root = v(.257-.021*i, .935-.038*i, .102*s)
                m.vane(neck, root, root+v(-.167-.052*sin(i), -.11, .048*s),
                       .031, s*Z, SLATE, COAL, FUR, .44)
    return m


def canine(name):
    wolf = name in ('wolf', 'dire-wolf')
    dire, triple = name == 'dire-wolf', name == 'cerberus'
    heavy = dire or triple
    coat = {'wolf': '948d86', 'dire-wolf': '403b40', 'cerberus': '983d22',
            'hell-hound': '713829'}[name]
    ruff = (DARK if dire else 'e3daca') if wolf else COAL
    m = Skin(name, 1.55 if wolf else 2.25)
    lift = .055 if heavy else 0
    barrel(m, coat, [(-.454, .456, .071, .078), (-.364, .45, .151, .146),
                     (-.231, .47, .132, .13), (-.087, .473, .137, .134),
                     (.098, .47+lift, .207+lift, .192+lift), (.246, .478+lift, .208+lift, .184+lift),
                     (.36, .506, .11, .13)])
    tail = m.bone('Tail', 0, v(-.397, .508))
    tip = v(-.871 if triple else -.808, .448 if not wolf else .238)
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
            m.loft(shank, paw, [(ankle, .042, .044), (.54*knee+.46*ankle, .049, .043),
                   (knee+.028*Y, .063, .059)], 8, FUR, knee-ankle, Z)
            m.oval(shank, paw, ankle+.029*X, (.086, .066, .068), 7, FUR)
            for i in range(-1, 2):
                toe = ankle+v(.081-.018*abs(i), -.021, .04*i)
                m.oval(shank, paw, toe, (.046, .041, .032), 5, FUR)
                m.spike(shank, SHADOW, toe+.015*X, toe+v(.061, -.029), .019)
            if not wolf:
                m.loft(leg, COAL, [(hip+v(-.042, -.171, .051*s), .052, .049),
                       (hip+v(-.033, -.047, .048*s), .113, .086),
                       (hip+v(.021, .069, .056*s), .129, .087),
                       (hip+v(.052, .109, .046*s), .081, .056)], 9, BASALT)
                if not triple:
                    for j in range(5):
                        a = hip+v(.112-.041*j, .047-.026*j, s*.094)
                        m.vane(leg, a, a+v(-.108, -.103, .059*s), .05, s*Z,
                               '733b31', COAL, BASALT, .64)
                cracks(m, leg, hip+v(.073, .013, .133*s), .11, s)
                if front:
                    m.tube(shank, BLUE, knee, knee+.34*(ankle-knee), .062, .056, 8, TEAM)
                for i in range(3):
                    a = hip+v(-.057*i, .083-.042*i, .086*s)
                    hook(m, leg, a, a+v(-.048, .057, .044*s), a+v(-.163, .109, .058*s), .049)
        if wolf:
            for i in range(7):
                root = v(.247-.051*i, .583+.028*sin(i)+lift, s*(.138+lift-.011*i))
                m.vane(0, root, root+v(-.157, -.13-.068*cos(i), .046*s),
                       .069, s*Z, coat, ruff if i<4 else coat, FUR, .61)
        else:
            for i in range(5 if not triple else 3):
                root = v(.38-.123*i, .559+lift-.017*i, s*(.177+lift-.009*i))
                m.vane(0, root+.103*Y, root+v(-.206, -.046, .048*s),
                       .103, s*Z, '59322e', COAL, BASALT, .41)
                cracks(m, 0, root+v(-.035, .037, .046*s), .079, s)
        m.vane(0, v(.146, .633, s*(.14+lift)), v(.022, .434, s*(.217+lift)), .031,
               s*Z, BLUE, BLUE, TEAM, .8)
    for i in range(8):
        p = v(.31-.089*i, .622-.014*i+lift)
        h = (.209 if heavy else .155)-i*.012
        if wolf:
            for s in SIDES:
                m.vane(0, p+.049*s*Z, p+v(-.188, h*.44, .093*s), .059, s*Z, ruff, coat, FUR, .37)
        else:
            hook(m, 0, p, p+v(-.05, .079), p+v(-.143, h), .069)
    for side in ((-1, 0, 1) if triple else (0,)):
        dog_head(m, side, coat, ruff, wolf, dire, triple)
    return m


def dog_head(m, s, coat, ruff, wolf, dire, triple):
    base = v(.204, .535, .131*s)
    p = v(.475-.088*abs(s), (.779 if dire else .698) if wolf else .742-.186*abs(s) if triple else .508, .32*s)
    neck = m.bone('Bite', 0, base, s)
    m.loft(neck, coat, [(base-.066*X, .192, .197), (.62*base+.38*p, .189 if dire else .172, .161),
                        (p-.065*X, .154, .143), (p, .117, .127)], 10, FUR, p-base, Z)
    if wolf or not triple:
        for t in SIDES:
            for i in range(8):
                a = p+v(-.12-.017*i, .114-.039*i, t*(.091+.039*sin(i*.42)))
                m.vane(neck, a, a+v(-.194, -.042-.029*i, .081*t), .067, t*Z, coat, ruff, FUR, .67)
            if not wolf:
                for i in range(4):
                    a = base+v(.233-.091*i, .123, .036*t)
                    sweep(m, neck, [a, a+v(-.031, .088, .048*t), a+v(-.161, .182, .065*t)],
                          [.053, .044, .002], [COAL, '703b33', SLATE], BASALT, 7)
                for i in range(3):
                    cracks(m, neck, base+v(.27-.095*i, .081-.043*i, .149*t), .104, t)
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
        m.oval(skull, 'c9ef9a' if wolf else FIRE, at(.096, .044, .111*t), (.022, .012, .012), 6, LIGHT)
        m.vane(skull, at(.128, .049, .097*t), at(.256, -.038, .063*t), .022, t*Z,
               ruff, 'c7ada2' if wolf else SLATE, HIDE, .71)
        m.vane(skull, at(.138, .021, .108*t), at(-.11, -.071, .153*t), .035, t*Z,
               ruff, coat, FUR, .95)
        for i in range(3):
            a = at(.204-.036*i, -.125+i*.012, (.044+.009*i)*t)
            m.spike(jaw, 'dbbc8e', a, a+v(.014, .054 if i else .071), .013, HIDE, 4)
        m.tube(skull, ruff, at(.126, .056, .084*t), at(.031, .108, .117*t), .023, .039)
        for i in range(4):
            a = at(.217-.038*i, -.062, (.051+i*.009)*t)
            m.spike(skull, IVORY, a, a-v(.014, .102 if not i else .053), .019, METAL, 4)
        if wolf:
            m.spike(skull, coat, at(-.041, .095, .078*t), at(-.108, .252, .126*t), .071, FUR)
            m.vane(skull, at(.003, .101, .079*t), at(-.096, .239, .131*t), .041, X,
                   '463239', SHADOW, FUR, .39)
            for i in range(4 if dire else 3):
                m.vane(skull, at(.029, .081-i*.034, .089*t),
                       at(-.186, .061-.072*i, .191*t), .063, Z*t, coat, ruff, FUR, .67)
            if dire:
                m.vane(skull, at(.134, .048, .088*t), at(.191, -.052, .085*t),
                       .009, Z*t, ASH, '9f6051')
        else:
            if t > 0:
                m.oval(skull, COAL, at(-.032, .086), (.147, .099, .134), 7, BASALT)
            if not triple:
                for i in range(5):
                    a = at(.116-.054*i, .053+.015*i, .085*t)
                    m.vane(skull, a, a+v(-.164, .036-.03*i, .116*t), .044, Z*t,
                           '763527', COAL, BASALT, .44)
                cracks(m, skull, at(.06, .099, .098*t), .078, t)
            for i in range(3):
                a = at(.036-.075*i, .117-.021*i, .077*t)
                hook(m, skull, a, a+v(-.041, .065, .033*t),
                     a+v(-.16, .16 if triple else .104, .076*t), .044)
            if triple:
                for i in range(3):
                    link(m, jaw, at(.009-.019*i, -.114-.058*i, .094*t), .038, DARK, 5)


def bat(m, spine, root, s, span, burning, skeletal=False):
    """Five phalanges with separate arched webs, or a thorned bare skeleton."""
    imp = m.name in ('imp', 'familiar')
    devil = m.name in ('devil', 'arch-devil')
    witch = m.name.startswith('succubus')
    wrist = root+span*v(-.156, .403 if imp else .344, .298*s)
    elbow = root+span*v(-.257, .122, .131*s)
    rib = '591f22' if imp or devil else COAL
    arm = m.bone('Wing', spine, root, s)
    hand = m.bone('Forewing', arm, wrist, s)
    scale = 1.4 if skeletal else 1
    m.tube(arm, rib, root+.03*X, elbow, .033*scale, .024*scale, 5, HIDE)
    m.tube(arm, rib, elbow, wrist, .027*scale, .022*scale, 5, HIDE)
    m.spike(arm, rib, elbow+.03*X, elbow+v(-.12, .04, .035*s), .029)
    if skeletal:
        tips = [(-.239, .681, .553), (-.562, .393, .723), (-.702, .018, .692),
                (-.613, -.249, .544), (-.486, -.337, .299)]
    elif imp:
        tips = [(-.144, .693, .413), (-.418, .377, .595), (-.501, .061, .569),
                (-.529, -.19, .458), (-.429, -.374, .262)]
    else:
        tips = [(-.116, .533, .426), (-.231, .293, .732), (-.247, .019, .814),
                (-.305, -.248, .661), (-.319, -.419, .409)]
    previous = None
    for i, coords in enumerate(tips):
        x, y, z = coords
        tip = root+span*v(x, y, s*z)
        joint = wrist+.57*(tip-wrist)+span*v(.022, .078, .049*s)
        radius = (.022-.002*i)*scale
        sweep(m, hand, [wrist, joint, tip], [radius*1.1, radius, .002],
              [rib, COAL if not imp else WINE, EMBER if burning and not imp else SLATE],
              HIDE, 4, across=X)
        if i == 0:
            end = tip+span*v(.077, .013, .043*s)
            hook(m, hand, tip-.12*(tip-joint), tip+span*v(.026, .046, .017*s), end, .018, rib, SLATE, 4)
        if skeletal:
            m.spike(hand, SLATE, joint, joint+v(-.066, .124, .071*s), .027)
            if burning:
                flame(m, hand, joint, .133)
        if not skeletal and previous is not None:
            old, end = previous
            # A web with a hollow trailing edge and a raised central fold.
            centre = (old+joint+wrist)/3+v(-.047, .019, -.027*s)
            hollow = .33*end+.33*tip+.34*centre
            edge = (wrist, old, end, hollow, tip, joint)
            first = m.point(hand, centre, 'a92718' if burning or imp else '852333', WEB)
            for j, p in enumerate(edge):
                colour = 'f06018' if burning and not imp and j in (2, 3, 4) else '381822'
                m.point(hand, p, colour, WEB)
                m.tris.append((first, first+1+j, first+1+(j+1)%6))
            if not witch:
                a = .66*centre+.34*wrist
                m.vane(hand, a, hollow, .009, X, 'c6503b', WINE, HIDE, .27)
                if devil and burning:
                    for side in (tip, end):
                        m.tube(hand, EMBER, side, hollow, .011, .006, 4, LIGHT)
        if skeletal and previous is not None:
            m.tube(hand, COAL, previous[0], joint, .013, .011, 4, HIDE)
        previous = joint, tip
    if not skeletal:
        # Skin the inner web to all three bones to keep it taut on the downstroke.
        fold = m.point(blend(arm, hand, .41), (joint+root+elbow)/3, WINE, WEB)
        edge = ((spine, root), (arm, elbow), (hand, wrist), (hand, joint), (hand, tip),
                (blend(hand, spine, .54), root+v(-.18, -.104, .11*s)),
                (spine, root+v(-.047, -.169)))
        for i, (bone, p) in enumerate(edge):
            m.point(bone, p, '59192b' if i != 5 or not burning else EMBER, WEB)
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


def greaves(m, s, skin, devil, elite):
    # A balanced contrapposto with an extended boot, high knee and narrow heel.
    hip = v(-.018, .516, .082*s)
    knee = v(.065-.094*s, .307, .126*s)
    hock = v(-.018-.157*s, .073, .16*s)
    thigh = m.bone('Thigh', 0, hip, s)
    leg = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', leg, hock, s)
    trim = GOLD if devil else 'a46742' if elite else SLATE
    m.loft(thigh, COAL if devil else skin, [(knee, .054, .053),
           (hip*.41+knee*.59, .073, .065), (hip, .088, .078), (hip+.041*Y, .067, .059)],
           7, HIDE if devil else FLESH, hip-knee, Z)
    m.loft(leg, COAL, [(hock-.018*Y, .04, .038), (hock+.042*Y, .034, .033),
           (.61*knee+.39*hock, .061, .063), (knee, .063, .078, trim),
           (knee+.058*Y, .059, .069, COAL)], 7, INLAY if devil else METAL, knee-hock, Z)
    m.loft(foot, COAL, [(hock+v(.029, -.073), .083, .048, trim),
           (hock+v(.045, -.052), .101, .054), (hock, .06, .044)], 7, METAL)
    m.vane(leg, knee+v(.054, .075), hock+.042*X, .057, X, trim, COAL, METAL, .32)
    if devil:
        for i in range(3):
            a = hock+v(-.009, .059*i, .039*s)
            m.vane(leg, a+v(.018, .087, .019*s), a+v(.072, -.037),
                   .058, Z*s, SLATE, trim, INLAY, .3)
        m.spike(leg, GOLD, knee+.037*X, knee+v(.108, .102, .018*s), .029)
    return thigh


def tabard(m, thighs, elite):
    """Two-tone split skirt with hemmed panels following the weight-bearing thigh."""
    for side in SIDES:
        for layer in range(2):
            for i in range(12):
                f = i/11
                angle = .18 + 2.98*f
                d = v(cos(angle), 0, sin(angle)*side)
                pleat = (i%2)*.034
                hem = .268-.197*f+.023*sin(i*1.76)+.056*layer
                for t, tone in ((0, COAL), (.23, COPPER), (.34, WINE), (.942, '842225'),
                               (.97, GOLD if elite else COPPER), (1, SHADOW)):
                    drop = (.594-hem)*t
                    p = v(-.021-.43*drop*drop, .594-drop)
                    r = .15+(.46+.156*layer)*drop+pleat
                    col = GOLD if i<1 and layer else tone
                    m.point(blend(0, thighs[side], t*.62), p+d*r, col, HIDE if layer else CLOTH)
                if i:
                    for k in range(len(m.xyz)-12, len(m.xyz)-7):
                        m.tris.extend([(k, k+6, k+1), (k+1, k+6, k+7)])
    for i in range(-1, 2):
        a = v(.15, .607, .047*i)
        m.vane(0, a, a+v(.081, -.391+.071*abs(i), .031*i), .048, X,
               BRONZE, GOLD if elite else DARK, INLAY, .41)


def goat_legs(m, s, coat, spread, knee_y, bulky=False, rocky=False):
    hip = v(-.021, .524, s*spread*.72)
    knee = v(.12-.071*s, knee_y, s*spread*1.14)
    hock = v(-.114-.102*s, .145, s*spread*1.21)
    foot = hock+v(.091, -.083)
    thigh = m.bone('Thigh', 0, hip, s)
    leg = m.bone('Shin', thigh, knee, s)
    ankle = m.bone('Hoof', leg, hock, s)
    size = 1.55 if bulky else 1
    shin = COAL if rocky else coat
    m.loft(thigh, coat, [(knee-.013*Y, .062*size, .058*size),
                          ((knee+hip)*.5, .091*size, .078*size),
                          (hip, .082*size, .081*size), (hip+.058*Y, .072*size, .047*size)],
           7, CLOTH, hip-knee, Z)
    m.loft(leg, shin, [(hock, .046*size, .04*size),
                       (.69*knee+.31*hock, .085*size, .06*size),
                       (knee, .063*size, .063*size)], 7, BASALT if rocky else FLESH,
           knee-hock, Z)
    m.oval(leg, shin, knee, (.071*size, .076*size, .062*size), 6)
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
            if m.name in ('tormentor', 'lacerator'):
                hook(m, ankle, toe, toe+v(.048, .011, .014*i), toe+v(.107, -.037, .018*i),
                     .021, COAL, FIRE if m.name == 'lacerator' else HORN, 4)
            else:
                m.spike(ankle, SHADOW, toe, toe+v(.086, -.037, .014*i), .025)
    if rocky:
        for i in range(3):
            p = knee+v(-.076*i, -.052*i, s*.066)
            m.spike(leg, SLATE, p, p+v(-.11, .129, .057*s), .056)
        cracks(m, leg, knee+v(.018, -.035, .102*s), .095, s)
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
    else:
        jaw = next(i for i, joint in enumerate(m.joints) if joint[0] == 'Jaw_C')
    if eyes:
        eye = p+v(.102, .042, s*wide*.86)
        m.oval(head, HOT, eye, (.026, .014, .016), 6, LIGHT)
        m.tube(head, skin, eye+v(.03, .005, -.014*s), eye+v(-.072, .052, -.003*s), .021, .044)
        m.oval(head, SHADOW, p+v(length, .006, s*wide*.36), (.011, .021, .016), 5)
    m.vane(head, p+v(length-.021, .011, s*wide*.708),
           p+v(-.048, .116, s*wide*.81), .043, Z*s, skin, '602425', FLESH, .53)
    for i in range(4):
        a = p+v(length-.039-.036*i, -.125, wide*s*(.61+.048*i))
        m.spike(jaw,
                'd8b27e', a, a+v(.011, .059), .011, HIDE, 4)
    for i in range(5):
        a = p+v(length-.017-i*length*.166, -.056, s*wide*(.62+.059*i))
        m.spike(head, 'e2c99a', a, a+v(-.006, -.083 if i%2 else -.059, s*.009), .015, HIDE, 4)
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
    skin = {'juggernaut': 'a06037', 'ravager': 'b64122', 'horned-overseer': '81332b',
            'horned-demon': 'ad5435'}[name]
    m = Skin(name, 2.92 if rock else 1.63)
    spine = m.bone('Spine', 0, v(-.04, .46))
    shoulder = v(.073 if rock else .111, .916 if rock else .751)
    head = shoulder+v(.323, -.074 if rock else -.052)
    skull = m.bone('Skull', spine, head-.137*X)
    width = .32 if rock else .284
    m.loft(spine, skin, [(v(-.062, .368), .128, .15, skin, 0),
                         (v(-.088, .539), .18, .236, skin, blend(0, spine, .55)),
                         (shoulder-.182*Y, .246, width*.86),
                         (shoulder-.054*Y, .271, width), (shoulder+.085*Y, .222, width*.81),
                         (shoulder+.181*Y, .141, width*.46)], 14, FLESH)
    m.loft(spine, skin, [(shoulder, .191, .204), (.5*shoulder+.5*head, .198, .188),
                          (head, .131, .123)], 10, FLESH, head-shoulder, Z)
    for s in SIDES:
        thigh, leg, knee = goat_legs(m, s, skin, .174, .312, True, rock)
        maw(m, skull, head, s, .162 if rock else .151, .211 if rock else .171, skin, rock, molten)
        # A growing spiral sweeps from the temple past the cheek and back into the curl.
        n = 22 if rock else 15
        pivot = head+v(.029, .069, s*.091)
        path, radii, tones = [pivot], [.072], ['715443']
        for i in range(n):
            t = i/(n-1)
            angle = 1.07+t*(5.78 if rock else 3.64)
            r = (.167 if big else .14)*(1-(.52 if rock else .11)*t)
            path.append(pivot+v(r*cos(angle)+.091*t, r*sin(angle)-.069,
                                s*(.056+.099*sin(t*2.7)+.106*t)))
            radii.append((.082 if big else .069)*(1-.89*t**2)*(.91 if i%2 else 1))
            tones.append('845c48' if i%2 else 'e6bf8c')
        sweep(m, skull, path, radii, tones, HIDE, 8 if rock else 6)
        if big:
            a = head+v(.032, -.042, .116*s)
            if not rock:
                hook(m, skull, a, a+v(.035, -.112, .076*s), a+v(.142, -.164, .071*s),
                     .034, HORN, IVORY)
            for i in range(3):
                a = head+v(.045-.047*i, .077, s*(.038+i*.026))
                m.spike(skull, FIRE if molten else HORN, a, a+v(-.047, .135, .014*s), .037)
                if not rock:
                    m.vane(leg, knee+v(-.048*i, -.02, .083*s), knee+v(-.082*i, -.178, .10*s),
                           .058, Z*s, ASH, SLATE, FUR)
        m.oval(spine, skin, shoulder+v(.124, -.131, .134*s), (.161, .149, .161), 9, FLESH)
        if rock:
            for i in range(3):
                a = shoulder+v(.153-.043*i, -.268-.074*i, .067*s)
                m.oval(spine, skin, a, (.081, .078, .079), 9, FLESH)
                m.vane(spine, a+.093*s*Z, a+v(-.092, .089, .129*s), .052, s*Z,
                       skin, '592823', FLESH, .45)
            for i in range(4):
                a = knee+v(.033-.019*i, .062*i, .088*s)
                m.vane(thigh, a, a+v(.046, -.12, .024*s), .047, s*Z, skin, '773a28', FLESH, .48)
            if molten:
                for i in range(3):
                    a = shoulder+v(.163-.072*i, .096, .264*s)
                    cracks(m, spine, a, .145, s)
                    flame(m, spine, a+.037*Y, .097+i*.033)

        root = shoulder+width*.93*s*Z
        elbow = root+v(.006, -.342, .107*s)
        palm = v(.413-.051*s, .184 if rock else .115, elbow[2]-.03*s)
        arm = m.bone('Fist', spine, root, s)
        m.loft(arm, skin, [(root-.125*Y, .142, .137), (root-.045*Y, .196, .185),
               (root+.062*Y, .192, .176), (root+.144*Y, .137, .129),
               (root+.17*Y, .051, .056)], 9, FLESH)
        for i in range(2 if big else 3):
            a = root+v(.092-.071*i, .04-.02*i, .094*s)
            m.vane(arm, a, elbow+v(.097-.079*i, .027, .059*s), .077,
                   s*Z, skin, '6b3326', FLESH, .76)
        m.loft(arm, skin, [(elbow, .117, .147), ((elbow+root)/2, .173, .157),
                           (root, .148, .14)], 8, FLESH, root-elbow, X)
        m.loft(arm, COAL if rock else skin, [(elbow+.059*Y, .109, .113),
               (elbow, .154, .161), (elbow*.55+palm*.45, .178, .152),
               (palm, .138, .126)], 10, BASALT if rock else FLESH, palm-elbow, Z)
        cuff = .35*elbow+.65*palm
        m.tube(arm, BLUE, cuff, cuff+.059*(palm-elbow), .171, .161, 8, TEAM)
        if not rock:
            m.tube(arm, DARK, cuff-.127*(palm-elbow), cuff, .192, .173, 9, METAL)
            if big:
                link(m, arm, cuff+.178*s*Z, .063, sections=6)
        else:
            for i in range(4):
                a = elbow+(palm-elbow)*(.115+.185*i)
                for j in range(5):
                    angle = -.87+j*.66
                    d = v(.67*sin(angle), .74*sin(angle), s*cos(angle))
                    p = a+d*.147
                    m.vane(arm, p-.132*(palm-elbow), p+.346*(palm-elbow),
                           .072, d, SLATE, COAL, BASALT, .51)
                    if j == 2:
                        cracks(m, arm, p+.038*d, .113, s)
            for i in range(4):
                a = elbow+(palm-elbow)*.25*i+s*.111*Z
                hook(m, arm, a, a+v(-.063, .085, .093*s),
                     a+v(-.153, .196, .151*s), .085)
            cracks(m, arm, cuff+.158*s*Z, .149, s)
            cracks(m, spine, shoulder+v(.097, .081, width*.792*s), .127, s)
        m.oval(arm, COAL if rock else skin, palm+v(.041, .032, -.122*s), (.103, .078, .062), 6)
        for i in range(4):
            finger = palm+v(.076-.022*abs(i-1), 0, (i-1.5)*.069)
            m.oval(arm, SLATE if rock else skin, finger, (.099, .144, .057), 5 if big else 6)
            if rock:
                m.spike(arm, COAL, finger+.05*X, finger+v(.144, .075), .045)
        for i in range(4 if molten else 3):
            p = root+v(.072-.086*i, .103, s*(.132-.05*i))
            m.spike(arm, SLATE if rock else HORN, p, p+v(-.057, .219 if molten else .093, .057*s), .044)
    for i in range(5):
        root = shoulder+v(-.072*i, .093-.014*i*i)
        m.spike(spine, COAL if rock else HORN, root, root+v(-.122, .132), .042)
    if big:
        flame(m, skull, head+.102*Y, .108)
        if not rock:
            for i in range(-1, 2):
                m.vane(skull, head+v(.11, -.118, .018*i), head+v(.057, -.263, .028*i),
                       .032, Z, ASH, SLATE, FUR)
    return m


def tail(m, s, colour, thick=False, burning=False):
    root = v(-.079, .544, .048*s)
    bone = m.bone('Tail', 0, root, s)
    path = [root, v(-.247, .45, .083*s), v(-.421, .217, .13*s),
            v(-.602, .158, .239*s), v(-.716, .231, .383*s), v(-.69, .357, .424*s)]
    if not thick:
        path[-2:] = [v(-.564, .223, .391*s), v(-.432, .317, .435*s)]
        sweep(m, bone, path, [.034, .029, .022, .018, .014, .006],
              [colour]*6, LIGHT if burning else FLESH, 5)
        m.vane(bone, path[-1]-.009*unit(path[-1]-path[-2]), path[-1]+v(.113, .066, .054*s),
               .039, s*Z, EMBER if burning else WINE, COAL, HIDE, .35)
        return
    radius = .122
    for i, (a, end) in enumerate(zip(path, path[1:])):
        m.tube(bone, colour, a, end, radius, .78*radius, 6, LIGHT if burning else CLOTH)
        m.spike(bone, COAL, a, a+v(-.121, .108, .018*s), radius*.71)
        radius *= .78
    m.spike(bone, EMBER if burning else COAL, path[-1]-.024*Y, path[-1]+v(.086, .124, .041*s),
            .058, LIGHT if burning else METAL, 4)


def pole(m, hand, palm, scythe=False, little=False):
    haft = m.bone('Pike', hand, palm)
    axis = Y+(.067 if little else .247)*X
    butt, crown = palm-.691*axis, palm+(.586 if little else .682)*axis
    metal = '89502b' if little else COAL
    m.tube(haft, metal, butt, crown, .024, .022, 8, METAL)
    m.tube(haft, GOLD, crown-.111*axis, crown, .029, .042, 7, METAL)
    m.spike(haft, metal, butt+.024*Y, butt-.072*Y, .036)
    for i in (0, 1, 6, 7, 10, 11):
        a = butt+i*.102*axis
        m.tube(haft, BRONZE if little else GOLD, a, a+.026*axis, .028, .029, 6, INLAY)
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
        for i in range(6):
            a = crown+v(.093*i, .117-.004*i*i)
            hook(m, haft, a-.054*Y, a+v(-.03, .024), a+v(-.106, .084), .028, COAL, GOLD, 5)
            flame(m, haft, a-.177*Y, .048+.043*abs(sin(i)))
    else:
        for i in (-1, 0, 1):
            x = i*(.093 if little else .142)
            bend = crown+v(x, .068)
            m.tube(haft, metal, crown-.041*Y, bend, .029, .023, 6, METAL)
            m.loft(haft, metal, [(bend-.019*Y, .023, .023),
                   (bend+.061*Y, .017, .017), (bend+.081*Y, .041, .018, COPPER),
                   (bend+v(-.019*i, .174 if i else .253), .002, .002)], 5, INLAY)
            if not little:
                m.tube(haft, GOLD, bend-.013*Y, bend+.018*Y, .036, .031, 7, METAL)
                m.spike(haft, GOLD, bend+.052*Y, bend+v(.052, -.033), .018)


def cleaver(m, hand, palm, burning):
    blade = m.bone('Cleaver', hand, palm)
    d = v(.087, -.996)
    guard = palm+.177*d
    m.tube(blade, COPPER, palm-.16*d, guard, .032, .034, 8, METAL)
    m.spike(blade, COAL, palm-.115*d, palm-.254*d, .056)
    edge = v(.996, .087)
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
    rake = length>.18
    for i in range(-1, 2):
        root = hand+v(.015, -.01, .036*i)
        end = root+v(.093-.017*abs(i), -.031, .047*i)
        m.tube(b, colour, root, end, .023, .017, 5)
        if rake:
            sweep(m, b, [end, end+length*v(.153, -.132, i*.076),
                       end+length*v(.19, -.336, i*.144),
                       end+length*v(.069, -.554, i*.204),
                       end+length*v(-.143, -.761, i*.191)],
                  [.024, .022, .018, .011, .002],
                  [WINE, COAL, EMBER, FIRE, HOT] if bright else [WINE, HORN, LINEN, IVORY, IVORY],
                  LIGHT if bright else HIDE, 6)
        else:
            hook(m, b, end, end+length*v(.376, -.45, i*.12),
                 end+length*v(-.112, -.91, i*.21), .021, COAL, SLATE, 4)
    m.spike(b, colour, hand, hand+v(.072, .046, -.054*s), .021)


def humanoid_head(m, spine, face, skin, style, elite):
    devil, witch = style == 'devil', style == 'witch'
    head = m.bone('Skull', spine, face-.071*Y)
    m.loft(head, skin, [(face+v(.033, -.108), .044, .044), (face+v(.024, -.052), .069, .067),
                        (face, .091, .084), (face+.067*Y, .087, .077),
                        (face+.102*Y, .046, .044)], 10, FLESH)
    m.spike(head, skin, face+.082*X, face+v(.117, -.041), .023)
    m.vane(head, face+v(.087, -.058, -.039), face+v(.087, -.057, .039),
           .012, X, WINE, SHADOW)
    for s in SIDES:
        eye = face+v(.079, .007, .041*s)
        m.oval(head, HOT if not witch else 'bd6a48', eye, (.009, .008, .016), 5, LIGHT)
        m.vane(head, eye+v(.009, -.018, .021*s), face+v(.088, -.079, .024*s),
               .021, X, skin, '8a3228' if not witch else 'cd855d', FLESH, .38)
        m.vane(head, eye+v(.012, .011, -.029*s), eye+v(-.027, .031, .035*s),
               .016, X, COAL, WINE)
        m.spike(head, skin, face+v(-.005, -.014, .062*s), face+v(-.078, .058, .166*s), .037)
        scale = (1.22 if elite else .91) if devil else (.76 if elite else .52)
        horns(m, head, face, s, scale, HORN if witch and not elite else COAL,
              GOLD if witch or devil and elite else SLATE, devil and elite)
        if witch:
            for i in range(5):
                p = face+v(-.024+.013*i, .092-.013*i, .027*s)
                tip = p+v(-.365+.059*i, -.216-.037*i, (.071+.016*i)*s)
                sweep(m, head, [p, p+v(-.101, -.025, .057*s), .43*p+.57*tip+.041*Y, tip],
                      [.043, .061, .047, .003], ['86231b', 'b33221', '792014', EMBER if elite else WINE],
                      FUR, 4, .63)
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
        'imp': ('b34539', '8b3126', 1.01, .826, .127, .131),
        'devil': ('b83d33', '9c352f', 2.45, 1.084, .013, .196),
        'witch': ('d5926a', 'ce8159', 1.57, 1.007, -.006, .139),
        'rake': ('af2924', '7d1e20', 1.85, .932, .147, .171),
        'pit': ('8e4a32', 'a03522', 2.83, .904, .165, .261),
    }[style]
    skin = upgrade if elite else base
    m = Skin(name, metres)
    spine = m.bone('Spine', 0, v(-.018, .568))
    shoulder = v(lean, height)
    belly = v(-.021, .645)
    chest = COAL if witch else skin
    radius = width*.77
    m.loft(spine, skin, [(v(-.041, .462), radius*.76, width*.49, skin, 0),
                         (v(-.033, .544), radius*.96, .14 if witch else width*.84, chest, 0),
                         (belly, radius*.77, width*.61, skin, blend(0, spine, .55)),
                         (shoulder-.172*Y, radius*.96, width*.82, chest),
                         (shoulder-.065*Y, radius*1.14, width*1.12, chest),
                         (shoulder, radius, width, chest),
                         (shoulder+.052*Y, radius*.74, width*.62, chest)], 12, FLESH)
    face = shoulder+(v(.351, -.024) if pit else v(.182, .029) if rake else v(.113, .094) if imp else v(.037, .151))
    m.tube(spine, skin, shoulder, face, radius*.84, radius*.56, 8)
    if witch:
        m.loft(spine, COAL, [(belly-.062*Y, .109, .109, COPPER, 0),
               (belly+.032*Y, .095, .092), (shoulder-.19*Y, .116, .124, SLATE),
               (shoulder-.069*Y, .139, .166), (shoulder+.012*Y, .105, .127, COPPER)],
               10, INLAY)
        for side in SIDES:
            for i in range(3):
                a = shoulder+v(.044, -.061-.048*i, .14*side)
                m.vane(spine, a, a+v(.104-.012*i, -.107, -.142*side), .038,
                       X+side*Z, SLATE, COPPER, INLAY, .64)
    if witch or devil:
        m.tube(0, COAL, v(-.032, .535), v(-.022, .62), .148, .12, 10, METAL)
        m.tube(0, GOLD if devil else COPPER, v(-.027, .592), v(-.023, .608), .139, .134, 9, METAL)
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
    thighs = {}
    for s in SIDES:
        if witch:
            for i in range(3):
                a = v(.036-.059*i, .614, s*.108)
                m.vane(0, a, a+v(-.027-.046*i, -.199+.018*i, .075*s), .061,
                       Z*s, SLATE, COAL, INLAY, .51)
        if not rake:
            bat(m, spine, shoulder+v(-.07, -.043, .088*s), s,
                1.19 if devil else .87 if witch else 1.05, elite, pit)
        if witch or devil:
            thighs[s] = greaves(m, s, skin, devil, elite)
        else:
            thigh, leg, knee = goat_legs(m, s, skin, width*.79 if pit else .137,
                                         .305 if rake else .263, pit)
        if pit or rake:
            maw(m, head, face, s, .135, .245 if pit else .15, skin, False, elite, pit)
            for i in range(4 if elite else 3):
                a = face+v(.094-i*.047, .074, s*(.034+.029*i))
                tip = a+v(-.28 if pit else -.214, .18-.037*i, .052*s)
                centre = a+v(-.069, .102-.026*i, .033*s)
                sweep(m, head, [a, centre, .51*centre+.49*tip+.028*Y, tip],
                      [.043 if pit else .036, .026, .016, .002],
                      [COAL if pit else WINE, SLATE if pit else '662729',
                       EMBER if elite else HORN, HOT if elite else SLATE if pit else IVORY],
                      HIDE, 5)
            if rake:
                for i in range(3):
                    a = face+v(.154, .021-.016*i, s*(.064+.017*i))
                    m.vane(head, a, a+v(-.235, .123-.036*i, s*.054), .031, s*Z,
                           skin, WINE, HIDE, .51)
                    m.vane(thigh, knee+v(-.026*i, .176, .059*s),
                           knee+v(.049-.034*i, .015, .05*s), .036, s*Z,
                           WINE, skin, FLESH, .51)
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
            if devil:
                # Articulated skirt lames over the hips, with a matching gold gorget.
                for i in range(3):
                    root = v(.003, .616-.07*i, s*(.137+.019*i))
                    m.vane(0, root+.036*Y, root+v(-.047, -.169, .046*s),
                           .119, Z*s, COAL, GOLD, METAL, .21)
                m.tube(spine, GOLD, shoulder+v(.127, -.044, .179*s),
                       shoulder+v(.181, -.146, .012*s), .017, .024, 7, METAL)
            if pit:
                for i in range(4):
                    a = face+v(.147-.083*i, .079, .081*s)
                    m.vane(head, a, a+v(-.163, .031, .083*s), .053, s*Z,
                           SLATE, COAL, BASALT, .57)
                    m.vane(spine, shoulder+v(.095-.065*i, .018, .158*s),
                           shoulder+v(.206-.082*i, -.135, .24*s), .059, s*Z,
                           skin, COAL, HIDE, .66)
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
            palm = v(.542 if imp else .436, .809, .158 if imp else .23)
        if blade:
            elbow += v(-.044, .015, .048*s)
            palm = v(.449, .769, .412)
        if cast:
            elbow = root+v(.167, -.163, .057*s)
            palm = elbow+v(.223, -.021, .042*s)
        if rake:
            palm += v(.083, -.107, -.044*s)
        elif witch and not cast:
            elbow = root+v(-.06, -.21, .046*s)
            palm = elbow+v(-.081, -.174, .043*s)
        elif devil and not polearm:
            elbow = root+v(-.039, -.223, .075*s)
            palm = elbow+v(.048, -.211, .027*s)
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
        m.tube(hand, BLUE, elbow*.41+palm*.59, elbow*.34+palm*.66, r*1.01, r*.966, 7, TEAM)
        if devil:
            m.loft(hand, COAL, [(elbow, r*1.12, r*1.12, GOLD), (.69*elbow+.31*palm, r*1.23, r*1.23),
                   (.47*elbow+.53*palm, r*1.06, r*1.06, COPPER)], 9, INLAY, palm-elbow, Z)
            for i in range(3):
                a = root+v(-.008*i, .063-.047*i, .017*i*s)
                m.vane(arm, a+.095*X, a+v(-.129, -.054, s*.173), .076,
                       Y+s*Z, COAL, GOLD, INLAY, .48)
                m.vane(arm, a+.035*Y, a+v(.074, -.121, .146*s), .063,
                       X+s*Z, SLATE, GOLD, INLAY, .57)
                a = elbow+.169*i*(palm-elbow)
                m.spike(hand, GOLD, a+.04*s*Z, a+v(-.056, .058, .137*s), .029)
            for i in range(5):
                a = shoulder+v(.086+i*.02, -.029-.039*i, (.176-.032*i)*s)
                m.vane(spine, a, a+v(.02, -.074, -.056*s), .019, X, BRONZE, GOLD, INLAY, .44)
        if pit or rake or imp:
            for i in range(3):
                a = elbow*.925+palm*.075+s*Z*r*(.62+.115*i)
                m.vane(hand, a+.033*(i-1)*Y, palm+v(-.016, .031*i-.027, .51*r*s),
                       r*.34, s*Z, skin, '692025', FLESH, .33)
                a = root+v(-.027*i, .028, .052*s)
                m.vane(arm, a, elbow+v(-.016*i, .013, .043*s), r*.42,
                       Z*s, skin, '782a25', FLESH, .44)
        if devil:
            for i in range(4):
                a = elbow+.193*i*(palm-elbow)
                m.tube(hand, GOLD, a, a+.045*(palm-elbow), r*1.17, r*1.14, 7, INLAY)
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
        if imp:
            for i in range(3):
                a = shoulder+v(.067-.019*i, -.116-.035*i, .029*s)
                m.oval(spine, skin, a, (.032, .034, .036), 5, FLESH)
        if blade or polearm:
            for i in range(-1, 2):
                a = palm+v(.014, .028*i, .034)
                m.tube(hand, skin, a-.051*X, a+.053*X, .016, .017, 5, FLESH)
        if polearm:
            pole(m, hand, palm, elite and devil, imp)
        elif blade:
            cleaver(m, hand, palm, elite)
        elif witch and s == 1:
            dagger = m.bone('Sword', hand, palm)
            sweep(m, dagger, [palm, palm+v(-.063, -.08), palm+v(-.158, -.166), palm+v(-.201, -.286)],
                  [.012, .029, .026, .002], [COAL, COPPER, SLATE, FIRE if elite else SLATE], METAL, 4, .35)
        else:
            talons(m, hand, palm, s, (.354 if elite else .257) if rake else .117,
                   gauntlet, elite and (rake or pit))
        if cast:
            origin = palm+v(.109, .063)
            muzzle = m.bone('Grip', hand, origin, label='muzzle')
            m.oval(muzzle, HOT, origin, (.058, .067, .059), 7, LIGHT)
            flame(m, muzzle, origin, .146 if elite else .092)
    if devil:
        tabard(m, thighs, elite)
    if pit:
        for i in range(8):
            a = v(.365-.086*i, .918-.043*max(0, i-4)**2)
            m.vane(spine, a, a+v(-.167, .167-.011*i), .063, Z, SLATE, COAL, BASALT, .47)
            if elite:
                cracks(m, spine, a+.021*Z, .109, 1)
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
