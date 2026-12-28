"""Badlands clans, their mounts and the neutral beasts of the steppe."""
from math import cos, sin, tau

from beasts import barrel, horse_leg, lion_leg, tail
from roster.sylvan_heads import features, sweep
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, FUR, GOLD, IVORY,
                  LIGHT, LINEN, METAL, PALE, SHADOW, SIDES, SKIN, STEEL, TEAM,
                  WOOD, X, Y, Z, Skin, blend, unit, v)


OCHRE, RUST, BONE = '98361f', '6e412b', 'ceb68e'
GOBLIN, GOBLIN_DARK = '928451', '5c482f'
FANG, COAL = 'e3cfaa', '1d1714'
FLESH, LEATHER, FEATHER, ROCK = 10, 7, 11, 14
TAR, CORD, AXE = '382823', 'b69261', '948878'


def locks(m, bone, p, count, length, spread=.14, dark=TAR, high='6d4933'):
    """Tapered, uneven locks growing back from the temples."""
    for i in range(-count, count+1):
        t = i/count
        base = p+v(.015-.08*abs(t), .074-.043*t*t, spread*t*.74)
        tip = p+v(-.29+.077*abs(t), -length*(.83+.18*cos(i*4)), spread*t)
        m.vane(bone, base, tip, .047, -X+Y+t*Z, high if i % 2 else dark,
               dark if i % 3 else BOOT, FUR, 1.24)


def pelt(m, joint, p, rx, rz, length, count, colour, end, outward=.04):
    for i in range(count):
        a = tau*i/count
        d = v(cos(a), 0, sin(a))
        start = p+v(rx*cos(a), 0, rz*sin(a))
        tip = start+outward*d+v(.019*sin(5*a), -length*(.92+.19*cos(i*4)), .016*cos(a))
        m.vane(joint, start, tip, 3.85*max(rx, rz)/count, d, colour if i % 3 else end, end, FUR, .53)


def horn(m, joint, base, bend, tip, radius, colour=BONE, end=IVORY):
    m.loft(joint, colour, [(base, radius, radius), (bend, radius*.64, radius*.64),
                           (tip, .004, .004, end)], 6, CLOTH, tip-base, Z)


def crest(m, joint, point, scale, crown=False):
    rim = point + .086*scale*Y
    m.loft(joint, DARK, [(rim-.022*scale*Y, .156*scale, .153*scale, RUST),
                         (rim+.015*scale*Y, .159*scale, .155*scale, STEEL),
                         (rim+.077*scale*Y, .077*scale, .087*scale)], 9, METAL)
    if crown:
        for i in range(9):
            d = v(cos(i*tau/9), 0, sin(i*tau/9))
            m.spike(joint, RUST if i % 2 else STEEL, rim+d*.124,
                    rim+d*.2+Y*(.17-.05*(i % 2)), .049)
    else:
        m.tube(joint, DARK, rim+scale*.139*X, rim+scale*v(.169, -.102), .027*scale, n=5, finish=METAL)


