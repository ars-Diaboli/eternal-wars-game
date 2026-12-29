"""Badlands clans, their mounts and the neutral beasts of the steppe."""
from math import cos, sin, tau

import numpy as np

from beasts import barrel, horse_leg, lion_leg
from roster import stronghold_detail as fine
from roster import stronghold_gear
from roster.sylvan_heads import features, sweep
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, FUR, GOLD, IVORY,
                  LIGHT, LINEN, METAL, PALE, SHADOW, SIDES, SKIN, STEEL, TEAM,
                  WOOD, X, Y, Z, Skin, blend, unit, v)


OCHRE, RUST, BONE = '98361f', '6e412b', 'ceb68e'
GOBLIN, GOBLIN_DARK = '938044', '50442d'
FANG, COAL = 'e3cfaa', '1d1714'
FLESH, LEATHER, FEATHER, ROCK = 10, 7, 11, 14
TAR, CORD, AXE = '382823', 'b69261', '948878'


def locks(m, bone, p, count, length, spread=.14, dark=TAR, high='6d4933'):
    """Tapered, uneven locks growing back from the temples."""
    if m.detail:
        return fine.locks(m, bone, p, count, length, spread, dark, high)
    for i in range(-count, count+1):
        t = i/count
        base = p+v(.033-.065*abs(t), .084-.07*t*t+.017*sin(i*1.7), spread*t*.64)
        tip = p+v(-.28+.085*abs(t)+.05*cos(3*i), -length*(.84+.26*cos(i*4)), spread*t)
        m.vane(bone, base, tip, .044+.009*sin(i*4), -X+Y+2*t*Z, high if i % 2 else dark,
               dark if i % 3 else BOOT, FUR, 1.36+.44*cos(i*2))


def pelt(m, joint, p, rx, rz, length, count, colour, end, outward=.04):
    if m.detail:
        return fine.pelt(m, joint, p, rx, rz, length, count, colour, end, outward)
    for i in range(count):
        a = tau*i/count
        d = v(cos(a), 0, sin(a))
        start = p+v(rx*cos(a), .017*sin(7*a), rz*sin(a))
        tip = start+outward*d+v(.032*sin(5*a), -length*(.91+.26*cos(i*4)), .021*cos(a))
        m.vane(joint, start, tip, 4.12*max(rx, rz)/count, d, colour if i % 3 else end, end, FUR, .82)


def horn(m, joint, base, bend, tip, radius, colour=BONE, end=IVORY):
    if m.detail:
        return fine.horn(m, joint, base, bend, tip, radius, colour, end)
    m.loft(joint, colour, [(base, radius, radius), (bend, radius*.64, radius*.64),
                           (tip, .004, .004, end)], 6, CLOTH, tip-base, Z)


def crest(m, joint, point, scale, crown=False):
    if m.detail:
        return fine.helm(m, joint, point, scale, crown)
    rim = point + .086*scale*Y
    m.loft(joint, DARK, [(rim-.022*scale*Y, .156*scale, .153*scale, RUST),
                         (rim+.015*scale*Y, .159*scale, .155*scale, STEEL),
                         (rim+.077*scale*Y, .077*scale, .087*scale)], 9, METAL)
    if crown:
        for i in range(9):
            d = v(cos(i*tau/9), 0, sin(i*tau/9))
            m.spike(joint, RUST if i % 2 else STEEL, rim+d*.115,
                    rim+d*.171+Y*(.14-.045*(i % 2)), .04)
            m.oval(joint, '94704b', rim+.128*d, (.022,.025,.022),6,METAL)
    else:
        m.tube(joint, DARK, rim+scale*.139*X, rim+scale*v(.169, -.102), .027*scale, n=5, finish=METAL)


def snarl(m, parent, centre, scale, hide, goblin=False, cyclops=False, roar=False):
    """A forward-set jaw pivots below the cheek. The tusks go with the jaw."""
    def p(x, y, z=0):
        return centre + v(x, y, z)*scale

    h = m.bone('Skull', parent, p(-.064, -.061))
    jaw = m.bone('Jaw', h, p(.02, -.062))
    if m.detail:
        fine.snarl(m, h, jaw, centre, scale, hide, goblin, cyclops, roar)
        return h
    m.loft(h, hide, [(p(.034, -.119), .096*scale, .091*scale),
                     (p(.034, -.065), .114*scale, .119*scale),
                     (p(.01, -.017), .138*scale, .143*scale),
                     (p(-.012, .031), .143*scale, .127*scale),
                     (p(-.024, .077), .149*scale, .129*scale),
                     (p(-.03, .122), .117*scale, .108*scale),
                     (p(-.041, .16), .058*scale, .052*scale)], 10, FLESH)
    gape = .045 if roar else 0
    m.loft(jaw, hide, [(p(.116, -.167-gape), .053*scale, .066*scale),
                       (p(.09, -.138-gape), .096*scale, .106*scale),
                       (p(.096, -.106-gape), .104*scale, .122*scale),
                       (p(.104, -.082-gape), .095*scale, .108*scale)], 8, FLESH)
    m.oval(h, '37171b', p(.121, -.072-gape*.46), scale*v(.064, .028+gape, .104), 8)
    m.oval(h, hide, p(.135, -.035), scale*v(.047, .045, .101), 7, FLESH)
    if cyclops:
        for x, r, c in ((.124, .071, TAR), (.145, .043, CORD), (.166, .029, 'a76735'), (.18, .014, COAL)):
            m.oval(h, c, p(x, .037), scale*v(.025, .67*r, r), 9)
        for side in SIDES:
            m.tube(h, hide, p(.156, .061), p(.075, .085, .115*side), .034*scale, .045*scale, 8, FLESH)
            m.vane(h, p(.166, .015, .031*side), p(.067, -.024, .128*side), .019*scale, X,
                   hide, TAR, FLESH, .46)
    else:
        length = .241 if m.name == 'troll' else .211 if goblin else .186
        m.loft(h, hide, [(p(length-.024, -.052), .024*scale, .023*scale, RUST),
                         (p(length-.038, -.027), .041*scale, .052*scale),
                         (p(.137, .017), .028*scale, .036*scale),
                         (p(.128, .06), .024*scale, .023*scale)], 7, FLESH)
    for s in SIDES:
        if not cyclops:
            m.oval(h, SHADOW, p(.12, .022, s*.078), scale*v(.034, .024, .047), 5)
            m.oval(h, 'e8bd6d', p(.149, .021, s*.077), scale*v(.012, .012, .018), 5, FLESH)
            m.spike(h, COAL, p(.159, .021, s*.077), p(.164, .021, s*.077), .006*scale, CLOTH, 4)
            m.vane(h, p(.163, .01, .032*s), p(.054, -.046, .146*s), .032*scale, X+.6*s*Z,
                   hide, GOBLIN_DARK if goblin else RUST, FLESH, .75)
            m.vane(h, p(.154, -.026, .046*s), p(.139, -.081, .092*s), .011*scale,
                   X, RUST, hide, FLESH)
            m.tube(h, hide, p(.159, .032, s*.021), p(.091, .069, s*.137), .021*scale, .035*scale, 6, FLESH)
            length = .305 if goblin else .187
            m.vane(h, p(0, -.021, .088*s), p(-.123, .117, length*s), .063*scale,
                   X, hide, GOBLIN_DARK if goblin else hide, CLOTH, .41)
            if goblin:
                m.vane(h, p(.033, .002, .119*s), p(-.054, .112, length*.87*s), .036*scale,
                       X, '8e6636', GOBLIN_DARK)
        m.spike(jaw, IVORY, p(.162, -.106-gape, .084*s),
                p(.206, .003 if roar else -.05, .095*s), scale*(.01 if goblin else .022), CLOTH)
        for i in range(3 if roar else 1):
            z = s*(.012+i*.024)
            m.spike(h, FANG, p(.185-i*.006, -.049, z),
                    p(.192-i*.006, -.074-i*.006, z), .011*scale, CLOTH, 4)
        if m.name in ('hobgoblin', 'wolf-raider', 'orc-berserker', 'ogre-mage', 'cyclops-king'):
            m.vane(h, p(.127, .011, .099*s), p(.049, -.077, .127*s), .029*scale,
                   s*Z+.5*X, OCHRE, RUST, bend=.63)
    return h


def bare_legs(m, colour, width, boot=False, paws=False):
    for s in SIDES:
        hip = v(-.046, .513, width*s)
        knee = v(.078+.048*s, .292, width*s*1.52)
        ankle = v(.078*s-.036, .071, width*s*1.45)
        leg = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', leg, knee, s)
        foot = m.bone('Hoof', shin, ankle, s)
        if m.detail:
            fine.leg(m, leg, shin, foot, hip, knee, ankle, s, colour, width, boot, paws)
            continue
        m.loft(leg, colour, [(knee-.037*Y, .51*width, .52*width),
                             (knee, .73*width, .62*width, colour, blend(shin, leg, .55)),
                             (.77*knee+.23*hip+.016*X, .86*width, .79*width),
                             (.46*knee+.54*hip+.01*X, 1.06*width, .96*width),
                             (hip, 1.12*width, width), (hip+.056*Y, .68*width, .72*width)], 9, FLESH)
        m.loft(shin, BOOT if boot else colour, [(ankle-.025*Y, .53*width, .55*width),
               (.24*knee+.76*ankle-.01*X, .56*width, .5*width),
               (.56*knee+.44*ankle-.028*X, .81*width, .73*width),
               (.75*knee+.25*ankle-.024*X, .8*width, .69*width),
               (knee+.028*Y, .66*width, .62*width)], 8, LEATHER if boot else FLESH)
        if boot:
            m.tube(shin, BELT, knee-.042*Y, knee-.016*Y, .08, .077)
        if m.name in ('goblin', 'hobgoblin', 'orc', 'orc-berserker', 'ogre', 'ogre-mage'):
            for i in range(3 if width > .11 else 2):
                k = .08+.21*i
                base = (1-k)*ankle+k*knee
                m.tube(shin, CORD if not i else '735543', base, base+v(.004, .024),
                       width*(.66+i*.115), n=7, finish=LEATHER)
        m.loft(foot, BOOT if boot else colour, [(ankle+v(.045, -.07), .115, .82*width),
               (ankle+v(.046, -.039), .119, .84*width), (ankle, .057, .65*width)], 8)
        if not boot:
            for i in range(-1, 2):
                toe = ankle+v(.144-.014*abs(i), -.039, width*.49*i)
                m.oval(foot, colour, toe, (.048, .038, .034), 5)
                if paws:
                    m.spike(foot, BONE, toe, toe+v(.083, -.028), .027, CLOTH)


