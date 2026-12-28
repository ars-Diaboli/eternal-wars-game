"""Undead hosts, grave spiders and the living wanderers at their borders."""
from math import cos, sin, tau

from beasts import barrel, horse_leg
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, FUR, LIGHT, LINEN, METAL,
                  PALE, SHADOW, SIDES, SKIN, STEEL, TEAM, WOOD, X, Y, Z, Skin,
                  blend, unit, v)

VOID, BLACK, IRON, RUST = '0b0c13', '1d1b25', '565157', '765243'
ASH, BONE, CYAN, BLOOD = '837566', 'b9ac94', '54ddd8', '852535'
BRASS, WRAP = 'b68b56', 'a89674'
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
    skull = name in GUARD+LICH+SHADE
    beast = name in GHOUL
    dead = name in RISEN or beast
    head = m.bone('Skull', neck, c-v(.046, .069))
    jaw = m.bone('Jaw', head, c-v(.022, .023))
    shade = '716151' if skull else '655047' if dead else '695354'
    drop = .045 if beast or name == 'zombie' else .015 if skull or name in VAMPIRE else .006
    # Cheek hollow, brow ridge, receding temple and domed crown.
    muzzle = .048 if beast else .017 if skull else .005
    skin = 14 if skull else 10
    m.loft(head, flesh, [(c+v(.025+muzzle, -.041), .038, .034, shade),
                        (c+v(.009+muzzle, -.027), .059, .046),
                        (c+v(.011, -.013), .068, .069),
                        (c+v(-.009, .008), .076, .067, shade),
                        (c+v(-.006, .024), .087, .069),
                        (c+v(-.013, .058), .079, .066),
                        (c+v(-.019, .084), .057, .05),
                        (c+v(-.021, .094), .027, .025)], 10, skin)
    m.loft(jaw, flesh, [(c+v(.037+muzzle, -.088-drop), .027, .027, shade),
                       (c+v(.024+muzzle, -.072-drop), .044, .044),
                       (c+v(.005+muzzle, -.05-drop), .056, .049),
                       (c+v(.002+muzzle, -.043-drop), .058, .047, shade)], 8, skin)
    m.oval(jaw, '321920', c+v(.018+muzzle, -.041-drop*.49), (.05, .01+drop*.71, .043), 6)
    if skull:
        m.spike(head, VOID, c+v(.085, -.028), c+v(.084, .003), .014, CLOTH)
    else:
        m.loft(head, flesh, [(c+v(.08, -.027), .013, .015, shade),
               (c+v(.084, -.018), .019, .016), (c+v(.073, .021), .008, .009)], 5, skin)
    for s in SIDES:
        eye = c+v(.068, .003, .032*s)
        r = .022 if skull else .012
        m.oval(head, VOID, eye, (.012, r, .02), 6)
        if not beast:
            glow = CYAN if skull or name == 'mummy' else 'ff6551' if name in VAMPIRE else 'd4c2aa'
            m.vane(head, eye+v(.012, -.001, -.009*s), eye+v(.007, .004, .011*s),
                   .005, X, glow, glow, LIGHT if skull or name in VAMPIRE else CLOTH, .25)
        m.vane(head, c+v(.086, .011, s*.004), c+v(.041, .03, s*.069), .015,
               X+s*Z, flesh, shade if skull else SHADOW, skin, .41)
        m.vane(head, c+v(.072, -.016, .026*s), c+v(.012, -.014, .078*s), .013,
               X+s*Z, flesh, shade, skin, .43)
        if skull or dead or name in VAMPIRE:
            m.vane(jaw, c+v(.045+muzzle, -.08-drop, .029*s), c+v(-.015, -.008, .06*s),
                   .016, s*Z, flesh, flesh, skin)
            for i in range(4 if dead or skull else 2):
                p = c+v(.067+muzzle-.003*i*i, -.036, (.006+.011*i)*s)
                fang = .027 if beast or name in VAMPIRE and i else .013
                m.spike(head, BONE, p, p+v(.004, -fang), .008, CLOTH, 4)
                if dead:
                    m.spike(jaw, LINEN, p-(.018+drop)*Y, p+v(.004, -drop), .008, CLOTH, 4)
        if name in VAMPIRE:
            m.spike(head, flesh, c+v(-.012, -.009, .06*s), c+v(-.05, .037, s*.1), .021, skin)
    if name in VAMPIRE+('zombie', 'halfling'):
        hair = {'vampire-lord':'c2b9b1', 'vampire':BLACK, 'halfling':'69402a'}.get(name, '544536')
        m.oval(head, hair, c+v(-.025, .062), (.092, .066, .078), 9, FUR)
        for i in range(0 if name == 'halfling' else 13):
            a = .84+.38*i
            root = c+v(.073*cos(a), .081, .069*sin(a))
            m.vane(head, root, root+v(-.137, -.202-.065*sin(i*7), .044*sin(a)),
                   .013 if dead else .039, v(cos(a), 0, sin(a)), hair, shade, FUR, .53)
    if name in LICH or name == 'vampire-lord':
        trim = BRASS if name == 'arch-lich' else STEEL
        m.tube(head, trim, c+.042*Y, c+.061*Y, .091, .088, 10, METAL)
        for i in range(11):
            a = tau*i/11
            d = v(cos(a), 0, sin(a))
            p = c+.08*d+.051*Y
            m.spike(head, trim, p, p+.019*d+(.033+.032*(i % 2))*Y, .019)
    if name == 'mummy':
        for h in (-.075, -.05, .026, .053):
            m.tube(head, WRAP, c+h*Y+.009*X, c+(h+.037)*Y-.004*X,
                   .081 if h < 0 else .094, .061 if h > .05 else .09, 9)
    if name in ('peasant', 'bandit'):
        m.loft(jaw, '553f32', [(c+v(.035, -.112), .029, .028),
               (c+v(.031, -.085), .055, .061), (c+v(.012, -.05), .063, .065)], 8, FUR)
    if name in SHADE or name in ('peasant', 'bandit'):
        hood = '323039' if name in SHADE else '766554' if name == 'peasant' else '695340'
        m.loft(head, hood, [(c+v(-.221, -.079), .019, .024), (c-.096*X, .136, .111),
                            (c+.016*X, .148, .129), (c+v(.095, .002), .136, .111),
                            (c+v(.104, -.005), .121, .098, BLACK)], 14, axis=X, across=Y)
        del m.tris[-12:]
        for s in SIDES:
            m.vane(head, c+v(.064, .093, .079*s), c+v(.075, -.197, .142*s),
                   .052, s*Z, hood, BLACK, bend=.51)
        if name == 'bandit':
            m.loft(head, '4c3227', [(c+v(.035, -.135), .081, .098),
                   (c+v(.039, -.064), .094, .102), (c+v(.036, -.011), .086, .09)], 11, folds=.08)
    return head