def snarl(m, parent, centre, scale, hide, goblin=False, cyclops=False, roar=False):
    """A forward-set jaw pivots below the cheek. The tusks go with the jaw."""
    def p(x, y, z=0):
        return centre + v(x, y, z)*scale

    h = m.bone('Skull', parent, p(-.064, -.061))
    jaw = m.bone('Jaw', h, p(.02, -.062))
    m.loft(h, hide, [(p(.042, -.105), .109*scale, .113*scale),
                     (p(.011, -.013), .144*scale, .148*scale),
                     (p(0, .076), .142*scale, .136*scale),
                     (p(-.01, .125), .106*scale, .102*scale),
                     (p(-.01, .149), .061*scale, .059*scale)], 10)
    gape = .045 if roar else 0
    m.oval(jaw, hide, p(.09, -.115-gape), scale*v(.096, .06, .113), 8, FLESH)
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
            m.oval(h, SHADOW, p(.124, .027, s*.078), scale*v(.036, .027, .046), 6)
            m.oval(h, GOLD, p(.151, .021, s*.077), scale*v(.018, .013, .021), 5, FLESH)
            m.vane(h, p(.163, .01, .032*s), p(.054, -.046, .146*s), .032*scale, X+.6*s*Z,
                   hide, GOBLIN_DARK if goblin else RUST, FLESH, .75)
            m.vane(h, p(.154, -.026, .046*s), p(.139, -.081, .092*s), .011*scale,
                   X, RUST, hide, FLESH)
            m.tube(h, hide, p(.16, .036, s*.021), p(.091, .08, s*.141), .028*scale, .04*scale, 6)
            length = .305 if goblin else .187
            m.vane(h, p(0, -.021, .088*s), p(-.095, .147, length*s), .071*scale,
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
        m.loft(leg, colour, [(knee-.018*Y, .65*width, .68*width),
                             (.56*knee+.44*hip, width, width),
                             (hip, 1.13*width, width), (hip+.056*Y, .68*width, .72*width)], 8)
        m.loft(shin, BOOT if boot else colour, [(ankle, .58*width, .6*width),
               (.52*knee+.48*ankle-.026*X, .81*width, .79*width),
               (knee+.033*Y, .69*width, .68*width)], 7)
        if boot:
            m.tube(shin, BELT, knee-.042*Y, knee-.016*Y, .08, .077)
        if m.name in ('goblin', 'hobgoblin', 'orc', 'orc-berserker', 'ogre', 'ogre-mage'):
            for i in range(3 if width > .11 else 2):
                k = .08+.21*i
                base = (1-k)*ankle+k*knee
                m.tube(shin, CORD if not i else '735543', base, base+v(.004, .024),
                       width*(.66+i*.115), n=7, finish=LEATHER)
        if width > .11:
            m.oval(leg, colour, knee+.028*X, (.082, .123, .084), 9, FLESH)
            m.oval(leg, colour, .5*(hip+knee)+.046*X, (.096, .142, .093), 10, FLESH)
        m.loft(foot, BOOT if boot else colour, [(ankle+v(.045, -.07), .115, .82*width),
               (ankle+v(.046, -.039), .119, .84*width), (ankle, .057, .65*width)], 8)
        if not boot:
            for i in range(-1, 2):
                toe = ankle+v(.144-.014*abs(i), -.039, width*.49*i)
                m.oval(foot, colour, toe, (.048, .038, .034), 5)
                if paws:
                    m.spike(foot, BONE, toe, toe+v(.083, -.028), .027, CLOTH)


def kilt(m, radius):
    m.loft(0, BELT, [(v(-.034, .382), .175, radius+.042, BOOT),
                     (v(-.035, .551), .147, radius)], 12, folds=.14)
    m.loft(0, WOOD, [(v(-.016, .513), .158, radius+.012), (v(-.016, .565), .156, radius+.008,
                     LINEN)], 10)
    m.vane(0, v(.124, .563), v(.193, .267), .09, X, CORD, BOOT, LEATHER, .57)
    pelt(m, 0, v(-.021, .533), .146, radius, .243, 11 if m.name == 'gnoll' else 17,
         '987055' if m.name != 'cyclops-king' else '685247', '573929')
    for i in (-1, 0, 1):
        m.vane(0, v(.126, .505, i*.052), v(.198, .189+.051*abs(i), .056*i), .037, X,
               'be935f', OCHRE if 'orc' in m.name else '77513b', LEATHER, .78)
    m.oval(0, AXE, v(.151, .548), (.024, .041, .05), 6, METAL)
    for s in SIDES:
        m.vane(0, v(-.012, .536, radius*s), v(-.097, .31, (radius+.069)*s),
               .041, s*Z, BLUE, BLUE, TEAM, .45)


def arm(m, parent, s, shoulder, elbow, hand, colour, width, action='UpperArm', bracer=False, shared=None):
    upper = shared if shared is not None else m.bone(action, parent, shoulder, s)
    lower = m.bone('Elbow' if action == 'UpperArm' else 'Forearm', upper, elbow, s)
    wrist = m.bone('Grip', lower, hand, s)
    m.oval(upper, colour, shoulder, v(1.26, 1.22, 1.19)*width)
    m.loft(upper, colour, [(shoulder, width*1.07, width*1.1),
           (.47*shoulder+.53*elbow+.14*width*X, width*1.16, width),
           (elbow, width*.8, width*.82, colour, blend(upper, lower, .36))],
           8, FLESH, elbow-shoulder, X)
    m.oval(lower, colour, elbow, v(.98, 1, .95)*width, 6)
    m.loft(lower, colour, [(elbow, width*.87, width*.85),
           (.68*elbow+.32*hand, width*1.04, width*1.02), (hand, width*.68, width*.66)],
           7, FLESH, hand-elbow, Z)
    if width > .092 and 'behemoth' not in m.name:
        m.oval(upper, colour, .43*shoulder+.57*elbow+.047*X, width*v(.84, 1.34, .83), 10, FLESH)
        m.oval(upper, colour, shoulder+.036*Y, width*v(1.34, 1.27, 1.29), 11, FLESH)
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
    m.oval(wrist, colour, hand, width*v(.94, 1.13, .86), 7, FLESH)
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
                 'cleaver': v(.96, -.31), 'tree': v(-1, .2) if m.name == 'ogre' else v(.51, .84)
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
    elif kind in ('club', 'flail'):
        if kind == 'flail':
            joint = m.bone('Censer', joint, head, s)
            for i in range(6):
                end = head+v(.009, -.064)
                m.tube(joint, STEEL if i % 2 else DARK, head, end, .018, n=5, finish=METAL)
                head = end
        m.oval(joint, DARK, head, (.106, .14 if kind == 'club' else .116, .093), 8, METAL)
        for i in range(9):
            d = edge*cos(i*tau/9)+Z*sin(i*tau/9)+axis*(.54 if i % 2 else -.46)
            m.spike(joint, STEEL, head+.064*d, head+.163*d, .034)
    elif kind == 'axe':
        # The axe head has a broad flaring bit and a back spike.
        m.loft(joint, DARK, [(head-.077*edge, .053, .041), (head+.052*edge, .066, .028),
               (head+.127*edge, .118, .031, STEEL), (head+.158*edge, .14, .007, PALE)],
               6, METAL, edge, axis)
        m.spike(joint, STEEL, head-.054*edge, head-.157*edge, .042)
        if s == -1:
            m.bone('Grip', joint, head, label='muzzle')
    else:
        long = kind == 'scimitar'
        length = .644 if long else .58 if kind == 'sabre' else .352
        width = .093 if kind == 'cleaver' else .068 if long else .05
        bend = -.029 if kind != 'cleaver' else .014
        m.tube(joint, BRONZE, head-.112*edge, head+.098*edge, .022, n=6, finish=METAL)
        m.loft(joint, STEEL, [(head, width*.48, .023, DARK), (head+length*.31*axis, width, .022),
               (head+length*.77*axis+edge*(bend*.34), width*1.18, .02),
               (head+length*axis+edge*bend, .085 if kind == 'cleaver' else .004, .009, PALE)],
               6, METAL, axis, edge)


def canine(m, parent, p, fur, gnoll):
    head = m.bone('Bite' if not gnoll else 'Skull', parent, p-.092*X)
    jaw = m.bone('Jaw', head, p-.048*Y, label='canine')
    m.oval(head, fur, p, (.151, .153, .133), 9, FUR)
    m.loft(head, fur, [(p, .097, .122), (p+v(.131, -.018), .071, .086),
           (p+v(.235, -.048), .046, .063, BOOT if gnoll else LINEN)], 8, FUR, X, Y)
    m.oval(head, COAL, p+v(.238, -.037), (.036, .038, .064))
    m.tube(jaw, SHADOW, p-.07*Y, p+v(.207, -.116), .087, .054)
    m.tube(jaw, LINEN, p-.11*Y, p+v(.211, -.148), .061, .041)
    for s in SIDES:
        m.spike(head, fur, p+v(-.049, .072, .077*s), p+v(-.101, .255, .137*s), .077, FUR)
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
        for i in range(5):
            a = p+v(-.02, .113-.044*i, .093*s)
            m.vane(head, a, a+v(-.214, -.128, .087*s), .067, s*Z, fur, BOOT if gnoll else DARK, FUR)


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
    cloth = BELT if gob or gnoll else hide
    m.loft(spine, cloth, [(v(-.023, .502), .142, w, cloth, 0),
           (v(-.009, .645), .195 if big and not cyclops else .129, w*.81),
           (v(-.023, .841), .8*w, 1.16*w), (v(-.021, .938), .67*w, w),
           (v(.044, 1.024), .101, .111)], 12)
    p = v(.166 if troll or gnoll else .127 if gob else .085, 1.044 if gob or gnoll or troll else 1.081)
    if gnoll:
        canine(m, spine, p, hide, True)
    else:
        h = snarl(m, spine, p, .843 if gob else .758 if big else .661, hide, gob, cyclops, rage)
        if king or name == 'hobgoblin':
            crest(m, h, p, .875 if gob else .806, king)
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
                horn(m, h, p+.092*s*Z, p+v(-.073, .095, .232*s),
                     p+v(-.224, .278, .21*s), .058, BONE if mage else '52603a')
    if not gob and not gnoll:
        for s in SIDES:
            m.oval(spine, hide, v(.415*w, .846, .465*w*s), (.42*w, .122, .65*w), 9, FLESH)
            if big:
                m.loft(spine, hide, [(v(.107, .74, .11*s), .052, .09),
                       (v(.111, .792, .123*s), .111, .136),
                       (v(.091, .879, .139*s), .104, .131),
                       (v(.062, .928, .178*s), .067, .085)], 12, FLESH)
                for j in range(3):
                    a = v(.106+.043*(not cyclops), .731-j*.056, .056*s)
                    m.oval(spine, hide, a, (.049, .061, .071), 8, FLESH)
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
    if name == 'orc' or gob or gnoll:
        for s in SIDES:
            m.tube(spine, BOOT, v(.61*w, .955, .86*w*s), v(.172, .612, -.081*s), .028, n=5, finish=LEATHER)
            m.oval(spine, BRONZE, v(.179, .785, .021*s), (.023, .039, .033), 5, METAL)
    if name == 'orc' or gob:
        for i in range(3 if name != 'hobgoblin' else 2):
            a = v(.004, .904-.034*i, w+.023*i)
            m.loft(spine, BELT, [(a-.021*Y, .122, .125), (a, .127, .131, CORD),
                                (a+.056*Y, .074, .089)], 7, LEATHER)
    if rage or mage:
        for i in range(-4, 5):
            a = v(w*.92-.004*i*i, .847+.006*i*i, i*.047)
            m.spike(spine, IVORY, a, a+v(.036, -.072+.012*abs(i)), .017, CLOTH)
    if troll or gnoll:
        for i in range(10):
            a = v(-.13+.012*i, .749+.034*i, .044*(-1)**i)
            m.vane(spine, a, a+v(-.207, .093), .074, Z, hide, COAL if gnoll else '98a047', FUR)
    gear = {'goblin':'spear', 'hobgoblin':'club', 'orc':'cleaver', 'orc-berserker':'axe',
            'ogre':'tree', 'ogre-mage':'staff', 'gnoll':'flail', 'troll':'tree'}
    lift = m.bone('Throw', spine, v(0, 1.073 if king else .886)) if cyclops else None
    if cyclops:
        rock = v(.242 if king else .135, 1.569 if king else 1.19, .0 if king else -.41)
        # A single weathered slab with broken, asymmetrical edges.
        rx, ry, rz = (.267, .263, .347) if king else (.209, .215, .199)
        start = len(m.xyz)
        m.loft(lift, '887969', [(rock+v(-.026, -.91*ry), .58*rx, .46*rz, '574e48'),
               (rock+v(.021, -.51*ry), .98*rx, .83*rz, '746960'),
               (rock+.016*Y, 1.04*rx, rz),
               (rock+v(-.023, .67*ry), .84*rx, .88*rz, '9d9182'),
               (rock+v(.034, .97*ry), .67*rx, .43*rz, 'b6ac98')], 17, ROCK, folds=.048)
        for i in range(start, len(m.xyz)):
            m.xyz[i] += v(.014*sin(3*i), .019*cos(7*i), .012*cos(i*2))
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
        if armed:
            weapon(m, wrist, s, hand, gear[name])
        if gnoll:
            for i in range(3):
                m.oval(wrist, BOOT, hand+v(-.014*i, .049, .054*s), (.018, .021, .021), 5)
                m.spike(wrist, SHADOW, hand+v(.057, .041*(i-1)), hand+v(.123, .037*(i-2)), .017)


def mounted(m):
    wolf = m.name.startswith('wolf')
    chief = m.name == 'centaur-warchief'
    raider = m.name == 'wolf-raider'
    coat = ('756659' if raider else 'a89785') if wolf else ('9c5e3c' if chief else 'b17650')
    barrel(m, coat, [(-.451, .537, .076, .097), (-.376, .509, .191, .162),
          (-.161, .488, .162, .162), (.021, .468, .188, .178),
          (.198, .493, .195, .191), (.282, .499, .149, .151), (.349, .501, .108, .096)])
    if wolf:
        brush = m.bone('Tail', 0, v(-.38, .534))
        for i in range(-3, 4):
            m.vane(brush, v(-.35, .555), v(-.806+.016*i, .255+.042*i, .023*i),
                   .088, Z, coat, LINEN, FUR, .62)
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
            for i in range(11):
                a = v(.377-.026*i, .683-.014*i, .116*s)
                m.vane(neck, a, a+v(-.089, -.177+.034*cos(i), .084*s), .044,
                       s*Z, coat, '665445' if raider else 'cebc9c', FUR, .41)
            if raider:
                for i in range(3):
                    a = v(.398-.073*i, .776-.037*i, .114*s)
                    m.vane(neck, a, a+v(-.132, -.261, .098*s), .107, s*Z, STEEL, DARK, METAL, .34)
                    m.spike(neck, STEEL, a, a+v(-.078, .093, .074*s), .036)
    else:
        tail(m, BOOT, True)
        for s in SIDES:
            for front in (False, True):
                horse_leg(m, coat, s, front, False)
    x = -.072 if wolf else .209
    rider = m.bone('Rider', 0, v(x, .605))
    hide = GOBLIN if wolf else SKIN
    m.loft(rider, BELT if wolf else hide, [(v(x, .582), .124, .136, BOOT, 0),
           (v(x, .727), .111, .126), (v(x+.016, .916), .125, .171),
           (v(x+.019, .984), .078, .121), (v(x+.039, 1.041), .069, .067)], 10)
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
        head = m.bone('Skull', rider, p-.071*Y)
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
            m.oval(rider, SKIN, v(x+.095, .899, .079*s), (.079, .097, .097), 10, FLESH)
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
            for i in range(-3, 4):
                m.vane(cape, v(x, .977, .041*i), v(-.477+.021*abs(i), .7, .093*i),
                       .102, Y, '972c21', '5a1617', bend=.46)
                if i % 2:
                    m.vane(cape, v(x, .996, .041*i), v(-.468+.021*abs(i), .723, .093*i),
                           .013, Y, 'e0b461', '995537', METAL, .46)
            for s in SIDES:
                a = v(x, .94, .156*s)
                m.oval(cape, 'a73724', a, (.138, .093, .088), 9, LEATHER)
                m.oval(cape, BRONZE, a+.124*X, (.018, .034, .034), 8, METAL)
                m.vane(cape, a+.065*Y, v(-.485, .725, .341*s), .061, Y+s*Z, 'b43929', RUST, LEATHER, .73)
    if wolf:
        locks(m, head, p, 6, .141, .088)
        pelt(m, rider, v(x, .987), .104, .159, .215, 15, '745539', TAR, .067)
        for s in SIDES:
            for i in range(3):
                a = v(x, .912-i*.039, (.149+i*.021)*s)
                m.loft(rider, '5a3b28', [(a-.034*Y, .097, .071), (a, .114, .081, CORD),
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
    m.tube(draw, SKIN, root+.146*Z, elbow, .079, .057, 8)
    m.tube(draw, SKIN, elbow, string, .064, .041, 8, tip=nock)
    m.oval(nock, SKIN, string, (.048, .069, .053))
    for s in SIDES:
        bend = grip+.162*s*up-.023*d
        end = grip+.314*s*up-.156*d
        tip = end+.072*s*up+.047*d
        m.tube(bow, WOOD, grip, bend, .024, .027)
        m.tube(bow, BOOT, bend, end, .027, .018)
        m.tube(bow, BONE, end, tip, .022, .013)
        m.tube(bow, LINEN, tip, string, .006, n=4, tip=nock)
    rim = v(-.316, .615, .22)
    m.tube(0, BELT, v(.016, .416, .2), rim, .059, .076, 8)
    m.tube(0, CORD, rim+v(.032, -.019), rim, .084, .085, 12, LEATHER)
    for i in range(5):
        a = rim+v(.016*i, -.018, .022*(i-2))
        b = a+v(-.162+.008*i, .1+.023*i)
        m.tube(0, WOOD, a, b, .008, n=4)
        m.vane(0, b+.081*X, b-.032*X, .021, Z, OCHRE, BONE)


def pinions(m, parent, folded, dark, middle, pale):
    """Vulture wrists frame the head. Eagle primaries fan outward over the tail."""
    storm = m.name == 'thunderbird'
    for s in SIDES:
        if folded:
            root, elbow, wrist = v(0, .901, .114*s), v(-.186, .888, .202*s), v(.018, 1.117, .254*s)
            tip, heel, flank = v(-.137, .209, .433*s), v(-.438, .338, .277*s), v(-.194, .509, .212*s)
            face, width = v(.471, .02, s), .072
        else:
            root, elbow, wrist = v(.095, .65, .134*s), v(-.037, .948, .331*s), v(.073, 1.195, .488*s)
            tip, heel, flank = v(-.286, 1.854, .944*s), v(-.699, .757, .948*s), v(-.489, .392, .267*s)
            face, width = v(.66, .29, -.311*s), .116
        wing = m.bone('Wing', parent, root, s)
        if folded:
            wing = m.bone('Unfurl', wing, root, s)
        fore = m.bone('Forewing', wing, elbow, s)
        fan = m.bone('Fan', fore, wrist, s)
        feathers = [m.bone('Primary', fan, wrist, i, 'left' if s < 0 else 'right') for i in (-1, 0, 1)]
        m.tube(wing, middle, root, elbow, .099, .084, 8, FUR, blend(wing, fore, .41))
        m.tube(fore, middle, elbow, wrist, .092, .066, 8, FUR, blend(fore, fan, .48))
        for i in range(9):
            t = i/8
            start = elbow+(wrist-elbow)*(.56+.44*t)
            end = heel+(tip-heel)*t+v(-.072, -.043 if folded else .063, (.095 if folded else .294)*s)*(4*t*(1-t))
            m.vane(feathers[i//3], start, end, width, face,
                   middle if i % 2 else dark, pale if folded and i % 3 == 2 else dark, FEATHER, .41)
            if not folded:
                m.vane(feathers[i//3], start+.022*face, .156*start+.844*end+.022*face,
                       .007, face, middle, '8bb5c7' if storm else pale, FEATHER, .58)
                # The wing coverts overlap the roots of the long flight feathers.
                for side in (-1, 1):
                    end_of_row = .39*start+.61*end+.04*side*face
                    m.vane(feathers[i//3], start+.029*side*face, end_of_row, .084,
                           side*face, middle, dark if i%2 else middle, FEATHER, .41)
                    m.vane(feathers[i//3], start+.044*side*face, .5*(start+end_of_row)+.065*side*face,
                           .074, side*face, pale if i%4==0 else middle, middle, FEATHER, .48)
        for i in range(8):
            t = i/7
            bone = blend(wing, fore, t)
            a = root+(elbow-root)*t+(wrist-elbow)*t*t
            b = flank+(heel-flank)*t-.088*Y*(4*t*(1-t))
            m.vane(bone, a, b, width, face, middle, dark if i % 2 else pale, FUR, .29)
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
        'roc': ('403025', '74543a', 'c5a27e'),
        'thunderbird': ('252126', '47454c', 'acaba5'),
        'harpy': ('49372b', '816b58', 'b19b7c'),
        'fury': ('1d1816', '3b302b', '5c504b')}[m.name]
    neck = m.bone('Spine' if harpy else 'Neck', 0, v(.021, .568))
    if harpy:
        m.loft(neck, BELT, [(v(-.016, .43), .101, .129, dark, 0),
               (v(-.024, .547), .116, .147, middle, 0), (v(-.013, .694), .084, .101),
               (v(.02, .845), .127, .155), (v(.013, .919), .093, .142, dark),
               (v(.02, 1.04), .063, .057, SKIN)], 10)
        m.tube(neck, BLUE, v(-.019, .585), v(-.011, .644), .143, .119, 8, TEAM)
        h = m.bone('Skull', neck, v(.036, 1.01))
        p = v(.049, 1.095)
        first = len(m.xyz)
        features(m, h, p+.028*X, True, False, False, False, False)
        for i in range(first, len(m.xyz)):
            d = m.xyz[i]-p
            m.xyz[i] = p+v(1.14*d[0], 1.22*d[1], 1.17*d[2]/(1+2.7*abs(d[2])))
        m.oval(h, TAR, p+v(-.032, .01), (.085, .094, .084), 10, FUR)
        locks(m, h, p, 5, .24, .14, TAR, '594134')
        pelt(m, neck, v(-.016, .624), .119, .148, .294, 14, middle, dark, .084)
        pelt(m, neck, v(-.014, .68), .113, .13, .224, 8, dark, middle, .067)
        for s in SIDES:
            for i in range(4):
                a = p+v(.045-.022*i, .039, .061*s)
                m.vane(h, a, a+v(-.16-.024*i, -.229+.031*i, .059*s), .024,
                       s*Z, TAR, '744931', FUR, .69)
            if fury:
                m.vane(h, p+v(.086, .004, .014*s), p+v(.062, -.037, .048*s), .008, X,
                       OCHRE, RUST, FLESH, .71)
            for i in range(5):
                a = v(.042, .939-.036*i, .124*s)
                m.vane(neck, a, a+v(.076, -.121, -.117*s), .048, X+.38*s*Z, middle, dark, FEATHER, .37)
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
        m.loft(h, 'a78554', [(v(.401, .922), .068, .089), (v(.514, .921), .048, .068),
               (v(.585, .884), .045, .048), (v(.604, .794), .009, .008, BOOT)],
               10, LEATHER, X-.65*Y, Z)
        m.tube(jaw, BRONZE, v(.412, .856), v(.562, .806), .064, .023, 7)
        for s in SIDES:
            m.oval(h, COAL, v(.412, .974, .112*s), (.043, .033, .031), 8)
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
            m.vane(train, v(-.251, .516, .02*i), v(-.94+.006*i*i, .158+.009*i*i, .067*i),
                   .082, Y, middle, dark if i % 3 else pale, FEATHER, .42)
            m.vane(train, v(-.32, .497, .02*i), v(-.712+.005*i*i, .311, .048*i),
                   .067, Y, pale, middle, FEATHER, .55)
    pinions(m, neck if harpy else 0, harpy, dark, middle, pale)
    for s in SIDES:
        root = v(0, .512, .098*s)
        ankle = v(-.056+.071*s, .211, .124*s)
        palm = ankle+v(.064, -.157)
        leg = m.bone('Talon', 0, root, s)
        toe = m.bone('Toe', leg, ankle, s)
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
    hide, fur, tuft = ('987665', 'beb4a5', '897766') if ancient else ('a2755b', '6b3b22', '934f2e')
    bare_legs(m, hide, .145, paws=True)
    back = m.bone('Spine', 0, v(-.078, .493))
    m.loft(back, hide, [(v(-.066, .391), .196, .217, hide, 0), (v(-.116, .513), .197, .242, hide, 0),
           (v(-.121, .703), .235, .282), (v(-.125, .842), .296, .379),
           (v(-.127, 1.033), .262, .325, fur), (v(-.098, 1.153), .177, .192, fur),
           (v(-.087, 1.188), .096, .102, tuft)], 14)
    for i in range(-4, 5):
        a = v(-.096, 1.14-.008*i*i, .066*i)
        m.vane(back, a, a+v(-.392, -.209, .044*i), .122, Y, tuft, fur, FUR, .41)
        if ancient:
            horn(m, back, a, a+v(-.102, .084, .028*i), a+v(-.201, .116, .049*i),
                 .052, '826044', LINEN)
    neck = m.bone('Neck', back, v(.055, .917))
    m.tube(neck, fur, v(-.091, .968), v(.211, .869), .224, .242, 11, FUR)
    h = m.bone('Skull', neck, v(.162, .868))
    jaw = m.bone('Jaw', h, v(.219, .768))
    m.oval(h, hide, v(.237, .912), (.224, .245, .232), 12, FUR)
    m.oval(h, '2e1818', v(.379, .728), (.134, .201, .139), 12, FLESH)
    for side in SIDES:
        sweep(m, jaw, [(v(.274, .812, .126*side), .074, hide),
                     (v(.366, .736, .153*side), .041, '7c4539'),
                     (v(.411, .641, .126*side), .037, '9e6d54'),
                     (v(.454, .618, .071*side), .029, hide)], 8, FLESH)
    for row in range(3):
        for i in range(-9, 10):
            a = i*.171
            root = v(.299-.124*row, .956+.151*cos(a), .196*sin(a))
            tip = root+v(-.232+.03*sin(i*3), .099-.198*row/2-.157*(1-cos(a)), .141*sin(a))
            m.vane(h if not row else neck, root, tip, .054, Y+sin(a)*Z,
                   tuft if i%2 else fur, fur if i%3 else tuft, FUR, .93)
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
        m.vane(jaw, v(.446, .597, z), v(.323, .341+.033*abs(i), z*1.52),
               .064, X, tuft, fur, FUR, .66)
        m.vane(h, v(.315, 1.022, z), v(-.087, 1.232-.011*abs(i), z*1.55),
               .083, Y, fur, tuft, FUR, .48)
    for s in SIDES:
        horn(m, h, v(.447, .837, .118*s), v(.506, .781, .135*s),
             v(.475, .657 if ancient else .694, .132*s), .042, BONE, IVORY)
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
        for i in range(-1, 3):
            base = palm+v(.081, .046-.019*i, .068*(i-.5))
            length = (.461 if ancient else .385)-.051*abs(i-.5)
            m.loft(wrist, 'b68c65', [(base, .052, .057, '9c7251'), (base+v(.118, .017), .048, .059),
                   (base+v(.72*length, -.033), .032, .036, CORD),
                   (base+v(length, -.142), .024, .031, WOOD),
                   (base+v(.97*length, -.277), .003, .005, SHADOW)], 8, CLOTH, X-.65*Y, Z)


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
            end = base+v(-.388+.038*cos(3*i), -.274-.181*a*a, .163*a)
            m.vane(0, base, end, .061, Y+a*Z, mane if i%2 else ash, wool, FUR, .99)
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
    m.loft(trunk, '6c5045', [(v(.651, .837), .132, .134, mane, h),
           (v(.735, .697), .117, .109), (v(.806, .486), .093, .089),
           (joint, .076, .073, '6c5045', blend(trunk, tip, .47)),
           (v(.83, .25), .068, .064, '6c5045', tip), (v(.887, .184), .059, .062, '6c5045', tip)],
           10, FUR, .22*X-Y, Z)
    m.tube(tip, '6c5045', v(.861, .202), v(1.007, .223), .067, .055, 9)
    m.tube(tip, '74584a', v(.979, .205), v(1.068, .337), .063, .051, 9)
    m.tube(tip, TAR, v(1.067, .335), v(1.072, .342), .036, .034, 9, LEATHER)
    for i in range(5):
        a = v(.741+.019*i, .666-.061*i)
        m.tube(trunk, '594035', a, a+v(.007, -.019), .118-.008*i, n=10)
    for i in range(-6, 7):
        a = v(.418, 1.177-.004*i*i, .031*i)
        m.vane(h, a, v(.788-.003*i*i, .901+.022*(i % 3), .043*i),
               .079, X+Y, ash if i % 2 else mane, wool, FUR, .78)
    for s in SIDES:
        m.oval(h, COAL, v(.689, .873, .197*s), (.049, .041, .043), 7)
        m.oval(h, GOLD, v(.72, .869, .217*s), (.017, .017, .019), 7)
        m.oval(h, wool, v(.392, .862, .255*s), (.204, .296, .102), 10, FUR)
        m.vane(h, v(.435, .972, .319*s), v(.302, .675, .357*s), .032, s*Z, BLUE, BLUE, TEAM)
        for i in range(13):
            a = v(.576-.024*i, 1.001+.031*cos(i*.77), .194*s)
            m.vane(h, a, a+v(-.148, -.296+.093*sin(i*3), .139*s), .049, s*Z, ash if i%5==1 else mane,
                   wool, FUR, .91)
        tusk = m.bone('Tusk', h, v(.629, .689, .17*s), s)
        sweep(m, tusk, [(v(.588, .724, .148*s), .083, LINEN), (v(.702, .622, .186*s), .076, BONE),
               (v(.741, .499, .227*s), .066, BONE), (v(.812, .397, .288*s), .058, BONE),
               (v(.929, .334, .325*s), .05, BONE), (v(1.039, .332, .348*s), .044, IVORY),
               (v(1.132, .385, .339*s), .038, IVORY),
               (v(1.186, .476, .304*s), .031, IVORY),
               (v(1.217, .57, .246*s), .018, IVORY),
               (v(1.195, .703, .182*s), .003, FANG)], 10, LEATHER)
        for front in (False, True):
            root = v(.209 if front else -.388, .544, .216*s)
            ankle = root+v(.047*s*(1 if front else -1), -.433, .026*s)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
            foot = m.bone('Hoof' if front else 'Hock', leg, ankle, s)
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
                b = a+v(-.119+.025*(i % 3), -.446-.049*((i+k) % 3), .139*s)
                m.vane(0, a, b, .077, s*Z, mane if i % 4 else ash, wool, FUR, .91)


def model(name):
    scale = {'goblin': .95, 'hobgoblin': 1.11, 'gnoll': 1.37, 'orc': 1.53, 'orc-berserker': 1.68,
             'harpy': 1.29, 'fury': 1.48, 'centaur': 1.86, 'centaur-warchief': 2.03,
             'wolf-rider': 1.47, 'wolf-raider': 1.59, 'ogre': 2.38, 'ogre-mage': 2.51,
             'roc': 2.78, 'thunderbird': 3.04, 'cyclops': 3.31, 'cyclops-king': 3.59,
             'behemoth': 3.71, 'ancient-behemoth': 4.12, 'mammoth': 3.33, 'troll': 2.17}
    m = Skin(name, scale[name])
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
    return m