def kilt(m, radius):
    if m.detail:
        return fine.kilt(m, radius)
    # A gathered hide drops from the belt in torn panels on either side of the legs.
    start = len(m.xyz)
    for k, (y, x, r, dye) in enumerate(((.317,.198,.049,BOOT),(.395,.181,.039,'936746'),
                                        (.486,.162,.018,'715039'),(.539,.151,.002,TAR))):
        for i in range(22):
            a = tau*i/22
            fold = 1-.114*(i%2)*(1-k*.27)
            hem = (1-k/3)**2*(.044*sin(i*2.7)+.031*sin(4*a)+.038*abs(sin(a)))
            p = v(-.022+x*fold*cos(a), y+hem, -(radius+r)*fold*sin(a))
            m.point(0,p,dye if i%2==0 else '594337',LEATHER)
        if k:
            m.join(start+22*(k-1),22)
    m.loft(0, BELT, [(v(-.016, .51), .165, radius+.017), (v(-.016, .561), .156, radius+.008,
                     'a88357')], 12, LEATHER)
    for i in (-1, 0, 1):
        m.vane(0, v(.132, .535, i*.052), v(.222, .243+.051*abs(i), .066*i), .046, X,
               'aa8353', OCHRE if 'orc' in m.name else '77513b', LEATHER, .87)
    m.oval(0, AXE, v(.151, .548), (.024, .041, .05), 6, METAL)
    for s in SIDES:
        m.vane(0, v(-.012, .536, radius*s), v(-.097, .31, (radius+.069)*s),
               .041, s*Z, BLUE, BLUE, TEAM, .45)


def arm(m, parent, s, shoulder, elbow, hand, colour, width, action='UpperArm', bracer=False, shared=None):
    upper = shared if shared is not None else m.bone(action, parent, shoulder, s)
    lower = m.bone('Elbow' if action == 'UpperArm' else 'Forearm', upper, elbow, s)
    wrist = m.bone('Grip', lower, hand, s)
    if m.detail:
        fine.arm(m, upper, lower, wrist, shoulder, elbow, hand, s, colour, width, bracer)
        return wrist
    # Transition the cap into the biceps, elbow and pronator without ball joints.
    direction = unit(elbow-shoulder)
    n = 11 if width > .09 else 7
    m.loft(upper, colour, [(shoulder-width*direction, width*.47, width*.48),
           (shoulder-width*.57*direction, width*1.1, width*1.08),
           (shoulder, width*1.31, width*1.29),
           (.74*shoulder+.26*elbow, width*1.18, width*1.04),
           (.46*shoulder+.54*elbow+.16*width*X, width*1.25, width*.97),
           (.19*shoulder+.81*elbow, width*.84, width*.82),
           (elbow+width*.47*direction, width*.61, width*.59, colour, blend(upper, lower, .46))],
           n, FLESH, direction, X)
    m.loft(lower, colour, [(elbow-.043*unit(hand-elbow), width*.65, width*.61),
           (elbow, width*.86, width*.91),
           (.72*elbow+.28*hand, width*1.11, width*1.16),
           (.38*elbow+.62*hand, width*.86, width*.91),
           (hand, width*.58, width*.61)], n, FLESH, hand-elbow, Z)
    if width > .092 and 'behemoth' not in m.name:
        for i in range(-1, 2):
            start = elbow+width*(.69*s*Z+.38*i*Y)
            m.vane(lower, start, hand+width*(.69*s*Z+.22*i*Y), width*.245, s*Z,
                   colour, colour, FLESH, .94)
        if m.name in ('ogre', 'ogre-mage', 'cyclops-king'):
            for i in range(6):
                d = hand-elbow
                a = elbow+(.26+.095*i)*d
                m.tube(lower, CORD if i in (0, 4) else BELT, a, a+.087*d,
                       width*(1.15-.061*i), n=10, finish=LEATHER)
    if bracer:
        m.tube(lower, '694736', .78*elbow+.22*hand, .18*elbow+.82*hand, 1.15*width, .9*width, 8, METAL)
        m.tube(lower, RUST, .26*elbow+.74*hand, .16*elbow+.84*hand, 1.04*width, .92*width, 8, METAL)
    m.oval(wrist, colour, hand, width*v(.89, 1.04, .81), 6, FLESH)
    if width > .09:
        m.tube(wrist, colour, hand+width*v(.22, .91, -.33*s),
               hand+width*v(.87, .41, -.49*s), .42*width, .32*width, 8, FLESH)
    for i in range(3):
        p = hand + width*v(.64, (i-1)*.52, -.53*s)
        m.tube(wrist, colour, p, p+width*v(.058, -.02, 1.03*s), .31*width, n=5)
    return wrist


def weapon(m, wrist, s, hand, kind):
    joint = m.bone('Pike' if kind in ('spear', 'staff') else 'Sword', wrist, hand, s)
    axis = unit({'spear': v(.08, 1), 'staff': v(.09, 1), 'axe': v(.82, .57),
                 'scimitar': v(.99, .08), 'sabre': v(.99, .08),
                 'cleaver': v(.96, -.31), 'tree': v(-1, .24, -.24) if m.name == 'ogre' else v(.51, .84)
                 }.get(kind, v(.53, 1)))
    edge = v(axis[1], -axis[0])
    length = {'spear': .74, 'staff': .78, 'club': .48, 'tree': .63, 'axe': .37,
              'scimitar': .071, 'sabre': .071, 'cleaver': .088, 'flail': .32}[kind]
    head = hand+length*axis
    butt = hand-axis*(.518 if kind in ('spear', 'staff') else .162)
    if kind == 'flail':
        butt = hand-.103*axis
    if kind == 'staff':
        butt = hand-axis*.678
    if m.detail:
        fine.weapon(m, joint, hand, axis, head, butt, kind, s)
        if kind == 'axe' and s == -1:
            m.bone('Grip', joint, head, label='muzzle')
        return
    thick = kind == 'tree'
    m.tube(joint, BONE if kind == 'staff' else WOOD, butt, head, .042 if thick else .024,
           .102 if thick else .028, 8)
    m.tube(joint, BOOT, hand-.122*axis, hand+.069*axis, .034, n=7)
    if kind in ('spear', 'club', 'axe', 'tree', 'flail'):
        for i in range(3):
            a = head-axis*(.06+i*.031)
            m.tube(joint, CORD if i % 2 else RUST, a, a-.023*axis, .038 if not thick else .109, n=7)
    if kind == 'spear':
        m.vane(joint, head-.066*axis, head+.206*axis, .057, Z, DARK, STEEL, METAL)
        m.vane(joint, head, head+v(-.159, -.149), .042, Z, OCHRE, RUST)
    elif kind == 'staff':
        m.oval(joint, IVORY, head, (.077, .108, .093), 8)
        for side in SIDES:
            m.oval(joint, SHADOW, head+v(.065, .005, .04*side), (.022, .036, .028), 6)
            horn(m, joint, head+.056*side*Z, head+v(-.032, .046, .137*side),
                 head+v(-.156, .184, .163*side), .037)
            m.vane(joint, head+.111*side*Z, head+v(-.089, -.24, .132*side), .046, Z, OCHRE, BONE)
    elif kind == 'tree':
        for i in range(5):
            d = edge*cos(i*tau/5)+Z*sin(i*tau/5)
            m.vane(joint, hand+.098*axis, head+d*.128, .043, d, BOOT, BELT, FUR, .98)
        for i in range(11):
            side = edge*cos(tau*i/11)+Z*sin(tau*i/11)
            a = hand+.206*axis+side*.048
            m.vane(joint, a, head+side*.098+axis*(.033+.042*sin(3*i)), .035,
                   side, '50301e', CORD if i%3 else '704229', 6, .76)
        m.tube(joint, LINEN, head-.138*axis, head-.102*axis, .109, .114, 7)
        m.tube(joint, BELT, head-.204*axis, head+.16*Z-.028*axis, .064, .052)
        for i in range(7):
            d = edge*cos(i*tau/7)+Z*sin(i*tau/7)
            a = head-.244*axis+.067*d
            tip = head+(.071+.064*sin(i*3))*axis+.098*d
            sweep(m,joint,[(a,.034,'55331c'),(.5*(a+tip)+.026*d,.031,'65422c'),
                  (tip,.009,'996139')],5,6)
    elif kind in ('club', 'flail'):
        if kind == 'flail':
            joint = m.bone('Censer', joint, head, s)
            for i in range(6):
                end = head+v(.009, -.064)
                m.tube(joint, STEEL if i % 2 else DARK, head, end, .018, n=5, finish=METAL)
                head = end
        if kind == 'club':
            m.loft(joint, '664432', [(head-.147*axis,.046,.043), (head-.084*axis,.081,.076),
                   (head+.046*axis,.101,.094,BOOT), (head+.132*axis,.084,.082,'926041')],
                   6, 6, axis, Z, .12)
        else:
            m.oval(joint, DARK, head, (.106, .116, .093), 8, METAL)
        for i in range(9):
            d = edge*cos(i*tau/9)+Z*sin(i*tau/9)+axis*(.54 if i % 2 else -.46)
            m.spike(joint, STEEL, head+.064*d, head+.163*d, .034)
    elif kind == 'axe':
        # The axe head has a broad flaring bit and a back spike.
        m.loft(joint, DARK, [(head-.077*edge, .053, .041), (head+.052*edge, .049, .028),
               (head+.102*edge, .09, .034, AXE), (head+.126*edge, .138, .024, '835046'),
               (head+.149*edge, .133, .008, STEEL), (head+.168*edge, .077, .004, PALE)],
               5, METAL, edge, axis)
        m.spike(joint, STEEL, head-.054*edge, head-.157*edge, .042)
        if s == -1:
            m.bone('Grip', joint, head, label='muzzle')
    else:
        long = kind == 'scimitar'
        length = .644 if long else .58 if kind == 'sabre' else .352
        width = .093 if kind == 'cleaver' else .068 if long else .05
        bend = -.109 if kind != 'cleaver' else .014
        m.tube(joint, BRONZE, head-.112*edge, head+.098*edge, .022, n=6, finish=METAL)
        m.loft(joint, AXE, [(head, width*.48, .023, DARK), (head+length*.22*axis, width*.88, .019),
               (head+length*.65*axis+edge*(bend*.09), width*.95, .014),
               (head+length*.81*axis+edge*(bend*.36), width*1.16, .017, STEEL),
               (head+length*axis+edge*bend, .085 if kind == 'cleaver' else .002, .005, PALE)],
               5, METAL, axis, edge)


