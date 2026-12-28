"""Badlands clans, their mounts and the neutral beasts of the steppe."""
from math import cos, sin, tau

from beasts import barrel, horse_leg, lion_leg, tail
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, FUR, GOLD, IVORY,
                  LIGHT, LINEN, METAL, PALE, SHADOW, SIDES, SKIN, STEEL, TEAM,
                  WOOD, X, Y, Z, Skin, blend, unit, v)


OCHRE, RUST, BONE = 'c63823', '874327', 'e4c698'
GOBLIN, GOBLIN_DARK = '84a745', '465329'
FANG, COAL = 'fff1cd', '191821'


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
    m.oval(jaw, hide, p(.09, -.115-gape), scale*v(.116, .065, .116), 8)
    m.oval(h, '37171b', p(.121, -.072-gape*.46), scale*v(.079, .032+gape, .111), 8)
    m.oval(h, hide, p(.135, -.035), scale*v(.058, .047, .101))
    if cyclops:
        for x, r, c in ((.134, .081, DARK), (.151, .065, IVORY), (.18, .042, 'e99130'), (.202, .022, COAL)):
            m.oval(h, c, p(x, .037), scale*v(.038, 1.16*r, r), 9)
        m.tube(h, hide, p(.103, .091, -.095), p(.103, .091, .095), .036*scale, n=8)
    else:
        m.spike(h, hide, p(.124, .039), p(.221 if goblin else .188, -.048), .046*scale, CLOTH)
    for s in SIDES:
        if not cyclops:
            m.oval(h, SHADOW, p(.124, .027, s*.078), scale*v(.036, .041, .048), 6)
            m.oval(h, GOLD, p(.145, .025, s*.083), scale*v(.023, .019, .026), 6, LIGHT)
            m.tube(h, hide, p(.16, .036, s*.021), p(.091, .08, s*.141), .028*scale, .04*scale, 6)
            length = .349 if goblin else .196
            m.vane(h, p(0, -.021, .088*s), p(-.095, .147, length*s), .071*scale,
                   X, hide, GOBLIN_DARK if goblin else hide, CLOTH, .41)
            if goblin:
                m.vane(h, p(.033, .002, .119*s), p(-.054, .112, length*.87*s), .036*scale,
                       X, '8e6636', GOBLIN_DARK)
        m.spike(jaw, IVORY, p(.162, -.106-gape, .084*s),
                p(.211, .015 if roar else -.022, .095*s), scale*(.018 if goblin else .028), CLOTH)
        for i in range(3):
            z = s*(.012+i*.024)
            m.spike(h, FANG, p(.185-i*.006, -.049, z),
                    p(.192-i*.006, -.082-i*.006, z), .014*scale, CLOTH, 4)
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
               (.57*knee+.43*ankle-.021*X, .81*width, .79*width),
               (knee+.033*Y, .69*width, .68*width)], 7)
        if boot:
            m.tube(shin, BELT, knee-.042*Y, knee-.016*Y, .08, .077)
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
    m.vane(0, v(.124, .563), v(.193, .267), .103, X, BLUE, BLUE, TEAM, .57)
    m.oval(0, BRONZE, v(.151, .548), (.034, .055, .061), 6, METAL)
    for s in SIDES:
        m.vane(0, v(-.012, .536, radius*s), v(-.097, .31, (radius+.069)*s),
               .107, s*Z, BLUE, BLUE, TEAM, .45)


def arm(m, parent, s, shoulder, elbow, hand, colour, width, action='UpperArm', bracer=False, shared=None):
    upper = shared if shared is not None else m.bone(action, parent, shoulder, s)
    lower = m.bone('Elbow' if action == 'UpperArm' else 'Forearm', upper, elbow, s)
    wrist = m.bone('Grip', lower, hand, s)
    m.oval(upper, colour, shoulder, v(1.33, 1.36, 1.27)*width)
    m.tube(upper, colour, shoulder, elbow, width*1.17, width*.84, 8, tip=blend(upper, lower, .36))
    m.oval(lower, colour, elbow, v(.98, 1, .95)*width, 6)
    m.tube(lower, colour, elbow, hand, width, width*.69, 7)
    if bracer:
        m.tube(lower, DARK, .78*elbow+.22*hand, .18*elbow+.82*hand, 1.06*width, .88*width, 8, METAL)
        m.tube(lower, RUST, .26*elbow+.74*hand, .16*elbow+.84*hand, .98*width, .92*width, 8, METAL)
    m.oval(wrist, colour, hand, width*v(.99, 1.23, .95))
    for i in range(3):
        p = hand + width*v(.64, (i-1)*.52, -.53*s)
        m.tube(wrist, colour, p, p+width*v(.058, -.02, 1.03*s), .31*width, n=5)
    return wrist


