"""Undead hosts, grave spiders and the living wanderers at their borders."""
from math import cos, sin, tau

from beasts import barrel, horse_leg
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, FUR, LIGHT, LINEN, METAL,
                  PALE, SHADOW, SIDES, SKIN, STEEL, TEAM, WOOD, X, Y, Z, Skin,
                  blend, unit, v)

VOID, BLACK, IRON, RUST = '0b0c13', '1d1b25', '36384a', '9c5841'
ASH, BONE, CYAN, BLOOD = '878f92', 'd4d1c5', '66eeff', '95162a'
BRASS, WRAP = 'c79750', 'cec19d'
LICH = ('lich', 'arch-lich')
GUARD = ('skeleton', 'skeleton-warrior')
SHADE = ('wight', 'wraith')
VAMPIRE = ('vampire', 'vampire-lord')
RISEN = ('zombie', 'flesh-golem')
GHOUL = ('ghoul', 'alghoul')


def model(name):
    if name in ('death-weaver', 'fate-weaver'):
        return spider(name)
    if name in ('dark-knight', 'death-knight'):
        return cavalry(name)
    if name in GHOUL:
        return crawler(name)
    return walker(name)


def blade(m, joint, hand, axis, length, steel, trim):
    axis = unit(axis)
    edge = axis[1]*X-axis[0]*Y
    wide = length > .6
    guard = hand+(.15 if wide else .085)*axis
    end = hand-(.19 if wide else .11)*axis
    w = .06 if wide else .037
    m.tube(joint, BOOT, end, guard, .021, n=5)
    m.oval(joint, BLOOD if wide else trim, end, (.039, .041, .039), 6, METAL)
    m.loft(joint, steel, [(guard, w, .015), (guard+axis*.12, w*1.13, .021),
                          (guard+axis*length*.8, w*.81, .018),
                          (guard+axis*length, .001, .001, STEEL)], 4, METAL, axis, edge)
    for s in SIDES:
        point = guard+edge*w*3.1*s
        m.tube(joint, trim, guard, point, .033, .017, 5, METAL)
        if wide:
            m.spike(joint, trim, point, point+.094*axis+.026*s*edge, .029)
            m.vane(joint, guard+.017*s*Z, guard+.47*axis+.02*s*Z, .017, s*Z,
                   BLOOD, steel, METAL, .34)


def claws(m, joint, hand, colour, reach=.112, nail=VOID):
    m.oval(joint, colour, hand, (.061, .043, .06), 6)
    for i in range(-1, 3):
        root = hand+v(.025, -.009, .023*(i-.5))
        bend = root+v(reach*(.66-.08*abs(i)), -.014*i*i, .017*(i-.5))
        m.tube(joint, colour, root, bend, .017, .011, 4)
        m.spike(joint, nail, bend, bend+v(.031, -reach*.46), .014, CLOTH, 4)