def canine(m, parent, p, fur, gnoll):
    head = m.bone('Bite' if not gnoll else 'Skull', parent, p-.092*X)
    jaw = m.bone('Jaw', head, p-.048*Y, label='canine')
    if m.detail:
        return fine.canine(m, head, jaw, p, fur, gnoll)
    m.loft(head, fur, [(p-.126*X, .079,.07), (p-.061*X,.134,.139),
           (p+.029*X, .131,.127), (p+v(.089,-.014),.096,.116),
           (p+v(.131, -.018), .064, .074), (p+v(.194,-.042),.054,.078),
           (p+v(.235, -.048), .046, .063, BOOT if gnoll else LINEN)], 7, FUR, X, Y)
    m.oval(head, COAL, p+v(.238, -.037), (.036, .038, .064))
    m.tube(jaw, SHADOW, p-.07*Y, p+v(.207, -.116), .087, .054)
    m.tube(jaw, LINEN, p-.11*Y, p+v(.211, -.148), .061, .041)
    for s in SIDES:
        m.spike(head, fur, p+v(-.049, .072, .077*s), p+v(-.121, .222, .149*s), .068, FUR)
        m.oval(head, DARK, p+v(.077, .035, .107*s), (.036, .029, .028), 6)
        m.oval(head, CORD, p+v(.093, .029, .13*s), (.018, .013, .013), 5, FLESH)
        m.vane(head, p+v(.115, .046, .071*s), p+v(-.029, .099, .149*s), .032,
               s*Z+X, fur, TAR, FUR, .58)
        if not gnoll:
            for i in range(6):
                a = p+v(.091-.009*i, .031-.021*i, .109*s)
                m.vane(head, a, a+v(-.14, -.066-.013*i, .061*s), .036, s*Z,
                       '9c8974', 'd0c3aa', FUR, .65)
            if m.name == 'wolf-raider':
                m.vane(head, p+v(-.086, .092, .032*s), p+v(.166, .042, .084*s), .093,
                       Y+s*Z, AXE, '594738', METAL, .36)
                m.vane(head, p+v(.092, .044, .069*s), p+v(-.132, -.118, .184*s), .073,
                       X+s*Z, AXE, '714124', METAL, .47)
        for i in range(3):
            root = p+v(.095+.046*i, -.063, (.078-i*.008)*s)
            m.spike(head, BONE, root, root-v(.012, .045+.014*i), .019, CLOTH)
        for i in range(4):
            a = p+v(-.02, .113-.044*i, .093*s)
            m.vane(head, a, a+v(-.204+.04*sin(i*3), -.128, .078*s), .061, s*Z,
                   fur, BOOT if gnoll else DARK, FUR,.49)


def brute(m):
    name = m.name
    gob = name in ('goblin', 'hobgoblin')
    big = name in ('ogre', 'ogre-mage', 'troll') or name.startswith('cyclops')
    gnoll, troll = name == 'gnoll', name == 'troll'
    cyclops, king = name.startswith('cyclops'), name == 'cyclops-king'
    rage, mage = name == 'orc-berserker', name == 'ogre-mage'
    hide = {'troll': '797854', 'gnoll': '9e8059', 'cyclops-king': '70655f',
            'cyclops': '96847a',
            'orc': '91805e', 'orc-berserker': 'a18463'}.get(name, GOBLIN if gob else '96816d')
    w = .136 if gob else .25 if big else .195
    bare_legs(m, hide, .07 if gob else .125 if big else .099, name.startswith('orc'), gnoll or troll)
    kilt(m, w+.012)
    spine = m.bone('Spine', 0, v(0, .54))
    cloth = '725136' if gob or gnoll else hide
    fat = big and not cyclops
    if m.detail:
        fine.chest(m, spine, hide, w, gob, gnoll, fat)
    else:
        trunk(m, spine, w, cloth, fat, big, gob, gnoll)
    p = v(.166 if troll or gnoll else .127 if gob else .085, 1.044 if gob or gnoll or troll else 1.081)
    if gnoll:
        canine(m, spine, p, hide, True)
    else:
        h = snarl(m, spine, p, .843 if gob else .758 if big else .661, hide, gob, cyclops, rage)
        if king:
            crest(m, h, p, .806, True)
        if m.detail:
            fine.headdress(m, h, p)
        else:
            headgear(m, h, p, name, troll, mage, gob, big)
    if not m.detail:
        dress(m, spine, name, hide, w, gob, gnoll, big, cyclops, mage, king, rage, troll,
              None if gnoll else h, p)
    gear = {'goblin':'spear', 'hobgoblin':'club', 'orc':'cleaver', 'orc-berserker':'axe',
            'ogre':'tree', 'ogre-mage':'staff', 'gnoll':'flail', 'troll':'tree'}
    arms(m, spine, name, hide, w, big, cyclops, king, rage, troll, gnoll, gear)


def trunk(m, spine, w, cloth, fat, big, gob, gnoll):
    m.loft(spine, cloth, [(v(-.023, .502), .142, w, cloth, 0),
           (v(.006, .587), .202 if fat else .125, w*.83, cloth, blend(0,spine,.55)),
           (v(.012, .671), .216 if fat else .133, w*.88),
           (v(-.005, .762), .192 if fat else .73*w, w),
           (v(-.014, .832), .84*w, 1.13*w),
           (v(-.031, .903), .82*w, 1.17*w),
           (v(-.024, .979), .71*w, .8*w),
           (v(.044, 1.038), .107, .104)], 16 if big else 9, LEATHER if gob or gnoll else FLESH)


def headgear(m, h, p, name, troll, mage, gob, big):
    if name == 'hobgoblin' or troll or mage or name.startswith('orc') or gob:
        if name == 'hobgoblin':
            m.loft(h, '614533', [(p+v(-.083,-.113),.124,.142), (p+v(-.054,.031),.151,.164),
                   (p+v(.029,.095),.166,.149,'896641'), (p+v(-.041,.156),.082,.071)],
                   9, LEATHER, folds=.083)
        if troll or mage or name.startswith('orc') or gob:
            locks(m, h, p, 4 if not big else 9, .107 if gob else .358 if big else .171,
                  .146 if big else .106, '42332a', '675643')
        if mage:
            m.oval(h, 'c5a474', p+v(.019, .084), (.147, .108, .142), 10)
            for s in SIDES:
                m.oval(h, COAL, p+v(.129, .085, .051*s), (.02, .04, .039))
                for i in range(5):
                    a = p+v(.013-.032*i, .08, .103*s)
                    m.vane(h, a, a+v(-.093, -.328+.023*i, .071*s), .052, s*Z, RUST, TAR, LEATHER, .84)
            for s in SIDES:
                sweep(m,h,[(p+v(-.051,.109,.081*s),.051,TAR),
                      (p+v(-.068,.149,.158*s),.042,'795c3b'),
                      (p+v(-.093,.204,.223*s),.039,'a47f5b'),
                      (p+v(-.081,.279,.227*s),.022,BONE),
                      (p+v(-.058,.326,.187*s),.003,IVORY)],7,CLOTH,X)
                for j in range(5):
                    a=p+v(.094-.021*j,-.078,.062*s)
                    m.vane(h,a,a+v(.026,-.197+.049*cos(3*j),.052*s),.024,X+s*Z,TAR,'583925',FUR,.69)