def weapon(m, wrist, s, hand, kind):
    joint = m.bone('Pike' if kind in ('spear', 'staff') else 'Sword', wrist, hand, s)
    axis = unit(v(.22 if kind in ('spear', 'staff') else .53, 1))
    edge = v(axis[1], -axis[0])
    length = {'spear': .74, 'staff': .78, 'club': .48, 'tree': .63, 'axe': .37,
              'scimitar': .071, 'sabre': .071, 'cleaver': .088, 'flail': .32}[kind]
    head = hand+length*axis
    butt = hand-axis*(.518 if kind in ('spear', 'staff') else .162)
    thick = kind == 'tree'
    m.tube(joint, BONE if kind == 'staff' else WOOD, butt, head, .042 if thick else .024,
           .102 if thick else .028, 8)
    m.tube(joint, BOOT, hand-.122*axis, hand+.069*axis, .034, n=7)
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
        m.tube(joint, LINEN, head-.138*axis, head-.102*axis, .109, .114, 7)
        m.tube(joint, BELT, head-.204*axis, head+.16*Z-.028*axis, .064, .052)
    elif kind in ('club', 'flail'):
        if kind == 'flail':
            joint = m.bone('Censer', joint, head, s)
            for i in range(6):
                end = head+v(.036, -.023)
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
        length = .55 if long else .412
        width = .093 if kind == 'cleaver' else .068 if long else .05
        bend = -.12 if kind != 'cleaver' else .051
        m.tube(joint, BRONZE, head-.112*edge, head+.098*edge, .022, n=6, finish=METAL)
        m.loft(joint, STEEL, [(head, width*.48, .023, DARK), (head+length*.31*axis, width, .022),
               (head+length*.77*axis+edge*(bend*.34), width*1.18, .02),
               (head+length*axis+edge*bend, .085 if kind == 'cleaver' else .004, .009, PALE)],
               6, METAL, axis, edge)