def legs(m, s, flesh, cloth):
    name = m.name
    heavy = name == 'flesh-golem'
    bony = name in GUARD+LICH
    size = 1.45 if heavy else 1.23 if name == 'halfling' else .92
    hip = v(0, .509, s*.073*size)
    knee = v(.078-.069*s, .307, .112*size*s)
    ankle = v(-.014-.137*s, .074, .135*size*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    bare = name in RISEN or name in ('mummy', 'halfling') or bony
    if bony:
        m.loft(thigh, BONE, [(hip, .047, .035), (.68*hip+.32*knee, .023, .017),
               (.17*hip+.83*knee, .018, .021), (knee, .036, .038)], 6, 14, knee-hip, Z)
        m.tube(shin, BONE, knee, ankle, .023, .017)
        m.tube(shin, ASH, knee+.029*s*Z, ankle+.018*s*Z, .013, .011, 5)
        m.oval(shin, BONE, knee, (.043, .044, .043), 6)
    else:
        m.loft(thigh, flesh if heavy else cloth, [(hip, .089*size, .083*size),
               (.4*hip+.6*knee, .082*size, .075*size),
               (knee, .065*size, .056*size)], 9, 10 if heavy else 7, knee-hip, Z, .13)
        m.loft(shin, flesh if bare else BOOT, [(ankle, .046*size, .043*size),
               (.34*ankle+.66*knee, .063*size, .064*size), (knee, .057*size, .053*size)], 8)
        m.tube(shin, cloth, knee-.045*Y, knee+.028*Y, .069*size, .071*size, 7)
    m.loft(foot, flesh if bare else BOOT, [(ankle+v(.046, -.074), .108*size, .057*size),
           (ankle+v(.052, -.047), .11*size, .061*size), (ankle, .046*size, .043*size)], 8)
    if bare:
        for i in range(-2, 3):
            p = ankle+v(.097*size, -.047, .022*size*i)
            m.tube(foot, flesh, p, p+X*size*(.079-.007*abs(i)), .017*size, .013*size, 4)
    if name in ('peasant', 'mummy', 'bandit'):
        for i in range(5):
            p = ankle+(knee-ankle)*(.09+.197*i)
            m.tube(shin, ('6e533e' if i % 2 else '4e392e') if name != 'mummy' else WRAP, p, p+v(.009*s, .031),
                   .053+.004*i, .057+.004*i, 7)
    if name == 'skeleton-warrior':
        m.tube(shin, RUST, ankle+.035*Y, knee, .041, .063, 7, METAL)
        m.oval(shin, DARK, knee, (.062, .069, .067), 7, METAL)


def ribs(m, chest, arch):
    m.oval(0, ASH, v(0, .51), (.081, .055, .123), 7)
    m.tube(chest, ASH, v(-.042, .51), v(-.071, .921), .035, .043)
    m.tube(chest, BONE, v(.087, .718), v(.095, .868), .018, .025)
    if arch:
        m.oval(chest, CYAN, v(.008, .804), (.058, .078, .066), 6, LIGHT)
    for s in SIDES:
        m.tube(chest, BONE, v(.084, .868), v(-.014, .876, .165*s), .02, .024, 5)
        for i in range(5):
            y = .68+.042*i
            side = v(-.019, y, (.106+.011*i)*s)
            m.loft(chest, BONE, [(v(-.073, y+.025), .013, .014), (side, .013, .014),
                   (v(.049, y-.018, side[2]*.74), .011, .012), (v(.089, y+.008), .009, .011)],
                   4, 14, X, Y)


def robe(m, chest, cloth, trim):
    ghost = m.name in SHADE
    hem = m.bone('Mantle', 0, v(0, .56))
    # Each pleat is drawn downwind, with a different torn edge at its end.
    n = 36 if ghost else 26
    start = len(m.xyz)
    for k, (height, radius, drift) in enumerate(((.048, .248, .42 if ghost else .104),
                                                  (.219, .216, .216 if ghost else .04),
                                                  (.427, .187, .063), (.59, .13, 0))):
        for i in range(n):
            a = tau*i/n
            d = v(cos(a), 0, sin(a))
            notch = .127*sin(i*7)**2 if k == 0 else 0
            centre = v(-drift, height+notch)
            m.point(hem if k < 3 else 0, centre+radius*(.79 if i%2 else 1)*d,
                    BLACK if i%2 else cloth, CLOTH)
        if k:
            m.join(start+n*(k-1), n)
    if ghost:
        for i in range(18):
            a = tau*i/18
            d = v(cos(a), 0, sin(a))
            p = v(.003, .63+.204*cos(i*4))+.126*d
            m.vane(hem, p, v(-.32-.21*sin(4*a)**2, .087+.31*sin(i*3)**2)+.24*d,
                   .081, d, cloth, '504c50' if i%4 == 0 else BLACK, bend=.55)
    if ghost:
        m.loft(chest, VOID, [(v(0, .52), .114, .12), (v(.03, .867), .158, .231),
               (v(.058, .971), .133, .143)], 14, folds=.14)
    else:
        m.oval(chest, cloth, v(-.082, .754), (.089, .261, .191), 8)
    for s in SIDES:
        m.loft(chest, cloth, [(v(.071, .54, s*.109), .066, .062),
               (v(.017, .838, s*.16), .13, .094), (v(0, .931, s*.139), .16, .117),
               (v(-.109, .983 if ghost else 1.087, s*.184), .021, .014, trim)], 8)
        m.tube(chest, trim, v(.124, .556, s*.079), v(.16, .911, s*.107), .014, .021, 5)
        if m.name == 'arch-lich':
            for i in range(3):
                p = v(.02, .901, s*(.174+.037*i))
                m.spike(chest, BONE, p, p+v(-.076, .137-.025*i, .067*s), .038)


def cape(m, joint, root, colour, rider=False):
    tail = m.bone('Mantle', joint, root)
    for i in range(-3, 4):
        end = root+v(-.724 if rider else -.298, -.556 if rider else -.866, i*.109)
        mid = root+v(-.372 if rider else -.152, -.275 if rider else -.437, i*.091)
        m.loft(tail, colour, [(end+v(-.032*sin(i*8), -.035*cos(i*4)), .018, .059, BLACK),
               (mid, .039, .081), (root+.042*i*Z, .045, .055, colour, joint)],
               6, CLOTH, X if rider else Y, Y if rider else X)


def staff(m, joint, hand, arch):
    p = hand+v(.123, .62)
    m.tube(joint, BLACK if arch else BOOT, hand-v(.139, .699), p, .021, .034, 7)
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
        m.loft(arm, '582f29', [(p+v(.031, -.271), .008, .034), (p+v(.031, -.095), .015, .116),
               (p+v(.031, .207), .017, .14), (p+v(.031, .254), .014, .089)], 6, 7)
        m.oval(arm, BONE, p+.049*X, (.013, .094, .061), 5)
        for i in range(-2, 3):
            root = p+v(.052, .034, .022*i)
            m.tube(arm, BONE, root, root+v(-.009, .13-.016*abs(i), .019*i), .012, .008, 4)
        m.tube(arm, BONE, p+.047*X, p+v(.039, -.175), .022, .016, 5)
    elif name in GUARD or name == 'bandit':
        grip = m.bone('Sword', arm, hand, s)
        if name == 'skeleton':
            top = hand+v(.362, -.143)
            m.tube(grip, WOOD, hand-v(.126, -.056), top+.039*X, .022, .019)
            m.loft(grip, RUST, [(top-.058*X, .055, .029), (top+.045*X, .045, .041),
                   (top+.136*X, .13, .023), (top+.173*X, .117, .008, ASH)], 6, METAL, X, Y)
        else:
            blade(m, grip, hand, v(.91, -.44),
                  .51 if name in GUARD else .295, RUST if name in GUARD else STEEL, BRONZE)
    elif name in LICH:
        staff(m, m.bone('Relic', arm, hand), hand, name == 'arch-lich')
    elif name == 'halfling':
        stone = hand+v(.526, .174)
        for side in SIDES:
            m.tube(arm, BELT, hand, stone+.039*side*Z, .009, .013, 5)
        m.oval(arm, BOOT, stone, (.063, .039, .071), 6)
        m.oval(arm, ASH, stone+.029*Y, (.048, .046, .043), 6)
        m.bone('Grip', arm, stone+.029*Y, label='muzzle')


def paired(m, chest, flesh, cloth, lord):
    centre = v(.269, .798) if lord else v(.238, .715)
    grip = m.bone('Fist' if lord else 'Polearm', chest, v(0, .87))
    if lord:
        blade(m, grip, centre, -Y, .634, STEEL, IRON)
        axis = Y
    else:
        axis = unit(v(.62, .77))
        fork = centre+.492*axis
        edge = v(-axis[1], axis[0])
        m.tube(grip, WOOD, centre-.771*axis, fork, .023, .021)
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
    upright = name in VAMPIRE or (name == 'mummy' and s > 0)
    width = .245 if heavy else .189
    shoulder = v(.014, .861, width*s)
    elbow = v(.034, .648, (width+.041)*s)
    hand = v(.204, .697, .254*s)
    if ghost or name == 'zombie':
        elbow += v(.142, .097)
        hand = v(.394, .775-.078*s, .225*s)
    elif sling:
        elbow, hand = v(-.173, .9, .217), v(-.185, 1.192, .219)
    elif name in GUARD or name == 'bandit':
        hand = v(.113, .463, .247*s) if s > 0 else v(.151, .532, -.239)
    elif name == 'halfling':
        elbow, hand = v(.168, .789, -.245), v(.349, .672, -.289)
    elif heavy:
        hand = v(.159, .465+.05*s, .306*s)
    elif upright or (s < 0 and name in LICH):
        hand = v(.069, .464, .277*s)
    elif casting:
        hand += v(.083, .032)
    motion = ('Prayer' if casting else 'Throw' if sling else 'UpperArm' if cut
              else 'Cast' if ghost or name == 'zombie' else 'Fist' if heavy or upright else 'Shield')
    arm = m.bone(motion, chest, shoulder, s)
    fore = m.bone('Elbow', arm, elbow, s) if cut else arm
    muscle = .112 if heavy else .024 if name in GUARD else .059
    sleeve = flesh if heavy or name in GUARD else cloth
    m.oval(arm, sleeve, shoulder, (muscle*1.25, muscle*1.26, muscle*1.26), 7)
    m.loft(arm, sleeve, [(shoulder, muscle, muscle),
           (.49*elbow+.51*shoulder, muscle*1.14, muscle), (elbow, muscle*.83, muscle*.74)],
           7, 10 if heavy else CLOTH, elbow-shoulder, Z)
    m.oval(fore, sleeve, elbow, (muscle, muscle, muscle), 6)
    wide = name in SHADE+LICH
    m.tube(fore, cloth if wide or name in VAMPIRE or name == 'bandit' else flesh,
           elbow, hand, muscle*.98, .105 if wide else muscle*.61, 7)
    for i in range(3 if name == 'mummy' else 1):
        p = elbow+(hand-elbow)*(.16+.27*i)
        m.tube(fore, WRAP if name == 'mummy' else '755443' if heavy else DARK, p, p+.13*(hand-elbow),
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
        claws(m, fore, hand, flesh, .148 if ghost else .082, VOID if ghost else flesh)
        if name == 'arch-lich':
            m.oval(fore, CYAN, hand+v(.043, .064), (.055, .074, .059), 6, LIGHT)


def shroud(m, chest, shade):
    # A shoulder-wide mantle with nested pleats. The hem recedes toward
    # the spine so knees remain clear through the stride.
    name = m.name
    ghost = name in SHADE
    lord = name == 'vampire-lord'
    ragged = name in GUARD+RISEN or name in ('peasant', 'mummy')
    short = name in ('peasant', 'halfling')+GUARD+RISEN
    height = .93 if not ragged else .59
    low = (.205 if name == 'mummy' else .25) if ragged else .48 if name in SHADE else .192
    root = 0 if ragged else chest
    count = 24
    start = len(m.xyz)
    for k in range(4):
        t = k/3
        for i in range(count):
            angle = .62+(tau-1.24)*i/(count-1)
            drape = sin(angle/2)**2
            bottom = low+.084*sin(i*8)-.089*drape
            if short:
                bottom += .152 if name == 'halfling' else .071
            height_now = bottom*(1-t)+height*t
            x = (-.078 if short else -.21)*drape*(1-t)+(.222-.077*t)*cos(angle)
            z = (.217-.053*t if short else .285-.081*t)*sin(angle)
            inset = .89 if i%2 else 1
            color = '993337' if lord and i in (0, count-1) else shade if i%2 else '4d3e35' if short or name in ('bandit', 'mummy') else BLACK
            m.point(root, v(x*inset, height_now, z*inset), color, CLOTH)
        if k:
            for i in range(count-1):
                a = start+(k-1)*count+i
                m.tris.extend([(a, a+count, a+1), (a+1, a+count, a+count+1)])
    if ghost or name in ('peasant', 'bandit', 'zombie'):
        for i in range(15):
            a = tau*i/15
            d = v(cos(a), 0, sin(a))
            tip = v(-.168 if ghost else -.076, .515+.208*sin(i*2)**2)+.246*d
            m.vane(chest, v(.038, .936)+.069*d, tip, .077, d, shade, BLACK if ghost else '48392e',
                   bend=.64)
    if name in VAMPIRE or name in ('halfling', 'bandit', 'peasant'):
        for s in SIDES:
            m.vane(chest, v(.034, .929, .084*s), v(.134, .53, .017*s),
                   .069, X, shade, BLACK, bend=.93)
        for i in range(5):
            p = v(.138+.008*cos(i), .602+i*.044)
            m.tube(chest, BRASS, p, p+.018*X, .011, .009, 5, METAL)
    if name in GUARD:
        for s in SIDES:
            for i in range(3):
                p = v(-.012, .801+i*.036, .196*s)
                m.loft(chest, RUST if name == 'skeleton-warrior' else '665546',
                       [(p, .097-.014*i, .088, ASH), (p+.014*Y, .111-.014*i, .096),
                        (p+.063*Y, .069-.013*i, .059)], 6, METAL if name != 'skeleton' else 7)
    if name in RISEN:
        for s in SIDES:
            for i in range(5):
                p = v(.158, .606+.048*i, .081*s)
                m.vane(chest, p, p+v(-.138, -.051, .133*s), .046, X+s*Z,
                       '906c57' if name == 'flesh-golem' else '84715b', '493231', 10, .45)
    if name == 'wraith':
        for i in range(23):
            p = v(.014, .655+.292*sin(i*6)**2, .17*cos(i*4))
            m.vane(chest, p, p+v(-.525-.148*sin(i*7), .124-.017*i, .091*cos(i*4)),
                   .056, Z, BLACK, '443f47', bend=.7)


def walker(name):
    m = Skin(name, .86 if name == 'halfling' else 1.69 if name in LICH or name == 'flesh-golem' else 1.5)
    chest = m.bone('Spine', 0, v(0, .557))
    heavy = name == 'flesh-golem'
    ghost = name in SHADE
    bony = name in LICH+GUARD
    flesh = (BONE if bony or name == 'wight' else ASH if ghost else '999181' if name == 'zombie'
             else 'b99b87' if heavy else 'ded6d8' if name in VAMPIRE else WRAP if name == 'mummy' else SKIN)
    cloth = {'zombie': '706454', 'flesh-golem': '473538', 'arch-lich': '672632', 'lich': '434855',
             'vampire-lord': '711025', 'mummy': WRAP, 'halfling': '655131', 'peasant': '745238',
             'bandit': '4f3932'}.get(name, BLACK)
    trim = BRASS if name == 'arch-lich' else VOID if ghost else STEEL
    c = v(.164 if ghost or name == 'zombie' else .042, 1.036 if heavy or name == 'zombie' else 1.071)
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
    m.loft(0, BELT if not ghost else VOID, [(v(0, .531), .136, .161),
           (v(0, .584), .13, .157)], 12, 7)
    m.vane(0, v(-.091, .584, .114), v(-.186, .376, .198), .032, Z, BLUE, BLUE, TEAM)
    m.oval(0, trim, v(.135, .557), (.023, .034, .032), 5, METAL)
    if name not in LICH:
        shroud(m, chest, cloth)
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
        for s in SIDES:
            p = v(.01, .873, s*.246)
            for i in range(6):
                a = p+v(.079, .062-.026*i, s*(.049+.039*sin(i*.61)))
                m.tube(chest, '472b28', a-.034*X, a+.039*X+.017*Y, .006, n=4)
        for s in SIDES:
            m.oval(chest, '887053' if s > 0 else 'af9089', v(.138, .821, .119*s), (.079, .108, .118), 8)
        for i in range(8):
            p = v(.169+.038*sin(i*.36), .687+i*.027, .032*sin(i*.57))
            m.tube(chest, BLACK, p-.037*Z, p+.034*Z+.012*Y, .006, n=4)
            p = c+v(.065-.0013*(i-4)**2, -.059+i*.018, .013)
            m.tube(head, VOID, p-.015*Z, p+.015*Z+.01*Y, .004, n=4)
    if name == 'mummy':
        for i in range(5):
            p = v(.012, .594+.059*i)
            m.loft(chest, LINEN if i % 2 else WRAP, [(p, .126, .168), (p+.04*Y, .143, .18)], 9)
        m.tube(chest, BRASS, v(.025, .868), v(.025, .954), .194, .114, 10, METAL)
    if name == 'halfling':
        for i in range(11):
            a = i*tau/12
            m.oval(head, '603824', c+v(.072*cos(a), .083+.014*cos(i*4), .067*sin(a)),
                   (.039, .048, .041), 6, FUR)
        for s in SIDES:
            m.oval(0, BELT, v(.068, .491, s*.17), (.071, .108, .069), 7)
            m.oval(0, BRASS, v(.118, .516, s*.208), (.015, .018, .017), 5, METAL)
    if name == 'arch-lich':
        for i in range(-4, 5):
            p = c+v(-.087, -.039, i*.021)
            m.vane(head, p, p+v(-.036, .265-.02*abs(i), .033*i), .011, -X,
                   BRASS, 'dcc39d', METAL, .77)
    # Bend the torso over the leading foot. Transform the motion pivots
    # with the bind pose so the shoulders still follow the spine.
    lean = {'zombie': .248, 'skeleton': .14, 'skeleton-warrior': .085, 'bandit': .249,
            'peasant': .151, 'flesh-golem': .159, 'mummy': .053, 'wight': .11, 'wraith': .11}
    if name in lean:
        def bent(p, joint):
            shift = p[1]-.538
            # Keep each weapon straight where it crosses the hips.
            if not joint.startswith(('Polearm_', 'Sword_')):
                shift = max(0., shift)
            return p+X*lean[name]*shift
        m.xyz = [bent(p, m.joints[bones[0]][0]) for p, bones in zip(m.xyz, m.bones)]
        m.joints = [(joint, parent, bent(p, joint)) for joint, parent, p in m.joints]
    return m


def crawler(name):
    savage = name == 'alghoul'
    m = Skin(name, 1.57 if savage else 1.42)
    flesh = '826958' if savage else 'a49483'
    chest = m.bone('Spine', 0, v(-.211, .388))
    m.loft(chest, flesh, [(v(-.392, .526), .093, .107, flesh, 0),
           (v(-.232, .581), .156, .166, flesh, 0), (v(-.079, .655), .128, .148),
           (v(.082, .752), .19, .211), (v(.207, .739), .225, .229),
           (v(.293, .702), .122, .138)], 10, axis=X, across=Y)
    neck = m.bone('Bite', chest, v(.212, .707))
    c = v(.481, .706)
    m.tube(neck, flesh, v(.177, .797), c, .153, .077, 9)
    head = face(m, neck, c, flesh)
    for i in range(5):
        p = c+v(-.105+.04*i, .066)
        m.spike(head, ASH, p, p+v(-.062, .08-.009*i), .041, CLOTH)
    for i in range(8):
        p = v(.248-.071*i, .939-.031*i-.014*(i-2)**2*.23)
        m.oval(chest, ASH, p, (.061, .043, .048), 5)
        if savage:
            m.spike(chest, BONE, p, p+v(-.183, .175-.016*i), .041)
    for s in SIDES:
        hip = v(-.249, .537, .114*s)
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
        hinge = v(.186, .746, .184*s)
        elbow = v(.079-.061*s, .428, .303*s)
        reach = .179 if savage else .13
        hand = v(.371-.132*s, .066+.46*reach, .32*s)
        arm = m.bone('Foreleg', chest, hinge, s)
        wrist = m.bone('Talon', arm, elbow, s)
        m.oval(arm, flesh, hinge, (.137, .17, .114), 8)
        m.tube(arm, flesh, hinge, elbow, .103, .061, 7)
        m.oval(wrist, flesh, elbow, (.078, .083, .07), 6)
        m.tube(wrist, flesh, elbow, hand, .068, .038, 7)
        claws(m, wrist, hand, flesh, reach)
        for i in range(4):
            root = v(-.081+.044*i, .721+.036*i, (.127+.018*i)*s)
            m.vane(chest, root, root+v(.068, -.201, .008*s), .036, s*Z,
                   ASH, flesh, bend=1.36)
            if savage:
                root = hinge+v(.039-.037*i, .061, .065*s)
                m.spike(arm, BONE, root, root+v(-.107, .186-.022*i, .098*s), .041)
        for i in range(6):
            p = hinge+v(.061-.025*i, .071, s*(.059+.058*sin(.62*i)))
            m.vane(arm, p, elbow+v(.048-.018*i, -.029, .054*s), .029, s*Z,
                   'b09a86', flesh, 10, .65)
            m.vane(wrist, elbow+v(.064-.026*i, .037, .058*s),
                   hand+v(.024-.009*i, -.004, .037*s), .02, s*Z, flesh, '624539', 10, .83)
        for i in range(7):
            p = v(-.143+.052*i, .776+.025*i, (.133+.013*i)*s)
            m.vane(chest, p, p+v(.048, -.229, -.013*s), .022, s*Z,
                   'c6ac8a', flesh, 10, 1.24)
        m.vane(arm, hinge+.11*s*Z, elbow+.06*s*Z, .017, s*Z, BLUE, BLUE, TEAM, .48)
    return m


def spider(name):
    pale = name == 'fate-weaver'
    m = Skin(name, 2.26 if pale else 2.09)
    plate, rim = ('d8c6a9', 'b48347') if pale else ('4a4140', '665449')
    thorax = m.bone('Spine', 0, v(-.101, .464))
    belly = m.bone('Tail', 0, v(-.101, .51))
    m.loft(belly, plate, [(v(-.716, .951), .111, .126, rim), (v(-.623, .883), .283, .304),
           (v(-.469, .843), .368, .372), (v(-.302, .784), .345, .362),
           (v(-.144, .735), .272, .253), (v(-.066, .456), .091, .124, VOID)], 14,
           METAL, X, Y)
    m.oval(thorax, BLACK, v(.152, .509), (.356, .258, .253), 11)
    m.oval(thorax, plate, v(.174, .589), (.313, .229, .241), 10, METAL)
    head = m.bone('Bite', thorax, v(.322, .521))
    m.oval(head, plate, v(.436, .472), (.171, .181, .204), 10)
    for s in SIDES:
        for i in range(6):
            p = v(.453-.076*i, .629+.041*i-.007*i*i, s*(.102+.014*i))
            m.vane(thorax, p, p+v(-.173, .132-.014*i, .093*s),
                   .067, Y+s*Z, plate, rim, 13, .52)
            p = v(.59-.014*i, .493+.029*(i%2), s*(.046+.025*i))
            m.spike(head, rim, p, p+v(.058, -.097-.012*i, .013*s), .021)
    # Bone mask in relief on the forward slope of the abdomen.
    mark = 'e3ceb0' if pale else '82756a'
    origin = v(-.214, .981)
    axis = unit(v(.72, -.69))
    normal = unit(v(.69, .72))
    m.loft(belly, mark, [(origin-.244*axis, .038, .103),
           (origin-.133*axis, .077, .206), (origin, .093, .219),
           (origin+.119*axis, .073, .171), (origin+.196*axis, .031, .092)], 16, 14, axis, normal)
    for i in range(-3, 4):
        p = origin+.139*axis+.059*normal+.025*i*Z
        m.tube(belly, mark, p, p+.099*axis, .017, .013, 6, 14)
    for s in SIDES:
        eye = origin+.059*normal+.093*s*Z
        m.oval(belly, VOID, eye, (.045, .045, .058), 10)
        m.spike(belly, VOID, origin+.098*axis+.077*normal+.021*s*Z,
                origin+.023*axis+.101*normal, .023, 14)
        for i in range(7):
            p = v(-.624+.077*i, 1.064-.017*i, s*(.186+.036*sin(i*.62)))
            m.vane(belly, p, p+v(.072, -.384, .149*s), .089, s*Z,
                   '812336' if pale else plate, BLACK, 7, .45)
            m.spike(belly, rim, p, p+v(-.121, .122, .06*s), .043)
        for i in range(3):
            a = v(-.535+.086*i, .863-.038*i, s*.219)
            m.vane(belly, a, a+v(-.193, -.262, s*.106), .069, s*Z,
                   BLUE if i == 1 else rim, BLACK, TEAM if i == 1 else METAL, .34)
        for i in range(4):
            pos = v(.604-.023*i, .531+.023*(i % 2), s*(.052+.039*i))
            r = .024 if i == 0 else .017
            m.oval(head, VOID, pos, (r, r, r), 7)
            m.oval(head, CYAN, pos+v(.54*r, .24*r, s*.28*r), (.61*r, .67*r, .57*r), 6, LIGHT)
        root = v(.548, .421, s*.083)
        jaw = m.bone('Jaw', head, root, s)
        m.tube(jaw, BLACK, root, root+v(.106, -.064, .053*s), .076, .054, 7)
        m.vane(jaw, root+v(.082, -.018, .059*s), root+v(.142, -.232, -.049*s),
               .045, X, rim, BONE, METAL, 1.03)
        for i, (x, y, z) in enumerate(((.687, .85, .379), (.276, .989, .565),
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
            m.loft(shank, plate, [(knee+.047*Y, .053, .049),
                   (knee, .091, .088, rim), (knee-.073*Y, .073, .083),
                   (.66*knee+.34*end, .069, .084),
                   (.54*knee+.46*end, .081, .089, rim),
                   (.5*knee+.5*end, .062, .056), (end, .034, .031)], 10, 13, end-knee, X)
            for j in range(3):
                p = knee+(.053+.112*j)*(end-knee)
                m.vane(shank, p+.054*s*Z, p+v(.033, -.207, .109*s), .032,
                       Z*s, plate, rim, 13, .73)
            p = knee*.81+hip*.19
            m.vane(leg, p, p+v(-.121, -.48, .016*s), .061, s*Z,
                   '802234' if pale else BLACK, VOID, bend=.47)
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
    trim = '7d1b28' if death else '45434a'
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
    m.tube(helm, IRON, throat+v(.018, .113), throat+v(.018, .132), .134, .123, 10, METAL)
    m.vane(helm, throat+v(.14, .137), throat+v(.118, -.023), .024, X, IRON, DARK, METAL, .74)
    for s in SIDES:
        horse_leg(m, coat, s, False, death)
        horse_leg(m, coat, s, True, death)
        ear = v(.406, .972, .051*s)
        bit = muzzle+v(-.042, .027, .091*s)
        m.spike(head, coat, ear, ear+v(.036, .144, .046*s), .039, FUR)
        m.tube(head, BLACK, ear, bit, .022, .016)
        m.oval(head, CYAN, v(.511, .914, .104*s), (.026, .012, .012), 7, LIGHT)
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
        m.vane(0, seat+.148*s*Z, boot+v(-.086, -.073, .044*s), .054, s*Z, BLUE, BLUE, TEAM, .55)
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
        # Layered faulds, ragged caparison and neck armour hide the saddle seam.
        cloth = trim if death else BLACK
        for i in range(13):
            x = -.471+.062*i
            p = v(x, .666-.092*cos(i*.56), .172*s)
            q = v(x-.132, .154+.132*sin(i*7)**2, .227*s)
            m.vane(0, p, q, .079, s*Z, cloth, BLACK, bend=.39)
            m.vane(0, p+.021*s*Z, .36*p+.64*q+.047*s*Z, .076, s*Z,
                   IRON, trim, 13, .88)
        for i in range(8):
            p = v(.281+.018*i, .641+.036*i, s*(.176-.009*i))
            m.vane(neck, p, p+v(-.207, -.074, -.026*s), .054, s*Z, IRON, BLACK, 13, .6)
            m.spike(neck, IRON, p-.092*X, p+v(-.174, .083, .032*s), .03)
        for i in range(4):
            p = hinge+v(.012, .023-.031*i, .053*s)
            m.vane(arm, p+.057*X, p+v(-.171, -.096, .073*s), .062, s*Z,
                   '746765', IRON, 13, .88)
            p = v(.058-.018*i, .516-.043*i, s*.29)
            m.vane(0, p+.062*X, p+v(-.103, -.058), .048, s*Z, IRON, BLACK, 13, .58)
        p = throat+v(.058, -.112, .076*s)
        m.vane(rider, p, p+v(-.251, .101, .152*s), .07, Y, trim, BLACK, bend=.59)
        if s < 0:
            for j in SIDES:
                m.tube(arm, BOOT, hand, bit+.091*(j+1)*Z, .009, n=4, tip=head)
        elif death:
            blade(m, m.bone('Sword', arm, hand), hand, v(.537, -.844), .758, '79737a', IRON)
        else:
            lance = m.bone('Joust', arm, hand)
            axis = unit(v(.38, .93))
            tip = hand+.946*axis
            m.tube(lance, VOID, hand-.413*axis, tip, .033, .018, 8)
            m.spike(lance, IRON, tip, tip+.262*axis, .043)
            m.tube(lance, DARK, hand+.056*axis, hand+.178*axis, .074, .035, 8, METAL)
            flag = m.bone('Pennon', lance, tip)
            m.vane(flag, tip, tip-v(.336, .16), .057, Z, BLACK, IRON, CLOTH, .34)
    return m