def dress(m, spine, name, hide, w, gob, gnoll, big, cyclops, mage, king, rage, troll, h, p):
    if not gob and not gnoll:
        for s in SIDES:
            if not big:
                m.oval(spine, hide, v(.415*w, .846, .465*w*s), (.42*w, .113, .61*w), 9, FLESH)
            else:
                m.loft(spine, hide, [(v(.107, .74, .11*s), .052, .09),
                       (v(.111, .792, .123*s), .111, .136),
                       (v(.091, .879, .139*s), .104, .131),
                       (v(.062, .928, .178*s), .067, .085)], 12, FLESH)
                if cyclops:
                    for j in range(3):
                        a = v(.12, .739-j*.064, .059*s)
                        m.oval(spine, hide, a, (.035, .063, .067), 9, FLESH)
                        m.vane(spine, a+.056*s*Z, a+v(-.064,-.09,.085*s),.033,
                               X+s*Z, hide, '635344', FLESH, .81)
                elif not mage:
                    for j in range(3):
                        z=.037+.043*j
                        sweep(m,spine,[(v(.175,.785,z*s),.013,hide),
                              (v(.199,.699,z*s),.017,hide),
                              (v(.177,.645,(z+.036)*s),.005,'554132')],5,FLESH)
                m.tube(spine, hide, v(-.021, .975, .051*s), v(-.047, .843, .241*s),
                       .098, .106, 10, FLESH)
                if mage or king:
                    for j in (-1, 1):
                        m.vane(spine, v(.218, .899, .157*s), v(.214, .77+.042*j, .043*s),
                               .016, X, OCHRE, RUST, FLESH, .42)
            if rage or mage or king or troll:
                for i in range(3):
                    a = v(.88*w, .89, (.5*w+i*.031)*s)
                    m.vane(spine, a, a+v(.018, -.121, -.065*s), .016, X,
                           'b6db73' if troll else OCHRE, RUST, bend=.55)
    if big:
        pelt(m, 0, v(-.026, .556), .154, .281, .189, 23, TAR, '8e6443')
        m.loft(0, '876346', [(v(-.017, .506), .178, .283), (v(-.017, .529), .182, .29, CORD),
                             (v(-.017, .559), .176, .287)], 24, LEATHER, folds=.045)
        if not cyclops:
            pelt(m, spine, v(-.028, .989), .119, .23, .217, 14, BELT if not troll else '716939',
                 TAR, .107)
        if mage:
            for i in range(-2, 3):
                a = v(.177, .552, .047*i)
                m.vane(0, a, a+v(.041, -.38+.054*abs(i), .03*i), .044, X,
                       '9c6344', OCHRE if i%2 else 'b08c62', LEATHER, .33)
                m.spike(0, BONE, a+.018*X, a+v(.041, -.076), .014, CLOTH)
        if troll:
            locks(m, h, p-.092*Y, 8, .353, .192)
            for s in SIDES:
                for j in range(8):
                    a = v(-.055-.014*j, .954-.032*j, .205*s)
                    m.vane(spine, a, a+v(-.265, -.142, .102*s), .058, s*Z, '807d48', '443c29', FUR, .89)
    if name in ('ogre','cyclops','troll'):
        # A weight-bearing shoulder sling follows the curved chest.
        dye = '524038' if cyclops else '674329'
        path = [v(-.189,.814,.136),v(-.155,.958,.182),v(-.044,1.005,.217),
                v(.099,.981,.212),v(.182,.913,.203),v(.211,.824,.154),
                v(.216,.749,.091),v(.233,.65,.023),v(.185,.554,-.062)]
        if cyclops:
            path = [p-v(.068*min(1,max(0,(.797-p[1])/.071)),0) for p in path]
        sweep(m,spine,[(a,.045 if i<5 else .031,dye) for i,a in enumerate(path)],8,LEATHER)
        for j in (3,4,5,6):
            m.oval(spine,AXE,path[j]+v(.031,.01,.024),(.019,.022,.021),6,METAL)
    if name == 'orc' or gob or gnoll:
        for s in SIDES:
            m.tube(spine, BOOT, v(.61*w, .955, .86*w*s), v(.172, .612, -.081*s), .028, n=5, finish=LEATHER)
            m.oval(spine, BRONZE, v(.179, .785, .021*s), (.023, .039, .033), 5, METAL)
    if name == 'orc' or gob:
        for i in range(3 if name == 'orc' else 1):
            a = v(.004, .904-.034*i, w+.023*i)
            m.loft(spine, '654331', [(a-.031*Y, .113, .117), (a, .118, .119, 'a77849'),
                                (a+.065*Y, .074, .089)], 7, LEATHER)
    if rage or mage:
        for i in range(-4, 5):
            a = v(w*.92-.004*i*i, .847+.006*i*i, i*.047)
            m.spike(spine, IVORY, a, a+v(.036, -.072+.012*abs(i)), .017, CLOTH)
    if name in ('goblin','orc'):
        for j in range(4):
            u = .75+.039*j
            x = .116 if gob else .152
            m.tube(spine,CORD,v(x,u,-.046),v(x,u-.018,.046),.008,n=5,finish=LEATHER)
            m.tube(spine,TAR,v(x,u,.046),v(x,u-.018,-.046),.009,n=5,finish=LEATHER)
    if troll or gnoll:
        for i in range(10):
            a = v(-.13+.012*i, .749+.034*i, .044*(-1)**i)
            m.vane(spine, a, a+v(-.207, .093), .074, Z, hide, COAL if gnoll else '98a047', FUR)


def arms(m, spine, name, hide, w, big, cyclops, king, rage, troll, gnoll, gear):
    lift = m.bone('Throw', spine, v(0, 1.073 if king else .886)) if cyclops else None
    if cyclops:
        rock = v(.242 if king else .135, 1.569 if king else 1.19, .0 if king else -.41)
        # A single weathered slab with broken, asymmetrical edges.
        rx, ry, rz = (.293, .232, .377) if king else (.205, .192, .193)
        # Jagged strata climb obliquely to the broken face. Split the main
        # planes at the faults so the facets retain their sharp highlights.
        points = []
        beds = [(-.86,.52,'453b34'),(-.64,.86,'56493f'),(-.36,.98,'685a4b'),
                (-.28,.92,'493d34'),(-.14,1.04,'6b5d51'),(.38,1.01,'736555'),
                (.61,.91,'574c45'),(.82,.72,'968679'),(.91,.42,'9a8b7a')]
        sides = 13
        for j,(y,r,dye) in enumerate(beds):
            for i in range(sides):
                a = tau*i/sides+.041*sin(3*j+i)
                k = r*(1+.132*sin(i*2.7)+.064*cos(i*2.17+j))
                x,z = rx*k*cos(a),-rz*k*sin(a)
                points.append((rock+v(x-.051*y,ry*y+.21*x-.12*z+.014*sin(3*i+j),z),dye))
        def fragment(a,b,c):
            if m.detail:
                fine.sculpt.granite(m,lift,points,a,b,c,rock,v(rx,ry,rz))
                return
            m.tris.append(tuple(m.point(lift,points[k][0],points[k][1],ROCK) for k in (a,b,c)))
        for j in range(1,len(beds)):
            for i in range(sides):
                a,b=(j-1)*sides+i,(j-1)*sides+(i+1)%sides
                fragment(a,b,a+sides)
                fragment(b,b+sides,a+sides)
        end=len(points)-sides
        for i in range(1,sides-1):
            fragment(0,i+1,i)
            fragment(end,end+i,end+i+1)
        m.bone('Grip', lift, rock, label='muzzle')
    for s in SIDES:
        shoulder = v(0, .879, w*s)
        armed = (s == -1 or rage) and not cyclops
        raising = cyclops and (king or s == -1)
        elbow = v(.078 if raising else -.028, 1.195 if king else .925 if raising else .631, (w+.122)*s)
        hand = v(.239 if king else .132, 1.45 if king else 1.081, (.313 if king else .363)*s) if raising else v(
            .239 if armed else .145, (.706 if s == -1 else .481) if armed else .423, (w+.109)*s)
        if troll:
            hand += v(.15, -.164)
        if name == 'ogre' and armed:
            hand, elbow = v(.292, 1.012, -.293), v(.146, .742, -.415)
        if rage or name == 'orc' or gnoll:
            hand[1] = .585 if rage and s < 0 else .459 if s < 0 else .533
            if rage:
                hand[2] += .113*s
                hand[0] += .056*s
        wrist = arm(m, spine, s, shoulder, elbow, hand, hide, w*(.447 if big else .371),
                    'Throw' if raising or (rage and s == -1) else 'UpperArm',
                    king or name in ('hobgoblin', 'orc', 'gnoll'), lift if raising else None)
        if cyclops and not m.detail:
            for i in range(4):
                a = hand+v(.034*i-.051,.041 if raising else -.024,.067*s)
                extension = v(.017,.044 if raising else -.079,-.033*s)
                sweep(m,wrist,[(a,.027,hide),(a+extension,.021,hide),
                      (a+1.53*extension-.035*s*Z,.017,'775745')],6,FLESH)
        if armed:
            weapon(m, wrist, s, hand, gear[name])
        if gnoll and not m.detail:
            for i in range(3):
                m.oval(wrist, BOOT, hand+v(-.014*i, .049, .054*s), (.018, .021, .021), 5)
                m.spike(wrist, SHADOW, hand+v(.057, .041*(i-1)), hand+v(.123, .037*(i-2)), .017)