def canine(m, parent, p, fur, gnoll):
    head = m.bone('Bite' if not gnoll else 'Skull', parent, p-.092*X)
    jaw = m.bone('Jaw', head, p-.048*Y, label='canine')
    m.oval(head, fur, p, (.165, .165, .143), 9, FUR)
    m.loft(head, fur, [(p, .097, .122), (p+v(.131, -.018), .071, .086),
           (p+v(.235, -.048), .046, .063, BOOT if gnoll else LINEN)], 8, FUR, X, Y)
    m.oval(head, COAL, p+v(.238, -.037), (.036, .038, .064))
    m.tube(jaw, SHADOW, p-.07*Y, p+v(.207, -.116), .087, .054)
    m.tube(jaw, LINEN, p-.11*Y, p+v(.211, -.148), .061, .041)
    for s in SIDES:
        m.spike(head, fur, p+v(-.049, .072, .077*s), p+v(-.101, .255, .137*s), .077, FUR)
        m.oval(head, DARK, p+v(.077, .035, .107*s), (.05, .041, .033), 6)
        m.oval(head, GOLD, p+v(.093, .029, .13*s), (.026, .019, .016), 6, LIGHT)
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
    hide = {'troll': '60845f', 'gnoll': 'bf925b', 'cyclops-king': '636376',
            'orc': '7c925e', 'orc-berserker': '738554'}.get(name, GOBLIN if gob else '949198')
    w = .136 if gob else .25 if big else .195
    bare_legs(m, hide, .077 if gob else .119 if big else .099, gob, gnoll or troll)
    kilt(m, w+.012)
    spine = m.bone('Spine', 0, v(0, .54))
    cloth = BELT if gob or gnoll else hide
    m.loft(spine, cloth, [(v(-.023, .502), .142, w, cloth, 0),
           (v(-.009, .645), .195 if big and not cyclops else .129, w*.81),
           (v(-.023, .841), .8*w, 1.16*w), (v(-.021, .938), .67*w, w),
           (v(.044, 1.024), .101, .111)], 12)
    p = v(.127 if gnoll or gob else .089, 1.066 if gob or gnoll else 1.119)
    if gnoll:
        canine(m, spine, p, hide, True)
    else:
        h = snarl(m, spine, p, 1.12 if gob else 1 if big else .88, hide, gob, cyclops, rage)
        if king or name == 'hobgoblin':
            crest(m, h, p, 1.16 if gob else 1, king)
        if troll or mage:
            for s in SIDES:
                horn(m, h, p+.092*s*Z, p+v(-.073, .095, .232*s),
                     p+v(-.224, .278, .21*s), .058, BONE if mage else '52603a')
    if not gob and not gnoll:
        for s in SIDES:
            m.oval(spine, hide, v(.49*w, .839, .48*w*s), (.46*w, .137, .65*w), 9)
            if rage or mage or king or troll:
                for i in range(3):
                    a = v(.88*w, .89, (.5*w+i*.031)*s)
                    m.vane(spine, a, a+v(.018, -.121, -.065*s), .016, X,
                           'b6db73' if troll else OCHRE, RUST, bend=.55)
    if name == 'orc' or gob or gnoll:
        for s in SIDES:
            m.tube(spine, BOOT, v(.47*w, .955, .86*w*s), v(.16, .612, -.081*s), .032)
            m.oval(spine, BRONZE, v(.139, .785, .031*s), (.036, .048, .038), 6, METAL)
    if rage or mage:
        for i in range(-4, 5):
            a = v(w*.92-.004*i*i, .847+.006*i*i, i*.052)
            m.spike(spine, IVORY, a, a+v(.036, -.115+.012*abs(i)), .029, CLOTH)
    if troll or gnoll:
        for i in range(10):
            a = v(-.13+.012*i, .749+.034*i, .044*(-1)**i)
            m.vane(spine, a, a+v(-.207, .093), .074, Z, hide, COAL if gnoll else '98a047', FUR)
    gear = {'goblin':'spear', 'hobgoblin':'club', 'orc':'cleaver', 'orc-berserker':'axe',
            'ogre':'tree', 'ogre-mage':'staff', 'gnoll':'flail', 'troll':'tree'}
    lift = m.bone('Throw', spine, v(0, 1.073 if king else .886)) if cyclops else None
    if cyclops:
        rock = v(.283, 1.569 if king else 1.19, .0 if king else -.371)
        m.oval(lift, '797471', rock, (.238, .294, .346) if king else (.167, .211, .171), 7)
        for i in range(7):
            d = v(cos(i*tau/7), sin(i*tau/7), (-1)**i)
            m.oval(lift, '696263' if i % 2 else '918477', rock+d*(.151 if king else .095),
                   (.12, .134, .127) if king else (.078, .094, .066), 5)
        m.bone('Grip', lift, rock, label='muzzle')
    for s in SIDES:
        shoulder = v(0, .879, w*s)
        armed = (s == -1 or rage) and not cyclops
        raising = cyclops and (king or s == -1)
        elbow = v(.078 if raising else -.028, 1.195 if king else .925 if raising else .631, (w+.122)*s)
        hand = v(.285, 1.45 if king else 1.081, (.313 if king else .363)*s) if raising else v(
            .239 if armed else .145, (.706 if s == -1 else .481) if armed else .423, (w+.109)*s)
        if troll:
            hand += v(.124, -.175)
        wrist = arm(m, spine, s, shoulder, elbow, hand, hide, w*.438,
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
    coat = ('585867' if raider else '8b8b92') if wolf else ('996047' if chief else 'c2996a')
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
        m.vane(0, v(-.101, .692, .09*s), v(-.136, .286, .217*s), .181, s*Z, BLUE, BLUE, TEAM, .41)
        if wolf:
            knee = v(.042, .554, .217*s)
            m.tube(rider, BELT, v(x, .683, .094*s), knee, .08, .069)
            m.tube(rider, BOOT, knee, knee+v(-.047, -.169), .068, .049)
            m.oval(rider, BOOT, knee+v(.014, -.173), (.095, .054, .05))
    p = v(x+.074, 1.089)
    if wolf:
        head = snarl(m, rider, p, .825, hide, True)
        if raider:
            crest(m, head, p, .88)
    else:
        head = m.bone('Skull', rider, p-.071*Y)
        m.oval(head, hide, p, (.095, .141, .092), 9)
        m.spike(head, hide, p+.041*X, p+v(.132, -.025), .043, CLOTH)
        m.oval(head, BOOT, p+v(-.041, .052), (.108, .106, .106), 9, FUR)
        for s in SIDES:
            m.oval(head, COAL, p+v(.081, .016, .048*s), (.016, .014, .022), 6)
            for i in range(4):
                m.vane(head, p+v(.036-.028*i, .059, .076*s), p+v(-.177-.021*i, -.149, .107*s),
                       .041, s*Z, BOOT, SHADOW, FUR)
        m.vane(head, p+v(.081, -.056), p+v(.033, -.249), .073, X, BOOT, SHADOW, FUR)
        if chief:
            m.oval(head, BONE, p+.089*Y, (.142, .112, .123), 9)
            m.spike(head, IVORY, p+v(.098, .103), p+v(.146, -.006), .056, CLOTH)
            cape = m.bone('Mantle', rider, v(x, .937))
            for i in range(-3, 4):
                m.vane(cape, v(x, .977, .041*i), v(-.477+.021*abs(i), .7, .093*i),
                       .102, Y, OCHRE, RUST, bend=.46)
    if chief or raider:
        for s in SIDES:
            horn(m, head, p+v(0, .104, .084*s), p+v(-.033, .155, .207*s),
                 p+v(-.134, .274, .232*s), .046)
    if not wolf and not chief:
        steppe_bow(m, rider, x)
        return
    for s in SIDES:
        shoulder = v(x, .923, .141*s)
        armed = s == (1 if chief else -1)
        hand = v(x+.289, .947 if chief else .859, .254*s) if armed else v(x+.253, .763, .177*s)
        wrist = arm(m, rider, s, shoulder, v(x+.066, .756, .231*s), hand, hide, .057,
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
            tip, heel, flank = v(-.28, .265, .469*s), v(-.594, .544, .308*s), v(-.194, .509, .212*s)
            face, width = v(.281, .02, s), .077
        else:
            root, elbow, wrist = v(.095, .65, .134*s), v(-.037, .823, .388*s), v(.073, .965, .65*s)
            tip, heel, flank = v(-.413, 1.286, 1.194*s), v(-.828, .626, .793*s), v(-.489, .392, .267*s)
            face, width = v(.441, .827, -.319*s), .112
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
            end = heel+(tip-heel)*t+v(-.072, -.043 if folded else .063, .095*s)*(4*t*(1-t))
            m.vane(feathers[i//3], start, end, width, face,
                   middle if i % 2 else dark, pale if i % 3 == 2 else dark, FUR, .41)
            if not folded:
                m.vane(feathers[i//3], start+.022*face, .156*start+.844*end+.022*face,
                       .013, face, pale, '9edbff' if storm else middle, LIGHT if storm else FUR, .58)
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
        'roc': ('50352d', 'ab794b', 'e4c69a'),
        'thunderbird': ('23324f', '476688', 'a1bbd2'),
        'harpy': ('544f58', '8d8986', 'c5bdb1'),
        'fury': ('14111e', '312a3e', '605570')}[m.name]
    neck = m.bone('Spine' if harpy else 'Neck', 0, v(.021, .568))
    if harpy:
        m.loft(neck, BELT, [(v(-.016, .43), .101, .129, dark, 0),
               (v(-.024, .547), .116, .147, middle, 0), (v(-.013, .694), .084, .101),
               (v(.02, .845), .127, .155), (v(.013, .919), .093, .142, dark),
               (v(.02, 1.04), .063, .057, SKIN)], 10)
        m.tube(neck, BLUE, v(-.019, .585), v(-.011, .644), .143, .119, 8, TEAM)
        h = m.bone('Skull', neck, v(.036, 1.01))
        p = v(.049, 1.095)
        m.oval(h, SKIN, p, (.105, .144, .112), 9)
        m.oval(h, SHADOW, p-.052*X+.048*Y, (.123, .134, .128), 9, FUR)
        m.spike(h, SKIN, p+.062*X, p+v(.141, -.022), .038, CLOTH)
        m.oval(h, RUST, p+v(.087, -.051), (.021, .015, .048), 5)
        for s in SIDES:
            m.oval(h, COAL, p+v(.091, .019, .052*s), (.022, .017, .024), 6)
            if fury:
                m.vane(h, p+v(.094, .014, .042*s), p+v(.038, -.079, .097*s), .025,
                       X+s*Z, OCHRE, RUST, bend=.72)
            for i in range(8):
                a = p+v(.059-.019*i, .076, (.049+.008*i)*s)
                b = p+v(-.247-.029*i, .181-.051*i, (.119+.014*(i % 3))*s)
                m.vane(h, a, b, .053, s*Z, SHADOW, RUST if fury else BOOT, FUR, .59)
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
        m.oval(h, middle if storm else pale, v(.287, .937), (.218, .206, .157), 11, FUR)
        m.loft(h, GOLD, [(v(.401, .922), .083, .112), (v(.514, .921), .059, .082),
               (v(.585, .884), .045, .048), (v(.604, .794), .009, .008, BOOT)],
               8, METAL, X-.65*Y, Z)
        m.tube(jaw, BRONZE, v(.412, .856), v(.562, .806), .064, .023, 7)
        for s in SIDES:
            m.oval(h, COAL, v(.412, .974, .112*s), (.051, .059, .043), 8)
            m.oval(h, PALE if storm else GOLD, v(.437, .969, .138*s), (.029, .026, .021), 7, LIGHT)
            m.tube(h, middle, v(.466, .991, .097*s), v(.296, 1.043, .137*s), .026, .047, 6, FUR)
            for i in range(8):
                m.vane(h, v(.368, 1.035-i*.016, .078*s), v(-.08, (1.318 if storm else 1.109)-.061*i,
                       (.097+i*.017)*s), .054, s*Z, middle, PALE if storm else dark, FUR, .73)
        train = m.bone('Train', 0, v(-.323, .483))
        for i in range(-5, 6):
            m.vane(train, v(-.251, .516, .02*i), v(-.884+.007*i*i, .303, .079*i),
                   .102, Y, middle, dark if i % 3 else pale, FUR, .42)
    pinions(m, neck if harpy else 0, harpy, dark, middle, pale)
    for s in SIDES:
        root = v(0, .512, .098*s)
        ankle = v(-.056+.071*s, .211, .124*s)
        palm = ankle+v(.064, -.157)
        leg = m.bone('Talon', 0, root, s)
        toe = m.bone('Toe', leg, ankle, s)
        m.loft(leg, middle, [(ankle, .034, .042), (.61*ankle+.39*root+.084*X, .077, .081),
               (root, .112, .091), (root+.057*Y, .071, .062)], 8, FUR)
        m.tube(toe, BRONZE, ankle+.018*Y, palm, .043, .033)
        m.tube(toe, STEEL if fury else BLUE, ankle, ankle+.066*unit(palm-ankle),
               .054, .051, 7, METAL if fury else TEAM)
        for i in range(-1, 2):
            end = palm+v(.108-.024*abs(i), -.003, .064*i)
            m.tube(toe, GOLD, palm, end, .032, .021, 5)
            m.spike(toe, STEEL if fury else SHADOW, end, end+v(.055, -.051), .028)
        m.spike(toe, SHADOW, palm, palm+v(-.083, -.046), .029)


def behemoth(m):
    ancient = m.name == 'ancient-behemoth'
    hide, fur, tuft = ('aaa5a2', 'd8d5ca', PALE) if ancient else ('a77a4e', '69402d', 'be894e')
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
            horn(m, back, a, a+v(-.137, .133, .028*i), a+v(-.252, .196, .049*i),
                 .078, LINEN, IVORY)
    neck = m.bone('Neck', back, v(.055, .917))
    m.tube(neck, fur, v(-.091, .968), v(.211, .869), .224, .242, 11, FUR)
    h = m.bone('Skull', neck, v(.162, .868))
    jaw = m.bone('Jaw', h, v(.204, .791))
    m.oval(h, hide, v(.237, .912), (.224, .245, .232), 12, FUR)
    m.oval(h, '392024', v(.361, .775), (.157, .163, .189), 10)
    m.oval(jaw, hide, v(.342, .686), (.196, .081, .193), 9)
    m.oval(jaw, 'a03d33', v(.381, .731), (.135, .044, .115), 8)
    m.oval(h, hide, v(.407, .865), (.127, .086, .186), 10)
    m.oval(h, BOOT, v(.48, .917), (.085, .063, .095), 8)
    for i in range(-4, 5):
        z = i*.031
        x = .516-.043*abs(i/4)**2
        m.spike(h, IVORY, v(x, .839, z), v(x+.012, .79-.014*(i % 2), z), .019, CLOTH)
        m.spike(jaw, BONE, v(x, .704, z), v(x+.007, .748, z), .015, CLOTH)
        m.vane(jaw, v(.446, .694, z), v(.323, .442+.026*abs(i), z*1.52),
               .064, X, tuft, fur, FUR, .66)
        m.vane(h, v(.315, 1.022, z), v(-.087, 1.232-.011*abs(i), z*1.55),
               .083, Y, fur, tuft, FUR, .48)
    for s in SIDES:
        horn(m, h, v(.449, .837, .146*s), v(.508, .763, .166*s),
             v(.491, .629 if ancient else .688, .169*s), .042, BONE, IVORY)
        m.oval(h, COAL, v(.415, .942, .138*s), (.05, .063, .072), 8)
        m.oval(h, 'fc341a', v(.456, .939, .151*s), (.026, .028, .031), 7, LIGHT)
        m.tube(h, hide, v(.464, .96, .059*s), v(.329, 1.048, .202*s), .048, .068, 7)
        m.oval(h, COAL, v(.551, .91, .044*s), (.022, .027, .024), 6)
        for i in range(6):
            a = v(.313, 1.025-i*.043, .156*s)
            m.vane(h, a, a+v(-.212, -.122, .131*s), .076, s*Z, tuft, fur, FUR, .29)
        shoulder = v(-.03, .899, .336*s)
        elbow = v(-.052, .561, .474*s)
        palm = v(.339+.057*s, .423, .476*s)
        wrist = arm(m, back, s, shoulder, elbow, palm, hide, .163)
        for i in range(8):
            a = shoulder+v(.136-.043*i, .12, .059*s)
            m.vane(back, a, a+v(-.107, -.214, .196*s), .089, s*Z, tuft,
                   BLUE if i in (3, 4) else fur, TEAM if i in (3, 4) else FUR, .63)
        for i in range(-1, 3):
            base = palm+v(.081, .046-.019*i, .079*(i-.5))
            length = (.507 if ancient else .403)-.051*abs(i-.5)
            m.loft(wrist, IVORY, [(base, .056, .064, LINEN), (base+v(.118, .017), .048, .059),
                   (base+v(.72*length, -.033), .038, .046, BONE),
                   (base+v(length, -.142), .024, .031, WOOD),
                   (base+v(.97*length, -.277), .003, .005, SHADOW)], 8, CLOTH, X-.65*Y, Z)


def mammoth(m):
    wool, mane, ash = '563628', '7c5039', 'a37552'
    barrel(m, wool, [(-.617, .626, .136, .164), (-.524, .612, .261, .271),
           (-.361, .624, .327, .296), (-.064, .664, .374, .338), (.14, .706, .419, .365),
           (.319, .743, .352, .287), (.431, .742, .229, .18)])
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
        m.vane(h, v(.435, .972, .319*s), v(.302, .615, .357*s), .079, s*Z, BLUE, BLUE, TEAM)
        tusk = m.bone('Tusk', h, v(.629, .689, .17*s), s)
        m.loft(tusk, BONE, [(v(.588, .724, .148*s), .093, .097, LINEN),
               (v(.733, .541, .231*s), .076, .081), (v(.933, .444, .328*s), .068, .066),
               (v(1.098, .471, .339*s), .056, .055, IVORY),
               (v(1.22, .581, .304*s), .037, .039, IVORY),
               (v(1.252, .737, .246*s), .021, .023, IVORY),
               (v(1.188, .876, .182*s), .003, .003, FANG)], 9, CLOTH, X, Z)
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
        for k in range(3):
            for i in range(12):
                a = v(-.492+.075*i, .843+.014*i-.115*k, (.192+.038*k)*s)
                b = a+v(-.119+.025*(i % 3), -.359-.044*((i+k) % 3), .139*s)
                m.vane(0, a, b, .092, s*Z, mane if i % 2 else ash, wool, FUR, .76)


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