def face(m, neck, c, flesh):
    name = m.name
    head = m.bone('Skull', neck, c-v(.056, .071))
    skull = name in GUARD+LICH+SHADE
    savage = name in GHOUL or name == 'flesh-golem'
    chin = .105 if savage else .072
    width = .123 if savage else .099
    upper = BONE if skull else flesh
    m.loft(head, upper, [(c+v(.042, -.055), .075, width*.72),
                        (c+v(.015, -.026), .102, width), (c+.037*Y, .113, width*1.04),
                        (c+v(-.018, .095), .089, width*.79),
                        (c+v(-.026, .116), .051, width*.45)], 10)
    jaw = m.bone('Jaw', head, c-v(.025, .04))
    drop = .052 if name == 'zombie' else .026 if savage or name in VAMPIRE else .01
    m.oval(jaw, SHADOW, c+v(.052, -.052-drop*.55), (.071, .024+drop*.68, chin), 6)
    m.loft(jaw, flesh, [(c+v(.038, -.107-drop), .048, chin*.71),
                       (c+v(.043, -.079-drop), .081, chin),
                       (c+v(.013, -.055-drop), .091, chin*.94)], 8)
    if skull:
        m.spike(head, VOID, c+v(.112, -.028), c+v(.119, .002), .015, CLOTH)
    else:
        m.spike(head, flesh, c+v(.108, .014), c+v(.143, -.038), .025, CLOTH)
    for s in SIDES:
        eye = c+v(.103, .007, .044*s)
        r = .035 if skull else .02
        m.oval(head, VOID, eye, (.021, r, r*1.26), 6)
        if name not in GHOUL:
            glow = ('ff253c' if name in VAMPIRE else PALE if name == 'flesh-golem'
                    else CYAN if skull or name in RISEN or name == 'mummy' else LINEN)
            size = (.021 if s == 1 else .006) if name == 'flesh-golem' else .012
            m.oval(head, glow, eye+v(.018, 0, s*.004), (.009, size, size*1.37), 5, LIGHT)
        m.tube(head, upper if skull or savage else SHADOW, c+v(.118, .025, s*.011),
               c+v(.072, .043, s*width*.89), .015, .019, 5)
        if name in VAMPIRE:
            m.spike(head, flesh, c+v(-.021, 0, .091*s), c+v(-.107, .061, s*.164), .033, CLOTH)
            m.spike(head, BONE, c+v(.118, -.044, .042*s), c+v(.135, -.104, .037*s), .013, CLOTH)
        if skull or savage or name == 'zombie':
            for i in range(3):
                p = c+v(.116-.004*i*i, -.048, (.011+.022*i)*s)
                m.spike(head, BONE, p, p+v(.009, -.024-(.012*(i % 2) if savage else 0)), .014, CLOTH, 4)
                if savage:
                    m.spike(jaw, LINEN, p-.044*Y, p+v(.014, -.013), .012, CLOTH, 4)
    if name in VAMPIRE or name == 'zombie':
        hair = STEEL if name == 'vampire-lord' else BLACK
        m.oval(head, hair, c+v(-.046, .069), (.123, .086, .113), 8, FUR)
        for i in range(10):
            a = .97+.48*i
            root = c+v(.083*cos(a), .085, .093*sin(a))
            m.vane(head, root, root+v(-.142, -.21-.076*sin(i*7), .054*sin(a)),
                   .019 if name == 'zombie' else .052, v(cos(a), 0, sin(a)), hair, DARK, FUR, .41)
    if name in LICH or name == 'vampire-lord':
        trim = BRASS if name == 'arch-lich' else STEEL
        m.tube(head, trim, c+.05*Y, c+.081*Y, .138, .128, 10, METAL)
        if name != 'lich':
            for i in range(9):
                d = v(cos(i*tau/9), 0, sin(i*tau/9))
                p = c+.114*d+.073*Y
                m.spike(head, trim, p, p+.028*d+(.073+.041*(i % 2))*Y, .03)
    if name == 'mummy':
        for h in (-.08, -.048, .057, .097):
            m.tube(head, WRAP, c+h*Y+.016*X, c+(h+.035)*Y+.009*X,
                   .111 if h > .07 else .131, .094 if h > .07 else .126, 9)
    if name in ('peasant', 'halfling'):
        m.loft(jaw, '624737', [(c+v(.054, -.126), .041, .043),
               (c+v(.053, -.087), .076, .081), (c+v(.032, -.063), .087, .083)], 8, FUR)
    if name in SHADE or name in ('peasant', 'bandit'):
        hood = VOID if name in SHADE else '66665d' if name == 'peasant' else '473731'
        m.loft(head, hood, [(c+v(-.269, .041), .026, .024), (c-.096*X, .157, .139),
                            (c+.031*X, .169, .152), (c+v(.103, .017), .153, .132),
                            (c+v(.12, .012), .131, .117, BLACK)], 12, axis=X, across=Y)
        # Leave a recessed opening in the front cap for the face.
        del m.tris[-10:]
        for s in SIDES:
            m.vane(head, c+v(.06, .105, .094*s), c+v(.104, -.199, .147*s),
                   .05, s*Z, hood, BLACK, bend=.51)
        if name == 'bandit':
            m.tube(head, BLOOD, c+v(.065, -.135), c+v(.073, -.011), .089, .109, 9)
    return head