def mounted(m):
    wolf = m.name.startswith('wolf')
    chief = m.name == 'centaur-warchief'
    raider = m.name == 'wolf-raider'
    coat = ('6f6157' if raider else '978877') if wolf else ('935d42' if chief else 'ae7959')
    sections = [(-.451, .537, .076, .097), (-.376, .509, .191, .162),
          (-.161, .488, .162, .162), (.021, .468, .188, .178),
          (.198, .493, .195, .191), (.282, .499, .149, .151), (.349, .501, .108, .096)]
    if m.detail:
        sections.insert(0,(-.461,.531,.031,.032))
        m.loft(0,coat,[(v(x,y),ry,rz) for x,y,ry,rz in sections],32,FUR,X,Y,smooth=4)
    else:
        barrel(m, coat, sections)
    if wolf:
        brush = m.bone('Tail', 0, v(-.38, .534))
        sweep(m, brush, [(v(-.373,.526),.042,coat),(v(-.494,.53),.082,coat),
                         (v(-.609,.497),.093,coat),(v(-.716,.433),.076,'947b64'),
                         (v(-.799,.354),.041,'c9b8a4'),(v(-.855,.311),.006,LINEN)],7,FUR)
        for i in range(-2,3):
            m.vane(brush, v(-.454,.522,.023*i),v(-.787+.03*i,.287+.028*i,.035*i),
                   .052,Z,coat,LINEN,FUR,1.1)
        neck = m.bone('Neck', 0, v(.245, .53))
        m.tube(neck, coat, v(.216, .508), v(.433, .696), .195, .127, 10, FUR)
        canine(m, neck, v(.481, .717), coat, False)
        for s in SIDES:
            lion_leg(m, s, coat)
            hip = v(.217, .499, .118*s)
            ankle = v(.273+.089*s, .089, .139*s)
            leg = m.bone('Foreleg', 0, hip, s)
            paw = m.bone('Hoof', leg, ankle, s, 'front')
            m.loft(leg, coat, [(ankle, .046, .044), (.59*hip+.41*ankle-.046*X, .079, .066),
                   (hip, .128, .109), (hip+.091*Y, .076, .082)], 8, FUR)
            m.oval(paw, LINEN, ankle+v(.051, -.041), (.103, .061, .069))
            for i in range(-1, 2):
                a = ankle+v(.119-.017*abs(i), -.046, .043*i)
                m.oval(paw, 'bca088', a, (.052, .048, .027), 6, FUR)
                m.spike(paw, TAR, a, a+v(.067, -.036), .016, CLOTH)
            for i in range(8):
                a = v(.377-.026*i, .683-.014*i, .116*s)
                m.vane(neck, a, a+v(-.086+.038*sin(4*i), -.191+.038*cos(i), .097*s), .052,
                       s*Z, coat, '665445' if raider else 'cebc9c', FUR, .73)
            if raider:
                for i in range(3):
                    a = v(.398-.073*i, .776-.037*i, .114*s)
                    m.vane(neck, a, a+v(-.132, -.261, .098*s), .107, s*Z, STEEL, DARK, METAL, .34)
                    m.spike(neck, STEEL, a, a+v(-.078, .093, .074*s), .036)
    else:
        root = v(-.40, .657)
        brush = m.bone('Tail', 0, root)
        for i in range(-4, 5):
            side = i*.016
            start = root+v(.017*cos(2*i),-.004*abs(i),side)
            finish = v(-.689+.018*i,.083+.035*abs(i),side*1.53)
            sweep(m, brush, [(start,.024,TAR), (v(-.518,.549+.023*i,side),.042,BOOT),
                   (v(-.546+.018*i,.321,.023*i),.036,'4c3328'), (finish,.004,'30211f')], 5, FUR)
        for s in SIDES:
            for front in (False, True):
                horse_leg(m, coat, s, front, False)
    x = -.072 if wolf else .209
    rider = m.bone('Rider', 0, v(x, .605))
    hide = GOBLIN if wolf else SKIN
    m.loft(rider, '67432c' if wolf else hide, [(v(x, .582), .124, .136, BOOT, 0),
           (v(x, .705), .11, .129),(v(x+.008,.771),.103,.114),
           (v(x+.017, .886), .125, .167), (v(x+.009,.936), .112,.173),
           (v(x+.019, .984), .078, .109), (v(x+.039, 1.041), .062, .059)], 10,
           LEATHER if wolf else FLESH)
    for s in SIDES:
        m.vane(0, v(-.101, .692, .09*s), v(-.146, .322, .217*s), .176,
               s*Z, '98573a' if not chief else OCHRE, BOOT, LEATHER, .41)
        m.vane(0, v(-.091, .63, .164*s), v(-.146, .341, .248*s), .04, s*Z, BLUE, BLUE, TEAM, .66)
        for i in range(6):
            a = v(-.269+.044*i, .597, .153*s)
            m.vane(0, a, a+v(-.045, -.221+.024*cos(i*4), .065*s), .041, s*Z,
                   'a16f4a' if not chief else OCHRE, '613f2a', LEATHER, .46)
        a = v(.182, .448, .191*s)
        m.tube(0, BELT, v(-.114, .677, .139*s), a, .025, n=8, finish=LEATHER)
        m.tube(0, BELT, a, v(.323, .588, .14*s), .025, n=8, finish=LEATHER)
        m.oval(0, BRONZE, a, (.052, .052, .018), 9, METAL)
        m.oval(0, AXE, a+.017*s*Z, (.032, .032, .011), 7, METAL)
        if wolf:
            knee = v(.042, .554, .217*s)
            m.tube(rider, BELT, v(x, .683, .094*s), knee, .08, .069)
            m.tube(rider, BOOT, knee, knee+v(-.047, -.169), .068, .049)
            m.oval(rider, BOOT, knee+v(.014, -.173), (.095, .054, .05))
    p = v(x+.074, 1.089)
    if wolf:
        head = snarl(m, rider, p, .617, hide, True)
        if raider:
            crest(m, head, p, .657)
        else:
            for s in SIDES:
                for j in range(4):
                    a=v(x+.071-.032*j,.94,.171*s)
                    m.vane(rider,a,a+v(-.296-.054*cos(j),-.321+.046*j,.023*s),.063,
                           s*Z+.51*Y,'9d673e','5d3628',FUR,.77)
                for j in range(5):
                    a=v(.291-.079*j,.563-.06*sin(3*j),.193*s)
                    m.oval(0,BRONZE,a,(.012,.015,.013),5,METAL)
    else:
        head = m.bone('Skull', rider, p-.071*Y)
        if not m.detail:
            first = len(m.xyz)
            features(m, head, p+.031*X, False, False, False, False, True)
            for i in range(first, len(m.xyz)):
                d = m.xyz[i]-p
                m.xyz[i] = p+v(1.13*d[0], 1.21*d[1], 1.22*d[2]/(1+2.75*abs(d[2])))
        m.oval(head, TAR, p+v(-.026, .018), (.083, .09, .078), 10, FUR)
        locks(m, head, p, 10, .236, .127)
        for s in SIDES:
            for i in range(6):
                a = p+v(.072-.007*i, -.039, .009*i*s)
                m.vane(head, a, a+v(-.042, -.067+.007*i, .014*s), .013, X+s*Z, TAR, BOOT, FUR, .74)
            m.loft(rider, 'ab6e50', [(v(x+.102,.824,.073*s),.036,.059),
                   (v(x+.111,.847,.077*s),.057,.079,SKIN),
                   (v(x+.094,.902,.086*s),.061,.088,SKIN),
                   (v(x+.059,.948,.092*s),.051,.066,SKIN)],11,FLESH)
            m.tube(rider, CORD, v(x+.085, .951, .103*s), v(x+.164, .838), .016, n=6, finish=LEATHER)
            for i in range(4):
                a = v(x+.098+.014*i, .951-.029*i, (.103-.025*i)*s)
                m.spike(rider, BONE, a, a+v(.013, -.064), .012, CLOTH)
            m.tube(rider, OCHRE, v(x+.12, .933, .084*s), v(x+.15, .88, .059*s), .01, n=6)
        for i in range(3):
            m.tube(rider, BELT, v(x, .673+.027*i), v(x, .703+.027*i), .145, .139, 12, LEATHER)
        for side in SIDES:
            for j in range(3):
                m.oval(rider, SKIN, v(x+.104, .815-j*.043, .042*side), (.048, .051, .041), 8, FLESH)
            m.tube(rider, '853629', v(x+.118, .953, .121*side), v(x+.167, .866, .068*side), .009, n=6)
            # Breast harness and polished rim at each shoulder.
            start = v(.135, .475, .17*side)
            end = v(.317, .602, .119*side)
            m.tube(0, CORD, start, end, .039, n=7, finish=LEATHER)
            m.tube(0, TAR, start+.014*side*Z, end+.014*side*Z, .03, n=7, finish=LEATHER)
            for i in range(4):
                t = i*.22
                m.oval(0, BRONZE, start*(1-t)+end*t+.038*side*Z, (.015, .015, .013), 6, METAL)
        pelt(m, rider, v(x, .692), .129, .134, .19, 16, 'a45936', '704632')
        if chief:
            m.oval(head, BONE, p+.063*Y, (.117, .084, .103), 9)
            m.spike(head, IVORY, p+v(.082, .084), p+v(.104, .012), .039, CLOTH)
            cape = m.bone('Mantle', rider, v(x, .937))
            # A single billowing mantle. Its gilt selvedge follows every fold.
            for j in range(10):
                t = j/9
                for i in range(-8,9):
                    u = i/8
                    drop = (.077+.093*t)*u*u
                    ripple = (.018+.019*t)*sin(11*u+3*t)+.06*sin(6*t)
                    pos = v(x-.76*t+.069*t*u*u,1.022-.18*t-drop+ripple, u*(.186+.152*t))
                    colour = 'e09c46' if j==8 or abs(i)==7 else '8c1e19' if i%2 else 'b43620'
                    k=m.point(cape,pos,colour,CLOTH)
                    if j and i>-8:
                        m.tris.extend([(k-18,k-1,k),(k-18,k,k-17)])
            for s in SIDES:
                a = v(x, .94, .156*s)
                m.oval(cape, 'a73724', a, (.138, .093, .088), 9, LEATHER)
                m.oval(cape, BRONZE, a+.124*X, (.018, .034, .034), 8, METAL)
                m.vane(cape, a+.065*Y, v(-.485, .725, .341*s), .061, Y+s*Z, 'b43929', RUST, LEATHER, .73)
    if wolf:
        locks(m, head, p, 6, .141, .088)
        pelt(m, rider, v(x, .987), .104, .159, .215, 12, '745539', TAR, .067)
        for s in SIDES:
            for i in range(3):
                a = v(x, .912-i*.039, (.149+i*.021)*s)
                m.loft(rider, '553c2a', [(a-.034*Y, .097, .071), (a, .114, .081, '8e674a'),
                                       (a+.051*Y, .081, .071)], 8, LEATHER)
            m.tube(rider, BELT, v(x+.054, .948, .154*s), v(x+.115, .707, -.093*s), .034,
                   n=6, finish=LEATHER)
            m.vane(rider, v(x-.021, .947, .147*s), v(-.536, .724, .179*s), .105,
                   s*Z+Y, BELT, TAR, LEATHER, .64)
            for i in range(-2, 3):
                a = v(x-.032, .941+.036*i, .13*s)
                m.vane(rider, a, a+v(-.37+.021*i, -.197, .043*s),
                       .035, s*Z+Y, '926747', BOOT, FUR, .58)
        m.oval(rider, AXE, v(x+.137, .774), (.021, .043, .039), 9, METAL)
    if chief or raider:
        for s in SIDES:
            horn(m, head, p+v(0, .067, .069*s), p+v(-.033, .142, .155*s),
                 p+v(-.134, .227, .121*s), .037)
    if m.detail:
        fine.mount(m, rider, head, p, x, brush, wolf, chief, raider, coat)
    if not wolf and not chief:
        steppe_bow(m, rider, x)
        return
    for s in SIDES:
        shoulder = v(x, .923, .141*s)
        armed = s == (1 if chief else -1)
        hand = v(x+.289, .947 if chief else .836, (.254 if chief else .296)*s) if armed else v(x+.253, .763, .177*s)
        wrist = arm(m, rider, s, shoulder, v(x+.066, .756, .231*s), hand, hide, .067,
                    'Throw' if chief and s == 1 else 'UpperArm', raider or chief)
        if armed:
            if chief:
                shaft = unit(v(1, -.063))
                tip = hand+.473*shaft
                m.tube(wrist, WOOD, hand-.413*shaft, tip, .017)
                m.vane(wrist, tip-.093*shaft, tip+.096*shaft, .046, Z, DARK, STEEL, METAL)
                m.bone('Grip', wrist, tip, label='muzzle')
                for i in range(-1, 2):
                    a = v(.117, .721, .046*i)
                    m.tube(0, WOOD, a, a-.538*X, .016)
                    m.vane(0, a-.456*X, a-.61*X, .037, Z, DARK, STEEL, METAL)
            else:
                weapon(m, wrist, s, hand, 'scimitar' if raider else 'sabre')


def steppe_bow(m, rider, x):
    root = v(x, .935)
    d, up = v(cos(.48), -sin(.48)), v(sin(.48), cos(.48))
    bow = m.bone('Bow', rider, root)
    grip = root+.536*d
    string = grip-.205*d
    nock = m.bone('Nock', bow, string)
    m.bone('Grip', bow, grip, label='muzzle')
    arm(m, rider, -1, root-.146*Z, root+.254*d-.104*Z, grip, SKIN, .056, 'Support', True, bow)
    draw = m.bone('DrawArm', rider, root+.146*Z, 1)
    elbow = root+v(.045, -.203, .204)
    shoulder = root+.146*Z
    m.loft(draw, SKIN, [(shoulder+.056*Y,.039,.037),(shoulder,.089,.079),
           (.53*shoulder+.47*elbow,.083,.061),(elbow,.055,.048)],11,FLESH,-Y,X)
    m.loft(draw, SKIN, [(elbow-.02*X,.044,.039),(.68*elbow+.32*string,.067,.058),
           (.44*elbow+.56*string,.054,.047),(string,.041,.039,SKIN,nock)],
           10,FLESH,string-elbow,Y)
    if m.detail:
        fine.archery(m, bow, draw, nock, string, grip, up, d, elbow)
    else:
        m.oval(nock, SKIN, string, (.048, .069, .053))
    for s in SIDES:
        bend = grip+.162*s*up-.023*d
        end = grip+.314*s*up-.156*d
        tip = end+.072*s*up+.047*d
        sweep(m,bow,[(grip,.021,BOOT),(grip+.079*s*up,.022,BELT),
              (bend,.024,WOOD),(.5*(bend+end)+.021*d,.02,'be8e50'),
              (end,.016,WOOD),(.5*(end+tip)-.014*d,.017,BOOT),(tip,.009,BONE)],9,6)
        for j in range(3):
            point=grip+s*up*(.048+.017*j)
            m.tube(bow,CORD,point,point+.009*up*s,.026,n=7,finish=LEATHER)
        m.tube(bow, LINEN, tip, string, .006, n=4, tip=nock)
    rim = v(-.316, .615, .22)
    m.tube(0, BELT, v(.016, .416, .2), rim, .059, .076, 8)
    m.tube(0, CORD, rim+v(.032, -.019), rim, .084, .085, 12, LEATHER)
    for i in range(5):
        a = rim+v(.016*i, -.018, .022*(i-2))
        b = a+v(-.162+.008*i, .1+.023*i)
        m.tube(0, WOOD, a, b, .008, n=4)
        m.vane(0, b+.081*X, b-.032*X, .021, Z, OCHRE, BONE)


def quill(m, bone, root, tip, width, normal, base, barb, dark, short=False):
    """Cambered flight feather. UV2 spans the vane, with the rachis at u=.5."""
    if m.detail:
        return fine.quill(m, bone, root, tip, width, normal, base, barb, dark, short)
    axis = tip-root
    cross = unit(np.cross(normal,axis))
    face = unit(np.cross(axis,cross))
    steps = 4 if short else 7
    for j in range(steps+1):
        t = j/steps
        breadth = width*(.061+.94*sin(t*tau*.5)**.46)
        p = root+t*axis+width*(sin(t*tau*.5)*.51*face+.41*t*t*cross)
        for u in (-1,0,1):
            point = p+u*breadth*(1+.19*u)*cross+.19*breadth*(1-abs(u))*face
            dye = base if t<.24 or u==0 else barb if u<0 or t>.81 else dark
            k=m.point(bone,point,dye,FEATHER)
            m.finish[k]=(FEATHER, .5+.5*u,t)
            if j and u>-1:
                m.tris.extend([(k-4,k-1,k),(k-4,k,k-3)])