def legs(m, s, flesh, cloth):
    name = m.name
    heavy = name == 'flesh-golem'
    bony = name in GUARD+LICH
    size = 1.52 if heavy else 1.27 if name == 'halfling' else 1
    hip = v(0, .509, s*.073*size)
    knee = v(.061-.043*s, .289, .095*size*s)
    ankle = v(-.021-.093*s, .074, .11*size*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    bare = name in RISEN or name in ('mummy', 'halfling') or bony
    if bony:
        m.tube(thigh, BONE, hip, knee, .032, .024)
        m.tube(shin, BONE, knee, ankle, .023, .017)
        m.tube(shin, ASH, knee+.029*s*Z, ankle+.018*s*Z, .013, .011, 5)
        m.oval(shin, BONE, knee, (.043, .044, .043), 6)
    else:
        m.tube(thigh, cloth, hip, knee, .085*size, .061*size, 8)
        m.loft(shin, flesh if bare else BOOT, [(ankle, .046*size, .043*size),
               (.34*ankle+.66*knee, .063*size, .064*size), (knee, .057*size, .053*size)], 8)
        m.tube(shin, cloth, knee-.045*Y, knee+.028*Y, .069*size, .071*size, 7)
    m.loft(foot, flesh if bare else BOOT, [(ankle+v(.046, -.074), .108*size, .057*size),
           (ankle+v(.052, -.047), .11*size, .061*size), (ankle, .046*size, .043*size)], 8)
    if bare:
        for i in range(-2, 3):
            p = ankle+v(.097*size, -.047, .022*size*i)
            m.tube(foot, flesh, p, p+X*size*(.079-.007*abs(i)), .017*size, .013*size, 4)
    if name in ('peasant', 'mummy'):
        for i in range(5):
            p = ankle+(knee-ankle)*(.09+.197*i)
            m.tube(shin, WRAP if i % 2 else LINEN, p, p+v(.009*s, .031),
                   .053+.004*i, .057+.004*i, 7)
    if name == 'skeleton-warrior':
        m.tube(shin, RUST, ankle+.035*Y, knee, .041, .063, 7, METAL)
        m.oval(shin, DARK, knee, (.062, .069, .067), 7, METAL)


def ribs(m, chest, arch):
    m.oval(0, BONE, v(0, .51), (.083, .066, .151), 8)
    m.tube(chest, ASH, v(-.042, .51), v(-.071, .921), .035, .043)
    m.tube(chest, BONE, v(.087, .718), v(.095, .868), .018, .025)
    if arch:
        m.oval(chest, CYAN, v(.008, .804), (.058, .078, .066), 6, LIGHT)
    for s in SIDES:
        m.tube(chest, BONE, v(.084, .868), v(-.014, .876, .165*s), .02, .024, 5)
        for i in range(5):
            y = .68+.042*i
            side = v(-.019, y, (.106+.011*i)*s)
            m.tube(chest, BONE, v(-.081, y+.027), side, .013, .016, 4)
            m.tube(chest, BONE, side, v(.088, y+.008), .016, .012, 4)


def robe(m, chest, cloth, trim):
    ghost = m.name in SHADE
    hem = m.bone('Mantle', 0, v(0, .56))
    m.loft(hem, cloth, [(v(-.138, .184), .112 if ghost else .214, .146 if ghost else .227, VOID),
           (v(-.058, .329), .18, .21), (v(0, .55), .121, .139, cloth, 0)], 16, folds=.15)
    for i in range(14):
        a = i*tau/14
        d = v(cos(a), 0, sin(a))
        root = v(0, .56)+.106*d
        end = v(-.19-.14*sin(3*a)**2 if ghost else -.093, .032+.083*cos(i*4)**2)+.246*d
        m.vane(hem, root, end, .074, d, cloth, VOID if ghost or i % 3 else trim, bend=.6)
    if ghost:
        m.loft(chest, VOID, [(v(0, .52), .114, .12), (v(.03, .867), .158, .231),
               (v(.058, .971), .133, .143)], 14, folds=.14)
    else:
        m.oval(chest, cloth, v(-.082, .754), (.089, .261, .191), 8)
    for s in SIDES:
        m.loft(chest, cloth, [(v(.071, .54, s*.109), .066, .062),
               (v(.017, .838, s*.16), .13, .094), (v(0, .931, s*.139), .16, .117),
               (v(-.109, 1.133, s*.164), .021, .014, trim)], 8)
        m.tube(chest, trim, v(.124, .556, s*.079), v(.16, .911, s*.107), .014, .021, 5)
        if m.name == 'arch-lich':
            for i in range(3):
                p = v(.02, .901, s*(.174+.037*i))
                m.spike(chest, BONE, p, p+v(-.076, .137-.025*i, .067*s), .038)


def cape(m, joint, root, colour, rider=False):
    tail = m.bone('Mantle', joint, root)
    for i in range(-3, 4):
        end = root+v(-.737 if rider else -.276, -.316 if rider else -.813, i*.097)
        mid = root+v(-.372 if rider else -.152, -.126 if rider else -.437, i*.077)
        m.loft(tail, colour, [(end+v(-.032*sin(i*8), -.035*cos(i*4)), .018, .059, BLACK),
               (mid, .039, .081), (root+.042*i*Z, .045, .055, colour, joint)],
               6, CLOTH, X if rider else Y, Y if rider else X)


def staff(m, joint, hand, arch):
    p = hand+v(.069, .62)
    m.tube(joint, BLACK if arch else BOOT, hand-v(.073, .656), p, .021, .034, 7)
    m.tube(joint, BRASS if arch else STEEL, p-.092*Y, p, .036, .052, 6, METAL)
    top = p+.072*Y
    if arch:
        m.oval(joint, CYAN, top, (.073, .101, .073), 8, LIGHT)
        for i in range(5):
            d = v(cos(i*tau/5), 0, sin(i*tau/5))
            root = p+.082*d+.056*Y
            m.tube(joint, BONE, p, root, .024, .015, 5)
            m.spike(joint, BONE, root, root+.071*Y-.021*d, .016)
    else:
        m.oval(joint, BONE, top, (.081, .091, .078), 8)
        m.tube(joint, BONE, p+.03*X, top+.04*X, .041, .047, 6)
        for s in SIDES:
            m.oval(joint, VOID, top+v(.061, 0, s*.034), (.023, .032, .027), 5)
            m.spike(joint, ASH, top+.05*s*Z, top+v(-.048, .128, .108*s), .036)
    m.bone('Grip', joint, top+.068*X, label='muzzle')


def weapon(m, s, arm, hand):
    name = m.name
    if name == 'skeleton-warrior' and s < 0:
        p = hand+v(.091, .013)
        m.loft(arm, RUST, [(p-.315*Y, .021, .036), (p-.133*Y, .033, .148),
               (p+.224*Y, .034, .163), (p+.281*Y, .029, .104, DARK)], 6, METAL)
        m.oval(arm, BLACK, p+.025*X, (.025, .302, .146), 7)
        m.oval(arm, BONE, p+.049*X, (.013, .094, .061), 5)
        for i in range(-2, 3):
            root = p+v(.052, .034, .022*i)
            m.tube(arm, BONE, root, root+v(-.009, .13-.016*abs(i), .019*i), .012, .008, 4)
        m.tube(arm, BONE, p+.047*X, p+v(.039, -.175), .022, .016, 5)
    elif name in GUARD or name == 'bandit':
        grip = m.bone('Sword', arm, hand, s)
        if name == 'skeleton':
            top = hand+v(.134, .366)
            m.tube(grip, WOOD, hand-v(.046, .119), top+.039*Y, .022, .019)
            m.loft(grip, RUST, [(top-.058*X, .055, .029), (top+.045*X, .045, .041),
                   (top+.136*X, .13, .023), (top+.173*X, .117, .008, ASH)], 6, METAL, X, Y)
        else:
            blade(m, grip, hand, v(.42, .84) if s > 0 else v(.96, -.31),
                  .51 if s > 0 else .285, RUST if name in GUARD else STEEL, BRONZE)
    elif name in LICH:
        staff(m, m.bone('Relic', arm, hand), hand, name == 'arch-lich')
    elif name == 'halfling':
        stone = hand+v(.339, .234)
        for side in SIDES:
            m.tube(arm, BELT, hand, stone+.039*side*Z, .009, .013, 5)
        m.oval(arm, BOOT, stone, (.063, .039, .071), 6)
        m.oval(arm, ASH, stone+.029*Y, (.048, .046, .043), 6)
        m.bone('Grip', arm, stone+.029*Y, label='muzzle')


def paired(m, chest, flesh, cloth, lord):
    centre = v(.296, .789) if lord else v(.238, .715)
    grip = m.bone('Fist' if lord else 'Polearm', chest, v(0, .87))
    if lord:
        blade(m, grip, centre, -Y, .634, IRON, VOID)
        axis = Y
    else:
        axis = unit(v(.72, .59))
        fork = centre+.492*axis
        edge = v(-axis[1], axis[0])
        m.tube(grip, WOOD, centre-.627*axis, fork, .023, .021)
        m.tube(grip, IRON, fork-.098*edge, fork+.098*edge, .019)
        for i in range(-1, 2):
            p = fork+.092*edge*i
            m.spike(grip, STEEL, p, p+.265*axis, .019)
    for s in SIDES:
        hand = centre-axis*s*(.071 if lord else .147)
        hinge = v(0, .863, s*.176)
        elbow = v(.061-.059*s, .689, .216*s)
        m.tube(chest, cloth, hinge, elbow, .078, .052, 8, tip=blend(chest, grip, .38))
        m.tube(blend(chest, grip, .38), cloth, elbow, hand, .066, .038, 8, tip=grip)
        m.oval(chest, cloth, hinge, (.089, .091, .074), 7)
        m.oval(grip, flesh, hand, (.059, .055, .056), 7)
        m.tube(grip, flesh, hand+.042*X, hand+v(.044, .017, -.051*s), .017, .013)


def arms(m, chest, s, flesh, cloth):
    name = m.name
    if name in ('peasant', 'vampire-lord'):
        if s == 1:
            paired(m, chest, flesh, cloth, name == 'vampire-lord')
        return
    heavy = name == 'flesh-golem'
    casting = name in LICH and s > 0
    sling = name == 'halfling' and s > 0
    cut = (name in GUARD and s > 0) or name == 'bandit'
    ghost = name in SHADE
    upright = name in VAMPIRE or (name == 'mummy' and s < 0)
    width = .245 if heavy else .189
    shoulder = v(.014, .861, width*s)
    elbow = v(.034, .648, (width+.041)*s)
    hand = v(.204, .697, .254*s)
    if ghost or name == 'zombie':
        elbow += v(.142, .097)
        hand = v(.394, .775-.078*s, .225*s)
    elif sling:
        elbow, hand = v(.109, .989, .257), v(.245, 1.091, .226)
    elif heavy:
        hand = v(.159, .465+.05*s, .306*s)
    elif upright or (s < 0 and name in ('skeleton', 'halfling')+LICH):
        hand = v(.069, .464, .277*s)
    elif casting:
        hand += v(.079, .032)
    elif name == 'bandit':
        hand += v(.055, -.094)
    motion = ('Prayer' if casting else 'Throw' if sling else 'UpperArm' if cut
              else 'Cast' if ghost or name == 'zombie' else 'Fist' if heavy or upright else 'Shield')
    arm = m.bone(motion, chest, shoulder, s)
    fore = m.bone('Elbow', arm, elbow, s) if cut else arm
    muscle = .115 if heavy else .035 if name in GUARD else .067
    sleeve = flesh if heavy or name in GUARD else cloth
    m.oval(arm, sleeve, shoulder, (muscle*1.25, muscle*1.26, muscle*1.26), 7)
    m.tube(arm, sleeve, shoulder, elbow, muscle, muscle*.8, 7)
    m.oval(fore, sleeve, elbow, (muscle, muscle, muscle), 6)
    wide = name in SHADE+LICH
    m.tube(fore, cloth if wide or name in VAMPIRE or name == 'bandit' else flesh,
           elbow, hand, muscle*.98, .105 if wide else muscle*.61, 7)
    for i in range(3 if name == 'mummy' or heavy else 1):
        p = elbow+(hand-elbow)*(.16+.27*i)
        m.tube(fore, WRAP if name == 'mummy' else BLACK if heavy else DARK, p, p+.13*(hand-elbow),
               muscle*(1.07-.1*i), muscle*(1.05-.1*i), 7)
    if name in ('skeleton-warrior', 'mummy'):
        m.oval(arm, RUST if name in GUARD else BRASS, shoulder, (.087, .088, .09), 7, METAL)
        m.oval(arm, ASH, shoulder+.078*s*Z, (.019, .025, .018), 5, METAL)
    if ghost or name == 'mummy':
        for i in range(3):
            p = elbow+.26*i*(hand-elbow)
            m.vane(arm, p, p+v(-.122, -.214-.057*cos(i*4), .032*s),
                   .046, s*Z, cloth, BLACK if ghost else WRAP, bend=.63)
    if heavy or casting or sling or cut or name == 'skeleton-warrior':
        w = .1 if heavy else .053
        m.oval(fore, flesh, hand, (w, w*1.22, w), 7)
        for i in range(3):
            p = hand+v(w*.74, w*.5*(i-1), -.29*s*w)
            m.tube(fore, flesh, p, p+.88*s*w*Z, .26*w, .21*w, 5)
        weapon(m, s, fore, hand)
    else:
        claws(m, fore, hand, flesh, .167 if ghost else .113)
        if name == 'arch-lich':
            m.oval(fore, CYAN, hand+v(.043, .064), (.055, .074, .059), 6, LIGHT)


def walker(name):
    m = Skin(name, .86 if name == 'halfling' else 1.69 if name in LICH or name == 'flesh-golem' else 1.5)
    chest = m.bone('Spine', 0, v(0, .557))
    heavy = name == 'flesh-golem'
    ghost = name in SHADE
    bony = name in LICH+GUARD
    flesh = (BONE if bony or name == 'wight' else ASH if ghost else '98a18a' if name == 'zombie'
             else 'b2a380' if heavy else 'ded6d8' if name in VAMPIRE else WRAP if name == 'mummy' else SKIN)
    cloth = {'zombie': '776358', 'flesh-golem': '473538', 'arch-lich': '661c28', 'lich': '465371',
             'vampire-lord': '711025', 'mummy': WRAP, 'halfling': '63753a', 'peasant': '865338',
             'bandit': '4f3932'}.get(name, BLACK)
    trim = BRASS if name == 'arch-lich' else VOID if ghost else STEEL
    c = v(.164 if ghost or name == 'zombie' else .063, 1.036 if heavy or name == 'zombie' else 1.071)
    m.tube(chest, flesh, v(0, .882), c, .044 if bony else .079, .066, 7)
    if bony:
        ribs(m, chest, name == 'arch-lich')
    elif not ghost:
        width = .253 if heavy else .203 if name == 'halfling' else .171
        m.loft(chest, flesh if heavy else cloth, [(v(0, .452), .129, width*.91, cloth, 0),
               (v(0, .584), .119, width*.76), (v(.019, .802), width*.77, width),
               (v(.018, .874), width*.66, width*1.07), (v(.028, .948), .079, .107)], 12)
    if ghost or name in LICH:
        robe(m, chest, cloth, trim)
    else:
        for i in range(9):
            a = tau*i/9
            d = v(cos(a), 0, sin(a))
            m.vane(0, v(0, .574)+.106*d, v(0, .362+.057*sin(i*7))+.202*d,
                   .064, d, cloth, DARK if bony else cloth, bend=.451)
    m.loft(0, BLUE, [(v(0, .529), .143, .166), (v(0, .583), .14, .159)], 10, TEAM)
    m.oval(0, trim, v(.143, .557), (.026, .047, .044), 5, METAL)
    head = face(m, chest, c, flesh)
    for s in SIDES:
        side = ('714634' if s > 0 else 'bcc0a2') if heavy else flesh
        if not ghost:
            legs(m, s, side, cloth)
        arms(m, chest, s, side, cloth)
    if name in VAMPIRE:
        cape(m, chest, v(-.087, .913), BLACK if name == 'vampire' else BLOOD)
        for s in SIDES:
            m.loft(chest, BLOOD, [(v(.017, .878, .107*s), .141, .066),
                   (v(-.049, .995, .142*s), .116, .053),
                   (v(-.105, 1.17, .228*s), .022, .011, VOID)], 7)
            for i in range(4):
                m.vane(chest, v(.082, .943, .074*s), v(.181, .862-.023*i, .016*i*s),
                       .034, X, LINEN, BONE)
    if heavy:
        m.oval(head, '85694e', c+v(.016, .049, .059), (.108, .096, .084), 7)
        for s in SIDES:
            m.oval(chest, '887053' if s > 0 else 'af9089', v(.138, .821, .119*s), (.079, .108, .118), 8)
        for i in range(8):
            p = v(.184+.027*sin(i*.36), .697+i*.027, .032*sin(i*.57))
            m.tube(chest, BLACK, p-.048*Z, p+.043*Z+.017*Y, .009, n=4)
            p = c+v(.123-.004*(i-4)**2, -.064+i*.023, .006)
            m.tube(head, VOID, p-.021*Z, p+.021*Z+.012*Y, .006, n=4)
    if name == 'mummy':
        for i in range(5):
            p = v(.012, .594+.059*i)
            m.loft(chest, LINEN if i % 2 else WRAP, [(p, .126, .168), (p+.04*Y, .143, .18)], 9)
        m.tube(chest, BRASS, v(.025, .868), v(.025, .954), .194, .114, 10, METAL)
    if name == 'halfling':
        m.oval(head, '603824', c+v(-.024, .077), (.113, .102, .113), 8, FUR)
        for i in range(12):
            a = i*tau/12
            m.oval(head, '603824', c+v(.091*cos(a), .074+.023*cos(i*4), .092*sin(a)),
                   (.056, .079, .053), 6, FUR)
        for s in SIDES:
            m.oval(0, BELT, v(.068, .491, s*.17), (.071, .108, .069), 7)
            m.oval(0, BRASS, v(.118, .516, s*.208), (.015, .018, .017), 5, METAL)
    if name == 'arch-lich' or name == 'wraith':
        for i in range(-4, 5):
            p = c+v(-.118, -.061, i*.031)
            m.vane(head, p, p+v(-.103, .346-.053*abs(i), .069*i), .049, -X,
                   BLACK, IRON if not ghost else VOID, METAL if not ghost else CLOTH, .77)
    return m


def crawler(name):
    savage = name == 'alghoul'
    m = Skin(name, 1.57 if savage else 1.42)
    flesh = '847365' if savage else 'bcbdb6'
    chest = m.bone('Spine', 0, v(-.211, .388))
    m.loft(chest, flesh, [(v(-.326, .42), .093, .107, flesh, 0),
           (v(-.194, .455), .156, .166, flesh, 0), (v(-.079, .513), .128, .148),
           (v(.082, .61), .19, .211), (v(.207, .612), .225, .229),
           (v(.293, .568), .122, .138)], 10, axis=X, across=Y)
    neck = m.bone('Bite', chest, v(.212, .595))
    c = v(.411, .551)
    m.tube(neck, flesh, v(.177, .673), c, .164, .095, 9)
    head = face(m, neck, c, flesh)
    for i in range(5):
        p = c+v(-.105+.04*i, .066)
        m.spike(head, ASH, p, p+v(-.062, .08-.009*i), .041, CLOTH)
    for i in range(8):
        p = v(.248-.071*i, .788-.031*i-.014*(i-2)**2*.23)
        m.oval(chest, ASH, p, (.061, .043, .048), 5)
        if savage:
            m.spike(chest, BONE, p, p+v(-.125, .239-.021*i), .041)
    for s in SIDES:
        hip = v(-.204, .416, .114*s)
        knee = v(-.026-.042*s, .252, .196*s)
        ankle = v(-.369-.071*s, .127, .217*s)
        leg = m.bone('Haunch', 0, hip, s)
        shank = m.bone('Hock', leg, knee, s)
        m.oval(leg, flesh, hip, (.169, .157, .118), 8)
        m.tube(leg, flesh, hip, knee, .137, .077, 8)
        m.oval(shank, flesh, knee, (.079, .09, .08), 7)
        m.tube(shank, flesh, knee, ankle, .081, .046, 7)
        m.tube(shank, flesh, ankle, ankle+v(.072, -.049), .049, .043)
        claws(m, shank, ankle+v(.108, -.022), flesh, .084)
        hinge = v(.186, .61, .184*s)
        elbow = v(.052-.041*s, .351, .303*s)
        reach = .179 if savage else .13
        hand = v(.287-.102*s, .066+.46*reach, .32*s)
        arm = m.bone('Foreleg', chest, hinge, s)
        wrist = m.bone('Talon', arm, elbow, s)
        m.oval(arm, flesh, hinge, (.137, .17, .114), 8)
        m.tube(arm, flesh, hinge, elbow, .103, .061, 7)
        m.oval(wrist, flesh, elbow, (.078, .083, .07), 6)
        m.tube(wrist, flesh, elbow, hand, .068, .038, 7)
        claws(m, wrist, hand, flesh, reach)
        for i in range(4):
            root = v(-.081+.044*i, .582+.036*i, (.102+.018*i)*s)
            m.vane(chest, root, root+v(.068, -.201, .008*s), .036, s*Z,
                   ASH, flesh, bend=1.36)
            if savage:
                root = hinge+v(.039-.037*i, .061, .065*s)
                m.spike(arm, BONE, root, root+v(-.107, .186-.022*i, .098*s), .041)
        m.vane(arm, hinge+.11*s*Z, elbow+.06*s*Z, .047, s*Z, BLUE, BLUE, TEAM, .48)
    return m


def spider(name):
    pale = name == 'fate-weaver'
    m = Skin(name, 2.26 if pale else 2.09)
    plate, rim = (BONE, BRASS) if pale else (DARK, ASH)
    thorax = m.bone('Spine', 0, v(-.101, .464))
    belly = m.bone('Tail', 0, v(-.101, .51))
    m.loft(belly, plate, [(v(-.716, .748), .111, .126, rim), (v(-.623, .694), .253, .272),
           (v(-.469, .667), .314, .343), (v(-.302, .608), .291, .302),
           (v(-.144, .543), .207, .213), (v(-.066, .456), .091, .124, VOID)], 14,
           METAL, X, Y)
    m.oval(thorax, BLACK, v(.152, .509), (.356, .258, .253), 11)
    m.oval(thorax, plate, v(.174, .589), (.313, .229, .241), 10, METAL)
    head = m.bone('Bite', thorax, v(.322, .521))
    m.oval(head, plate, v(.436, .472), (.171, .181, .204), 10)
    mark = VOID if pale else BONE
    m.oval(belly, mark, v(-.472, .966), (.134, .035, .158), 10)
    for i in range(-2, 3):
        p = v(-.409, .967, i*.027)
        m.tube(belly, mark, p, p+v(.135, -.055), .016, .012, 5)
    for s in SIDES:
        m.oval(belly, plate, v(-.441, .993, s*.061), (.044, .014, .038), 7)
        for i in range(3):
            a = v(-.535+.086*i, .863-.038*i, s*.219)
            m.vane(belly, a, a+v(-.193, -.262, s*.106), .069, s*Z,
                   BLUE if i == 1 else rim, BLACK, TEAM if i == 1 else METAL, .34)
        for i in range(4):
            pos = v(.585-.028*i, .513+.028*(i % 2), s*(.052+.039*i))
            r = .046 if i == 0 else .03
            m.oval(head, VOID, pos, (r, r, r), 7)
            m.oval(head, CYAN, pos+v(.54*r, .24*r, s*.28*r), (.61*r, .67*r, .57*r), 6, LIGHT)
        root = v(.548, .421, s*.083)
        jaw = m.bone('Jaw', head, root, s)
        m.tube(jaw, BLACK, root, root+v(.106, -.064, .053*s), .076, .054, 7)
        m.vane(jaw, root+v(.082, -.018, .059*s), root+v(.142, -.232, -.049*s),
               .045, X, rim, BONE, METAL, 1.03)
        for i, (x, y, z) in enumerate(((.647, .79, .359), (.276, .976, .513),
                                        (-.159, .911, .567), (-.584, .867, .428))):
            hip = v(.323-.117*i, .521, .144*s)
            knee = v(x, y, z*s)
            end = v(x*1.14+.025, .192, (z+.137)*s)
            toe = v(x*1.11, .005, (z+.103)*s)
            # Alternating legs on each side carry the abdomen on opposite beats.
            side = s if i % 2 else -s
            leg = m.bone('Shoulder', thorax, hip, side, str(i))
            shank = m.bone('Wrist', leg, knee, side, str(i))
            hook = m.bone('Toe', shank, end, side, str(i))
            m.oval(leg, rim, hip+.046*s*Z, (.096, .084, .092), 7, METAL)
            m.tube(leg, BLACK, hip, knee, .054, .061, 8)
            m.tube(leg, plate, .75*hip+.25*knee, .16*hip+.84*knee, .08, .069, 8, METAL)
            m.oval(shank, rim, knee, (.086, .103, .087), 7, METAL)
            m.tube(shank, plate, knee, end, .074, .026, 8, METAL)
            m.tube(shank, BLACK, .35*knee+.65*end, end, .049, .029, 7)
            m.tube(shank, rim, .44*knee+.56*end, .37*knee+.63*end, .057, .055, 7, METAL)
            m.vane(hook, end+.063*Y, toe, .041 if pale else .032, s*Z, rim, VOID,
                   METAL, 1.07 if pale else .19)
            if pale:
                m.spike(shank, BONE, knee, knee+v(-.057, .141, .059*s), .055)
                for j in range(3):
                    p = knee+(end-knee)*(.154+.126*j)
                    m.spike(shank, rim, p, p+v(.019, -.102, .084*s), .032)
    return m


def cavalry(name):
    death = name == 'death-knight'
    m = Skin(name, 1.81)
    coat = '332d36'
    trim = BLOOD if death else DARK
    barrel(m, coat, [(-.448, .537, .083, .097), (-.361, .521, .192, .172),
                     (-.162, .502, .156, .165), (.068, .473, .176, .171),
                     (.218, .501, .211, .184), (.349, .508, .105, .092)])
    tail = m.bone('Tail', 0, v(-.39, .629))
    neck = m.bone('Neck', 0, v(.217, .555))
    m.loft(neck, coat, [(v(.231, .536), .133, .157, coat, 0), (v(.238, .69), .17, .132),
           (v(.338, .889), .127, .111), (v(.409, .961), .097, .082)], 10, FUR)
    for i in range(11):
        p = v(.38-.023*i, .993-.028*i, .016*sin(i))
        m.vane(neck, p, p+v(-.232+.027*sin(i), .065-.019*i), .061, Z, BLACK, VOID, FUR, .44)
        p = v(-.389, .612, .01*(i-5))
        m.vane(tail, p, p+v(-.287+.073*sin(i), -.426+.063*cos(i), .007*i),
               .081, Z, BLACK, VOID, FUR, .36)
    head = m.bone('Rein', neck, v(.41, .896))
    muzzle = v(.635, .709)
    m.loft(head, coat, [(v(.362, .958), .092, .081), (v(.451, .905), .141, .118),
           (v(.529, .856), .091, .086), (v(.576, .774), .071, .073),
           (muzzle, .086, .089), (muzzle+v(.022, -.048), .056, .054, VOID)], 10, FUR, X-Y, Z)
    m.tube(head, trim, muzzle-v(.049, -.052), muzzle-v(.023, -.021), .089, .103, 9, METAL)
    m.oval(0, BOOT, v(-.061, .632), (.248, .109, .206), 9)
    if death:
        m.loft(head, IRON, [(v(.419, 1.016), .107, .044), (v(.534, .956), .126, .059),
               (muzzle+v(.032, .075), .058, .042, trim)], 8, METAL, X-Y, Z)
        m.oval(0, BLACK, v(.236, .51), (.202, .265, .232), 9, METAL)
        for i in range(4):
            p = v(.273+.027*i, .652+.059*i)
            m.loft(neck, IRON, [(p, .196-.013*i, .171-.007*i, trim),
                   (p+.014*Y, .202-.013*i, .176-.007*i),
                   (p+v(.047, .102), .151-.015*i, .145-.008*i)], 10, METAL)
    seat = v(-.08, .699)
    rider = m.bone('Rider', 0, seat)
    throat = seat+v(.047, .354)
    helm = m.bone('Skull', rider, throat)
    m.loft(rider, BLACK, [(seat, .118, .133), (seat+.097*Y, .106, .12, trim),
           (seat+v(.033, .21), .132, .153), (seat+v(.035, .292), .127, .159),
           (throat, .087, .108, IRON)], 10, METAL)
    cape(m, rider, throat-.069*X, trim if death else BLACK, True)
    m.loft(helm, BLACK, [(throat, .091, .092), (throat+v(.033, .078), .11, .108),
           (throat+v(.021, .133), .118, .107), (throat+.195*Y, .075, .077),
           (throat+.216*Y, .032, .033, IRON)], 10, METAL)
    m.tube(helm, trim, throat+v(.018, .113), throat+v(.018, .132), .134, .123, 10, METAL)
    m.vane(helm, throat+v(.14, .137), throat+v(.118, -.023), .024, X, IRON, DARK, METAL, .74)
    for s in SIDES:
        horse_leg(m, coat, s, False, death)
        horse_leg(m, coat, s, True, death)
        ear = v(.406, .972, .051*s)
        bit = muzzle+v(-.042, .027, .091*s)
        m.spike(head, coat, ear, ear+v(.036, .144, .046*s), .039, FUR)
        m.tube(head, BLACK, ear, bit, .022, .016)
        m.oval(head, CYAN, v(.511, .914, .104*s), (.041, .023, .017), 7, LIGHT)
        m.oval(head, VOID, muzzle+v(.059, .007, s*.056), (.018, .028, .016), 6)
        m.vane(helm, throat+v(.144, .091, .013*s), throat+v(.094, .106, .094*s),
               .011, X+s*Z, CYAN, CYAN, LIGHT, .45)
        if death:
            p = throat+v(-.016, .156, .086*s)
            q = p+v(-.073, .038, .103*s)
            m.tube(helm, IRON, p, q, .042, .029, 6, METAL)
            m.spike(helm, STEEL, q, q+v(.027, .131, .033*s), .031)
            m.oval(0, IRON, v(-.328, .519, .115*s), (.188, .224, .104), 9, METAL)
        knee, boot = v(.049, .552, .241*s), v(-.051, .349, .241*s)
        m.tube(0, BLACK, seat+.087*s*Z, knee, .087, .071, 8, METAL)
        m.tube(0, IRON, knee, boot, .062, .043, 8, METAL)
        m.oval(0, trim, knee, (.082, .083, .063), 7, METAL)
        m.oval(0, VOID, boot+.047*X, (.106, .059, .047), 7)
        m.vane(0, seat+.148*s*Z, boot+v(-.086, -.073, .044*s), .116, s*Z, BLUE, BLUE, TEAM, .55)
        hinge = throat+v(-.009, -.063, s*.154)
        arm = m.bone('Arm', rider, hinge, s) if s > 0 else rider
        elbow = hinge+v(-.032, -.167, .063*s)
        hand = elbow+v(.151, .029, .054*s)
        m.tube(arm, BLACK, hinge, elbow, .079, .052, 7, METAL)
        m.tube(arm, IRON, elbow, hand, .067, .038, 7, METAL)
        m.oval(arm, BLACK, hand, (.061, .065, .058), 7, METAL)
        m.loft(arm, IRON, [(hinge-.084*Y, .103, .106, trim), (hinge-.053*Y, .116, .114),
               (hinge+.046*Y, .092, .089), (hinge+.077*Y, .054, .051, BLACK)], 9, METAL)
        if death:
            for i in range(3):
                p = hinge+v(.066-.061*i, .03, s*.045)
                m.spike(arm, IRON, p, p+v(-.037, .106, .086*s), .037)
        if s < 0:
            for j in SIDES:
                m.tube(arm, BOOT, hand, bit+.091*(j+1)*Z, .009, n=4, tip=head)
        elif death:
            blade(m, m.bone('Sword', arm, hand), hand, v(.48, .85), .794, IRON, BLOOD)
        else:
            lance = m.bone('Joust', arm, hand)
            axis = unit(v(.413, .91))
            tip = hand+.946*axis
            m.tube(lance, VOID, hand-.413*axis, tip, .033, .018, 8)
            m.spike(lance, IRON, tip, tip+.262*axis, .043)
            m.tube(lance, DARK, hand+.056*axis, hand+.178*axis, .074, .035, 8, METAL)
            flag = m.bone('Pennon', lance, tip)
            m.vane(flag, tip, tip-v(.336, .16), .068, Z, BLUE, BLUE, TEAM, .34)
    return m