def pinions(m, parent, folded, dark, middle, pale):
    """Vulture wrists frame the head. Eagle primaries fan outward over the tail."""
    storm = m.name == 'thunderbird'
    for s in SIDES:
        if folded:
            root, elbow, wrist = v(0, .901, .114*s), v(-.186, .888, .202*s), v(.018, 1.117, .254*s)
            tip, heel, flank = v(.024, .106, .411*s), v(-.427, .361, .33*s), v(-.161, .413, .216*s)
            face, width = v(.78, .02, s), .072
        else:
            root, elbow, wrist = v(.095, .65, .134*s), v(-.037, .948, .331*s), v(.073, 1.195, .488*s)
            tip, heel, flank = v(-.207, 1.823, 1.115*s), v(-.638, .734, 1.101*s), v(-.449, .411, .299*s)
            face, width = v(.89, .14, -.343*s), .131
        wing = m.bone('Wing', parent, root, s)
        if folded:
            wing = m.bone('Unfurl', wing, root, s)
        fore = m.bone('Forewing', wing, elbow, s)
        fan = m.bone('Fan', fore, wrist, s)
        feathers = [m.bone('Primary', fan, wrist, i, 'left' if s < 0 else 'right') for i in (-1, 0, 1)]
        if m.detail:
            fine.coverts(m, fore, fan, root, elbow, wrist, face, folded, dark, middle, pale)
        m.tube(wing, middle, root, elbow, .099, .084, 8, FUR, blend(wing, fore, .41))
        m.tube(fore, middle, elbow, wrist, .092, .066, 8, FUR, blend(fore, fan, .48))
        for i in range(9):
            t = i/8
            start = elbow+(wrist-elbow)*(.56+.44*t)
            end = heel+(tip-heel)*t+v(-.072, -.076 if folded else .11, (.11 if folded else .279)*s)*(4*t*(1-t))
            end += (.019 if folded else .043)*sin(i*4.3)*Y
            quill(m,feathers[i//3],start,end,width,face,
                  middle if i%2 else dark, pale if i%3==2 else middle, dark, folded)
            if not folded:
                # The wing coverts overlap the roots of the long flight feathers.
                for side in (-1, 1):
                    end_of_row = .31*start+.69*end+.068*side*face
                    quill(m,feathers[i//3], start+.025*side*face,end_of_row,.093,
                          side*face,middle,'70818e' if storm else 'ad8e6e',dark,True)
                    quill(m,feathers[i//3],start+.053*side*face,.43*start+.57*end_of_row+.071*side*face,
                          .089,side*face,pale if i%4==0 else middle,middle,dark,True)
        for i in range(8):
            t = i/7
            bone = blend(wing, fore, t)
            a = root+(elbow-root)*t+(wrist-elbow)*t*t
            b = flank+(heel-flank)*t-.088*Y*(4*t*(1-t))
            quill(m,bone,a,b,width,face,middle,dark if i%2 else pale,dark,True)
            for d in (face, -face):
                m.vane(bone, a+.056*d+.041*Y, .42*a+.58*b+.061*d+.314*t**3*(tip-heel),
                       width*.86, d, pale if i % 3 == 1 else middle, middle if i % 2 else dark, FUR, .42)
            if not folded:
                m.vane(bone, a+.086*Y, a+v(-.267, -.123, .088*s)+.098*face,
                       .081, face, middle, pale, FUR, .52)
        if storm:
            for i in range(3):
                a = wrist+v(-.111*i, -.073*i, .047*i*s)+.068*face
                for j, d in enumerate((v(-.173, .061, .167*s), v(.032, -.097, -.055*s), v(-.252, .071, .192*s))):
                    m.tube(fan, PALE if j == 1 else '77d9fc', a, a+d, .012, .008, 4, LIGHT)
                    a += d


def bird(m):
    harpy = m.name in ('harpy', 'fury')
    fury, storm = m.name == 'fury', m.name == 'thunderbird'
    dark, middle, pale = {
        'roc': ('3c3028', '695541', 'c3ad93'),
        'thunderbird': ('22222a', '424556', 'a4acb5'),
        'harpy': ('3e3029', '665548', '92806c'),
        'fury': ('191619', '33292a', '493c3c')}[m.name]
    neck = m.bone('Spine' if harpy else 'Neck', 0, v(.021, .568))
    if harpy:
        m.loft(neck, middle, [(v(-.016, .43), .101, .129, dark, 0),
               (v(-.024, .547), .116, .147, middle, 0), (v(-.013, .694), .084, .101),
               (v(.02, .845), .127, .155), (v(.013, .919), .093, .142, dark),
               (v(.02, 1.04), .063, .057, SKIN)], 10, FUR)
        m.tube(neck, BLUE, v(-.019, .592), v(-.011, .619), .139, .123, 8, TEAM)
        h = m.bone('Skull', neck, v(.036, 1.01))
        p = v(.049, 1.095)
        if not m.detail:
            first = len(m.xyz)
            features(m, h, p+.028*X, True, False, False, False, False)
            for i in range(first, len(m.xyz)):
                d = m.xyz[i]-p
                m.xyz[i] = p+v(1.14*d[0], 1.22*d[1], 1.17*d[2]/(1+2.7*abs(d[2])))
        m.oval(h, TAR, p+v(-.032, .01), (.085, .094, .084), 10, FUR)
        locks(m, h, p, 6, .307, .125, '302220', '594134')
        if m.detail:
            fine.harpy(m, neck, h, p, fury, dark, middle, pale)
        pelt(m, neck, v(-.016, .624), .119, .148, .298, 12, middle, dark, .084)
        pelt(m, neck, v(-.014, .68), .113, .13, .211, 7, dark, middle, .067)
        for s in SIDES:
            for i in range(4):
                a = p+v(.058-.022*i, .043, .048*s)
                m.vane(h, a, a+v(-.19-.024*i, -.229+.031*i, .059*s), .033,
                       s*Z, TAR, '744931', FUR, .69)
            if fury and not m.detail:
                m.vane(h, p+v(.086, .004, .014*s), p+v(.062, -.037, .048*s), .008, X,
                       OCHRE, RUST, FLESH, .71)
            for i in range(5):
                a = v(.065, .949-.039*i, .124*s)
                quill(m, neck, a, a+v(.079, -.106, -.123*s), .047, X+.38*s*Z, middle, pale, dark, True)
    else:
        m.loft(neck, middle, [(v(-.427, .465), .105, .097, dark, 0),
               (v(-.206, .498), .184, .213, dark, 0), (v(.017, .546), .232, .229, middle, 0),
               (v(.17, .624), .225, .239, middle, blend(0, neck, .45)),
               (v(.21, .805), .176, .171, pale), (v(.227, .918), .116, .145, pale)],
               12, FUR, X+Y, Z)
        for i in range(14):
            d = v(cos(i*tau/14), 0, sin(i*tau/14))
            m.vane(neck, v(.21, .878)+.116*d, v(.153, .557)+.263*d, .073, d, pale, middle, FUR, .47)
        h = m.bone('Skull', neck, v(.25, .898))
        jaw = m.bone('Jaw', h, v(.384, .885))
        if m.detail:
            fine.raptor(m, neck, h, jaw, storm, dark, middle, pale)
        m.loft(h, pale, [(v(.26, .819), .109, .112), (v(.288, .869), .17, .142),
               (v(.297, .939), .186, .151), (v(.288, 1.005), .168, .14),
               (v(.274, 1.052), .108, .089), (v(.257, 1.067), .041, .033)], 14, FEATHER)
        for row in range(2):
            for i in range(15):
                a = tau*(i+.48*row)/15
                d = v(cos(a), 0, sin(a))
                start = v(.192, .759-.104*row)+.172*d
                m.vane(neck, start, start+v(-.148, -.197-.029*sin(4*a), 0)+.105*d,
                       .071, d, middle, pale if i%3==0 else dark, FEATHER, .49)
        if not m.detail:
            m.loft(h, 'ac8156', [(v(.401, .922), .068, .089), (v(.506, .928), .057, .066),
                   (v(.568,.922), .045,.058), (v(.602,.887), .041,.041,'866338'),
                   (v(.616,.84), .027,.029,'594838'), (v(.602,.795), .005,.003,BOOT)],
                   10, LEATHER, X-.65*Y, Z)
            m.loft(jaw,'895936',[(v(.412,.849),.071,.041),(v(.493,.824),.053,.019),
                   (v(.577,.819),.009,.006,'6c4a31')],8,LEATHER,X,Z)
        for s in SIDES:
            if not m.detail:
                m.oval(h, COAL, v(.412, .974, .112*s), (.043, .032, .032), 8)
            m.oval(h, '584636', v(.537,.952,.039*s),(.023,.011,.014),5)
            if not m.detail:
                m.oval(h, PALE if storm else GOLD, v(.437, .969, .138*s), (.017, .014, .012), 7, LIGHT)
            m.tube(h, middle, v(.466, .991, .097*s), v(.296, 1.019, .137*s), .017, .032, 6, FUR)
            for i in range(8):
                m.vane(h, v(.368, 1.035-i*.016, .078*s), v(-.08, (1.29 if storm else 1.103)-.054*i,
                       (.097+i*.017)*s), .054, s*Z, pale, PALE if storm else middle, FEATHER, .43)
            for i in range(9):
                a = v(.373-.026*i, 1.021+.019*sin(i*.431), .071*s)
                m.vane(h, a, a+v(-.212, .106-.022*i, .062*s), .041, Y+s*Z,
                       pale, IVORY if storm else '947352', FEATHER, .71)
        train = m.bone('Train', 0, v(-.323, .483))
        for i in range(-5, 6):
            quill(m,train, v(-.251,.516,.02*i),v(-1.04+.007*i*i,.066+.009*i*i,.074*i),
                  .087,Y,middle,dark if i%3 else pale,dark,True)
            quill(m,train,v(-.32,.497,.02*i),v(-.712+.005*i*i,.266,.048*i),
                  .069,Y,pale,middle,dark,True)
    pinions(m, neck if harpy else 0, harpy, dark, middle, pale)
    for s in SIDES:
        root = v(0, .512, .098*s)
        ankle = v(-.056+.071*s, .211, .124*s)
        palm = ankle+v(.064, -.157)
        leg = m.bone('Talon', 0, root, s)
        toe = m.bone('Toe', leg, ankle, s)
        if m.detail:
            fine.talons(m, leg, toe, root, ankle, palm, s, middle, harpy, fury)
            continue
        m.loft(leg, middle, [(ankle, .034, .042), (.61*ankle+.39*root+.084*X, .077, .081),
               (root, .112, .091), (root+.057*Y, .071, .062)], 8, FUR)
        m.tube(toe, '715136' if harpy else 'a77e41', ankle+.018*Y, palm, .034, .026)
        m.tube(toe, STEEL if fury else BLUE, ankle, ankle+.066*unit(palm-ankle),
               .054, .051, 7, METAL if fury else TEAM)
        for i in range(-1, 2):
            end = palm+v(.108-.024*abs(i), -.003, .064*i)
            m.tube(toe, '755038' if harpy else 'a77e41', palm, end, .026, .019, 6, LEATHER)
            if harpy:
                m.spike(toe, AXE if fury else SHADOW, end, end+v(.055, -.051), .022)
            else:
                sweep(m, toe, [(end, .026, WOOD), (end+v(.044, .014), .024, TAR),
                      (end+v(.063, -.016), .017, COAL), (end+v(.059, -.047), .003, COAL)], 5, LEATHER)
        m.spike(toe, SHADOW, palm, palm+v(-.083, -.046), .029)


def behemoth(m):
    ancient = m.name == 'ancient-behemoth'
    hide, fur, tuft = ('907363', 'b8a997', '7b6658') if ancient else ('a06a4f', '663b28', '8a522f')
    bare_legs(m, hide, .145, paws=True)
    back = m.bone('Spine', 0, v(-.078, .493))
    m.loft(back, hide, [(v(-.066, .391), .196, .217, hide, 0), (v(-.116, .513), .197, .242, hide, 0),
           (v(-.121, .703), .235, .282), (v(-.125, .842), .296, .379),
           (v(-.127, 1.033), .262, .325, fur), (v(-.098, 1.153), .177, .192, fur),
           (v(-.087, 1.188), .096, .102, tuft)], 14)
    for i in range(-4, 5):
        a = v(-.096, 1.14-.008*i*i, .066*i)
        m.vane(back, a, a+v(-.315+.057*sin(4*i), -.219-.05*cos(i), .02*i), .107,
               Y+.2*i*Z, tuft, fur, FUR, .72)
        if ancient:
            horn(m, back, a, a+v(-.102, .084, .028*i), a+v(-.201, .116, .049*i),
                 .052, '826044', LINEN)
    neck = m.bone('Neck', back, v(.055, .917))
    m.tube(neck, fur, v(-.091, .968), v(.211, .869), .224, .242, 11, FUR)
    h = m.bone('Skull', neck, v(.162, .868))
    jaw = m.bone('Jaw', h, v(.219, .768))
    if m.detail:
        fine.beast(m, back, neck, h, jaw, ancient, hide, fur, tuft)
    m.loft(h, hide, [(v(.235,.715),.116,.143),(v(.261,.813),.184,.216),
           (v(.254,.901),.197,.217),(v(.227,1.016),.186,.211),
           (v(.184,1.089),.123,.131,fur)],11,FUR)
    m.loft(h, '321515', [(v(.39,.591),.084,.092),(v(.369,.685),.137,.138),
           (v(.35,.788),.147,.14),(v(.372,.864),.104,.094)],10,FLESH)
    for side in SIDES:
        sweep(m, jaw, [(v(.274, .812, .126*side), .074, hide),
                     (v(.366, .736, .153*side), .041, '7c4539'),
                     (v(.411, .641, .126*side), .037, '9e6d54'),
                     (v(.454, .618, .071*side), .029, hide)], 8, FLESH)
    for row in range(3):
        for i in range(-9, 10):
            a = i*.171
            root = v(.299-.124*row, .956+.151*cos(a), .196*sin(a))
            tip = root+v(-.291+.058*sin(i*3+row), .074-.143*row-.274*(1-cos(a))+.047*cos(i*2),
                         .117*sin(a)+.036*cos(i*5))
            m.vane(h if not row else neck, root, tip, .066, Y+sin(a)*Z,
                   tuft if i%2 else fur, fur if i%3 else tuft, FUR, .66+.31*sin(3*i))
    m.oval(jaw, hide, v(.346, .597), (.175, .073, .16), 10, FLESH)
    m.oval(jaw, 'a03d33', v(.401, .635), (.112, .042, .098), 9, FLESH)
    m.oval(h, hide, v(.396, .861), (.119, .073, .152), 10, FLESH)
    m.loft(h, '714733', [(v(.47, .878), .054, .077), (v(.465, .903), .068, .083),
           (v(.435, .925), .066, .046), (v(.411, .97), .051, .042)], 10, FLESH)
    for i in range(-4, 5):
        z = i*.026
        x = .492-.032*abs(i/4)**2
        m.spike(h, BONE, v(x, .839, z), v(x+.012, .79-.014*(i % 2), z), .019, CLOTH)
        m.spike(jaw, BONE, v(x, .617, z), v(x+.007, .671, z), .015, CLOTH)
        m.vane(jaw, v(.446, .597, z), v(.328+.044*sin(i*2), .346+.021*abs(i), z*1.54),
               .048, X, tuft, fur, FUR, .67)
        m.vane(h, v(.315, 1.022, z), v(-.087, 1.232-.011*abs(i), z*1.55),
               .083, Y, fur, tuft, FUR, .48)
    for s in SIDES:
        horn(m, h, v(.447, .837, .118*s), v(.506, .781, .135*s),
             v(.475, .657 if ancient else .694, .132*s), .042, BONE, IVORY)
        if not m.detail:
            m.oval(h, TAR, v(.411, .953, .102*s), (.039, .035, .045), 8)
            m.oval(h, 'e8a24b', v(.449, .946, .11*s), (.013, .012, .017), 6, FLESH)
        m.tube(h, hide, v(.458, .965, .038*s), v(.341, 1.017, .161*s), .034, .047, 8, FLESH)
        m.oval(h, COAL, v(.518, .9, .044*s), (.016, .018, .021), 6)
        for i in range(6):
            a = v(.313, 1.025-i*.043, .156*s)
            m.vane(h, a, a+v(-.212, -.122, .131*s), .076, s*Z, tuft, fur, FUR, .29)
        shoulder = v(-.03, .899, .336*s)
        elbow = v(-.052, .561, .474*s)
        palm = v(.329+.073*s, .397-.043*s, .464*s)
        wrist = arm(m, back, s, shoulder, elbow, palm, hide, .143)
        lower = m.joints[wrist][1]
        if m.detail:
            fine.claws(m, back, lower, wrist, shoulder, elbow, palm, s, ancient, hide, fur, tuft)
            continue
        m.oval(back, hide, v(-.023, .829, .214*s), (.209, .181, .17), 10, FLESH)
        for i in range(4):
            a = elbow+.138*s*Z+v(.021, .071-.041*i)
            m.vane(lower, a, palm+.097*s*Z+v(-.026, .061-.029*i), .027,
                   s*Z, '805446', hide, FLESH, .68)
        for i in range(9):
            a = shoulder+v(.12-.037*i, .112, .156*s)
            m.vane(back, a, a+v(-.099, -.211+.058*cos(3*i), .042*s), .052, s*Z, fur, tuft, FUR, .94)
        for i in range(8):
            a = shoulder+v(.136-.043*i, .12, .059*s)
            m.vane(back, a, a+v(-.107, -.214, .196*s), .089, s*Z, tuft,
                   BLUE if i == 6 else fur, TEAM if i == 6 else FUR, .63)
        # Splayed knuckles, then a curved horn that narrows toward its dark tip.
        for i in range(-1, 3):
            base = palm+v(.067,.041-.016*i,.068*(i-.5))
            reach = (.426 if ancient else .372)-.051*abs(i-.5)
            spread = (i-.5)*.032
            sweep(m,wrist,[(base,.061,hide),(base+v(.079,.024,spread),.056,hide),
                  (base+v(.131,.011,1.5*spread),.043,TAR),
                  (base+v(.179,.003,1.8*spread),.046,'d7bc91'),
                  (base+v(.83*reach,-.049,2*spread),.035,BONE),
                  (base+v(reach,-.149,2.1*spread),.021,'775538'),
                  (base+v(.971*reach,-.247,2*spread),.002,SHADOW)],6,CLOTH)


def mammoth(m):
    wool, mane, ash = '38241b', '62422d', '936744'
    barrel(m, wool, [(-.617, .626, .136, .164), (-.524, .612, .261, .271),
           (-.361, .624, .327, .296), (-.064, .664, .374, .338), (.14, .706, .419, .365),
           (.319, .743, .352, .287), (.431, .742, .229, .18)])
    # Long guard hairs below the shorter saddle coat.
    for j in range(3):
        for i in range(-10, 11):
            a = i*.11
            base = v(.268-.248*j, 1.116-.076*j-.241*a*a, .251*a)
            end = base+v(-.354+.063*cos(3*i+j), -.249-.272*a*a+.053*sin(5*i), .151*a)
            m.vane(0, base, end, .057+.016*cos(i*4), Y+a*Z, mane if i%3 else ash,
                   wool, FUR, .91+.39*sin(6*a))
    brush = m.bone('Tail', 0, v(-.539, .754))
    m.tube(brush, wool, v(-.539, .754), v(-.704, .349), .044, .029, 7, FUR)
    for i in range(-2, 3):
        m.vane(brush, v(-.682, .414), v(-.767, .182, .034*i), .044, Z, mane, wool, FUR)
    neck = m.bone('Neck', 0, v(.29, .806))
    h = m.bone('Ram', neck, v(.433, .881))
    m.tube(neck, wool, v(.28, .819), v(.494, .872), .271, .231, 10, FUR)
    m.loft(h, mane, [(v(.551, .559), .116, .152), (v(.539, .708), .231, .244),
           (v(.511, .885), .264, .289), (v(.465, 1.079), .219, .231),
           (v(.442, 1.185), .113, .147, ash)], 12, FUR)
    trunk = m.bone('Trunk', h, v(.671, .779))
    joint = v(.83, .349)
    tip = m.bone('TrunkTip', trunk, joint)
    # Continuous transverse skin folds through the animated bend and curled nostril.
    path = [(v(.651,.837),.132,mane)]
    for i in range(11):
        t=i/11
        point = v(.728+.102*t+.018*sin(3*t),.702-.353*t)
        path.append((point,(.119-.039*t)*(1 if i%2==0 else .927),'5e473a' if i%2 else '745243'))
    path.extend([(joint,.076,'624b3e'),(v(.836,.255),.068,'5c4336'),
                 (v(.874,.197),.063,'614836'),(v(.941,.189),.061,'675044'),
                 (v(1.002,.214),.056,'61463a'),(v(1.044,.261),.052,'6c5045'),
                 (v(1.067,.318),.053,'725340'),(v(1.071,.332),.044,'392821'),
                 (v(1.063,.306),.031,'211b16')])
    start = len(m.xyz)
    if m.detail:
        fine.proboscis(m, h, trunk, tip, path, wool, mane, ash)
    else:
        sweep(m,trunk,path,11,LEATHER)
        for i in range(start,len(m.xyz)):
            ring = (i-start)//11
            if ring >= 9:
                t = min(1.,(ring-9)/5)
                m.bones[i]=(trunk,tip,0,0)
                m.weights[i]=(1.-t,t,0,0)
    for i in range(-6, 7):
        a = v(.418, 1.177-.004*i*i, .031*i)
        m.vane(h, a, v(.788-.003*i*i, .901+.022*(i % 3), .043*i),
               .079, X+Y, ash if i % 2 else mane, wool, FUR, .78)
    for s in SIDES:
        if not m.detail:
            m.oval(h, COAL, v(.689, .873, .197*s), (.049, .041, .043), 7)
            m.oval(h, GOLD, v(.72, .869, .217*s), (.017, .017, .019), 7)
        m.loft(h,wool,[(v(.36,.619,.319*s),.052,.041),(v(.347,.738,.337*s),.124,.043,mane),
               (v(.358,.899,.329*s),.151,.062),(v(.409,1.01,.271*s),.118,.064),
               (v(.444,1.083,.23*s),.059,.028,mane)],9,FUR)
        m.vane(h, v(.435, .972, .319*s), v(.302, .675, .357*s), .032, s*Z, BLUE, BLUE, TEAM)
        for i in range(13):
            a = v(.576-.024*i, 1.001+.031*cos(i*.77), .194*s)
            m.vane(h, a, a+v(-.148, -.296+.093*sin(i*3), .139*s), .049, s*Z, ash if i%5==1 else mane,
                   wool, FUR, .91)
        tusk = m.bone('Tusk', h, v(.629, .689, .17*s), s)
        path = [(v(.588, .724, .148*s), .083, LINEN), (v(.702, .622, .186*s), .076, BONE),
               (v(.741, .499, .227*s), .066, BONE), (v(.812, .397, .288*s), .058, BONE),
               (v(.929, .334, .325*s), .05, BONE), (v(1.039, .332, .348*s), .044, IVORY),
               (v(1.132, .385, .339*s), .038, IVORY),
               (v(1.186, .476, .304*s), .031, IVORY),
               (v(1.217, .57, .246*s), .018, IVORY),
               (v(1.195, .703, .182*s), .003, FANG)]
        if m.detail:
            start = len(m.xyz)
            fine.trail(m,tusk,path,LEATHER,68,8)
            fine.sculpt.wrinkles(m,start,68,True)
        else:
            sweep(m,tusk,path,10,LEATHER)
        for front in (False, True):
            root = v(.209 if front else -.388, .544, .216*s)
            ankle = root+v(.047*s*(1 if front else -1), -.433, .026*s)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
            foot = m.bone('Hoof' if front else 'Hock', leg, ankle, s)
            if m.detail:
                fine.column(m, leg, foot, root, ankle, wool, mane)
                continue
            m.loft(leg, wool, [(ankle-.043*Y, .102, .096), (.5*root+.5*ankle, .131, .117),
                   (root, .164, .15), (root+.113*Y, .116, .111)], 9, FUR)
            m.loft(foot, '514441', [(ankle-.11*Y, .143, .124),
                   (ankle-.038*Y, .137, .111), (ankle+.028*Y, .107, .094)], 10)
            for i in range(-1, 2):
                m.oval(foot, 'a59585', ankle+v(.122-.023*abs(i), -.069, .066*i),
                       (.037, .048, .044), 6)
            pelt(m, leg, ankle+.273*Y, .118, .121, .189, 10, wool, mane, .029)
        for k in range(3):
            for i in range(12):
                a = v(-.492+.075*i, .843+.014*i-.115*k, (.192+.038*k)*s)
                b = a+v(-.096+.051*sin(7*i+k), -.413-.082*sin(4*i+k), (.108+.017*cos(5*i))*s)
                m.vane(0, a, b, .079+.014*sin(3*i), s*Z, mane if i % 4 else ash,
                       wool, FUR, .86+.23*cos(i*4))


def model(name, detail=False):
    scale = {'goblin': .95, 'hobgoblin': 1.11, 'gnoll': 1.37, 'orc': 1.53, 'orc-berserker': 1.68,
             'harpy': 1.29, 'fury': 1.48, 'centaur': 1.86, 'centaur-warchief': 2.03,
             'wolf-rider': 1.47, 'wolf-raider': 1.59, 'ogre': 2.38, 'ogre-mage': 2.51,
             'roc': 2.78, 'thunderbird': 3.04, 'cyclops': 3.31, 'cyclops-king': 3.59,
             'behemoth': 3.71, 'ancient-behemoth': 4.12, 'mammoth': 3.33, 'troll': 2.17}
    m = Skin(name, scale[name], detail)
    if name in ('harpy', 'fury', 'roc', 'thunderbird'):
        bird(m)
    elif name.startswith(('wolf-', 'centaur')):
        mounted(m)
    elif name.endswith('behemoth'):
        behemoth(m)
    elif name == 'mammoth':
        mammoth(m)
    else:
        brute(m)
    if detail:
        stronghold_gear.equip(m)
        m.round_lofts()
        fine.proportions(m)
    return m
